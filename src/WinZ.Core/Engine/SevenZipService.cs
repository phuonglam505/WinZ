using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using WinZ.Core.Security;

namespace WinZ.Core.Engine;

public sealed partial class SevenZipService
{
    [DllImport("ntdll.dll")] private static extern int NtSuspendProcess(IntPtr processHandle);
    [DllImport("ntdll.dll")] private static extern int NtResumeProcess(IntPtr processHandle);

    [GeneratedRegex(@"^\s*(\d{1,3})%(.*)$")]
    private static partial Regex ProgressRegex();

    private Process? _activeProcess;
    private readonly object _procLock = new();
    public bool IsPaused { get; private set; }

    public static string? FindExecutable()
    {
        string appDir = AppContext.BaseDirectory;
        string[] candidates =
        [
            Path.Combine(appDir, "7z", "7z.exe"),
            Path.Combine(appDir, "7z.exe"),
            @"C:\Program Files\7-Zip\7z.exe",
            @"C:\Program Files (x86)\7-Zip\7z.exe",
        ];

        foreach (string c in candidates)
            if (File.Exists(c)) return c;

        string? pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (!string.IsNullOrEmpty(pathEnv))
        {
            foreach (string dir in pathEnv.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            {
                try
                {
                    string candidate = Path.Combine(dir.Trim(), "7z.exe");
                    if (File.Exists(candidate)) return candidate;
                }
                catch { }
            }
        }

        return null;
    }

    public static string RequireExecutable() =>
        FindExecutable() ?? throw new FileNotFoundException("Không tìm thấy lõi 7-Zip (7z.exe). Vui lòng kiểm tra thư mục 7z\\.");

    public bool TogglePause()
    {
        lock (_procLock)
        {
            if (_activeProcess is null || _activeProcess.HasExited) return false;
            try
            {
                if (IsPaused)
                {
                    NtResumeProcess(_activeProcess.Handle);
                    IsPaused = false;
                }
                else
                {
                    NtSuspendProcess(_activeProcess.Handle);
                    IsPaused = true;
                }
                return IsPaused;
            }
            catch
            {
                return false;
            }
        }
    }

    public async Task<(List<ArchiveEntry> Entries, ArchiveSummary Summary)> ListArchiveAsync(
        string archivePath,
        string? password = null,
        CancellationToken ct = default)
    {
        string exe = RequireExecutable();
        var args = new List<string> { "l", "-slt", "-sccUTF-8", "-y" };
        args.Add(string.IsNullOrEmpty(password) ? "-p" : $"-p{password}");
        args.Add(LongPathHelper.ToExtendedPath(archivePath));

        var (exitCode, stdout, stderr) = await RunCaptureAsync(exe, args, null, ct);

        if (stderr.Contains("Wrong password", StringComparison.OrdinalIgnoreCase) ||
            stdout.Contains("Wrong password", StringComparison.OrdinalIgnoreCase) ||
            stderr.Contains("Can not open encrypted archive", StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Mật khẩu không đúng hoặc tệp nén được mã hóa.");
        }

        if (exitCode != 0 && string.IsNullOrWhiteSpace(stdout))
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(stderr) ? $"Lõi 7-Zip trả về mã lỗi {exitCode}" : stderr.Trim());

        return ParseSltOutput(archivePath, stdout);
    }

    /// <summary>
    /// Extracts a single file directly into memory (up to maxBytes) for instant Quick Preview
    /// without touching the disk or extracting the entire archive.
    /// </summary>
    public async Task<byte[]?> ReadEntryBytesForPreviewAsync(
        string archivePath,
        string entryFullPath,
        string? password = null,
        int maxBytes = 8 * 1024 * 1024,
        CancellationToken ct = default)
    {
        string exe = RequireExecutable();
        var psi = new ProcessStartInfo(exe)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        psi.ArgumentList.Add("e");
        psi.ArgumentList.Add("-so");
        psi.ArgumentList.Add("-sccUTF-8");
        psi.ArgumentList.Add("-y");
        psi.ArgumentList.Add(string.IsNullOrEmpty(password) ? "-p" : $"-p{password}");
        psi.ArgumentList.Add("--");
        psi.ArgumentList.Add(LongPathHelper.ToExtendedPath(archivePath));
        psi.ArgumentList.Add(entryFullPath);

        using var proc = new Process { StartInfo = psi };
        proc.Start();
        using var reg = ct.Register(() => { try { if (!proc.HasExited) proc.Kill(true); } catch { } });

        using var ms = new MemoryStream();
        var buffer = new byte[16384];
        int totalRead = 0;
        while (totalRead < maxBytes)
        {
            int read = await proc.StandardOutput.BaseStream.ReadAsync(buffer.AsMemory(0, Math.Min(buffer.Length, maxBytes - totalRead)), ct);
            if (read <= 0) break;
            ms.Write(buffer, 0, read);
            totalRead += read;
        }

        try { if (!proc.HasExited) proc.WaitForExit(3000); } catch { }
        return ms.Length > 0 ? ms.ToArray() : null;
    }

    public async Task<OperationResult> AddToArchiveAsync(
        AddArchiveOptions options,
        IProgress<TransferProgress>? progress = null,
        CancellationToken ct = default)
    {
        string exe = RequireExecutable();
        long totalBytes = EstimateSourceBytes(options.SourcePaths);

        var args = new List<string>
        {
            "a",
            $"-t{options.Format}",
            $"-mx={options.CompressionLevel}",
            "-sccUTF-8",
            "-bsp1",
            "-y"
        };

        if (options.Format.Equals("7z", StringComparison.OrdinalIgnoreCase))
            args.Add(options.SolidArchive ? "-ms=on" : "-ms=off");

        if (!string.IsNullOrWhiteSpace(options.SplitVolume))
            args.Add($"-v{options.SplitVolume.Trim()}");

        if (!string.IsNullOrEmpty(options.Password))
        {
            args.Add($"-p{options.Password}");
            if (options.EncryptHeaders && options.Format.Equals("7z", StringComparison.OrdinalIgnoreCase))
                args.Add("-mhe=on");
        }

        if (options.DeleteAfterArchiving) args.Add("-sdel");

        args.Add("--");
        args.Add(LongPathHelper.ToExtendedPath(options.ArchivePath));
        foreach (string src in options.SourcePaths)
            args.Add(LongPathHelper.ToExtendedPath(src));

        return await RunWithProgressAsync(exe, args, options.WorkingDirectory, totalBytes, progress, ct);
    }

    public async Task<OperationResult> ExtractArchiveAsync(
        ExtractOptions options,
        IProgress<TransferProgress>? progress = null,
        CancellationToken ct = default)
    {
        // Pre-flight Zip Slip validation + compute real totalBytes for accurate MB/s & ETA!
        long totalBytes = options.ExpectedTotalBytes;
        if (options.SpecificEntries is { Count: > 0 })
        {
            ArchiveSecurity.ValidateAllEntries(options.OutputDirectory, options.SpecificEntries);
        }
        else
        {
            var (entries, summary) = await ListArchiveAsync(options.ArchivePath, options.Password, ct);
            ArchiveSecurity.ValidateAllEntries(options.OutputDirectory, entries.Select(e => e.FullPath));
            if (totalBytes <= 0)
                totalBytes = summary.TotalUncompressedSize > 0 ? summary.TotalUncompressedSize : summary.PhysicalSize;
        }
        if (totalBytes <= 0 && File.Exists(options.ArchivePath))
            totalBytes = new FileInfo(options.ArchivePath).Length;

        string exe = RequireExecutable();
        string safeDest = LongPathHelper.ToExtendedPath(options.OutputDirectory);
        Directory.CreateDirectory(safeDest);

        string overwriteFlag = options.Overwrite switch
        {
            OverwriteMode.OverwriteAll => "-aoa",
            OverwriteMode.SkipExisting => "-aos",
            OverwriteMode.RenameExtracted => "-aou",
            OverwriteMode.RenameExisting => "-aot",
            _ => "-aoa"
        };

        var args = new List<string>
        {
            options.KeepFullPaths ? "x" : "e",
            $"-o{safeDest}",
            overwriteFlag,
            "-sccUTF-8",
            "-bsp1",
            "-y",
            string.IsNullOrEmpty(options.Password) ? "-p" : $"-p{options.Password}",
            "--",
            LongPathHelper.ToExtendedPath(options.ArchivePath)
        };

        if (options.SpecificEntries is { Count: > 0 })
            args.AddRange(options.SpecificEntries);

        return await RunWithProgressAsync(exe, args, null, totalBytes, progress, ct);
    }

    public async Task<OperationResult> TestArchiveAsync(
        string archivePath,
        string? password = null,
        IProgress<TransferProgress>? progress = null,
        CancellationToken ct = default)
    {
        string exe = RequireExecutable();
        long size = File.Exists(archivePath) ? new FileInfo(archivePath).Length : 0;
        var args = new List<string>
        {
            "t", "-sccUTF-8", "-bsp1", "-y",
            string.IsNullOrEmpty(password) ? "-p" : $"-p{password}",
            "--",
            LongPathHelper.ToExtendedPath(archivePath)
        };
        return await RunWithProgressAsync(exe, args, null, size, progress, ct);
    }

    public async Task<OperationResult> DeleteFromArchiveAsync(
        string archivePath,
        IReadOnlyList<string> entries,
        string? password = null,
        IProgress<TransferProgress>? progress = null,
        CancellationToken ct = default)
    {
        string exe = RequireExecutable();
        var args = new List<string>
        {
            "d", "-sccUTF-8", "-bsp1", "-y",
            string.IsNullOrEmpty(password) ? "-p" : $"-p{password}",
            "--",
            LongPathHelper.ToExtendedPath(archivePath)
        };
        args.AddRange(entries);
        return await RunWithProgressAsync(exe, args, null, 0, progress, ct);
    }

    private async Task<OperationResult> RunWithProgressAsync(
        string exe,
        IReadOnlyList<string> args,
        string? workingDir,
        long totalBytes,
        IProgress<TransferProgress>? progress,
        CancellationToken ct)
    {
        var psi = CreateStartInfo(exe, args, workingDir);
        using var proc = new Process { StartInfo = psi };
        var outputBuilder = new StringBuilder();
        var errorBuilder = new StringBuilder();
        var sw = Stopwatch.StartNew();

        lock (_procLock)
        {
            _activeProcess = proc;
            IsPaused = false;
        }

        proc.Start();

        using var reg = ct.Register(() =>
        {
            try
            {
                if (IsPaused) NtResumeProcess(proc.Handle);
                if (!proc.HasExited) proc.Kill(entireProcessTree: true);
            }
            catch { }
        });

        var stderrTask = Task.Run(async () =>
        {
            while (await proc.StandardError.ReadLineAsync() is { } errLine)
                errorBuilder.AppendLine(errLine);
        }, ct);

        var stdoutTask = Task.Run(async () =>
        {
            var buffer = new char[256];
            var lineBuf = new StringBuilder();
            while (true)
            {
                int read = await proc.StandardOutput.ReadAsync(buffer, 0, buffer.Length);
                if (read <= 0) break;
                for (int i = 0; i < read; i++)
                {
                    char ch = buffer[i];
                    if (ch is '\r' or '\n')
                    {
                        if (lineBuf.Length > 0)
                        {
                            ProcessProgressLine(lineBuf.ToString(), totalBytes, sw.Elapsed, outputBuilder, progress);
                            lineBuf.Clear();
                        }
                    }
                    else lineBuf.Append(ch);
                }
            }
            if (lineBuf.Length > 0)
                ProcessProgressLine(lineBuf.ToString(), totalBytes, sw.Elapsed, outputBuilder, progress);
        }, ct);

        try
        {
            await Task.WhenAll(stdoutTask, stderrTask, proc.WaitForExitAsync(ct));
        }
        catch (OperationCanceledException)
        {
            return new OperationResult(false, -1, outputBuilder.ToString(), "Thao tác đã bị hủy.");
        }
        finally
        {
            lock (_procLock)
            {
                _activeProcess = null;
                IsPaused = false;
            }
        }

        bool ok = proc.ExitCode == 0;
        if (ok) progress?.Report(new TransferProgress(100, "Hoàn tất!", 0, TimeSpan.Zero));
        string err = errorBuilder.ToString().Trim();
        if (!ok && string.IsNullOrEmpty(err)) err = outputBuilder.ToString().Trim();
        return new OperationResult(ok, proc.ExitCode, outputBuilder.ToString(), err);
    }

    private static void ProcessProgressLine(
        string raw,
        long totalBytes,
        TimeSpan elapsed,
        StringBuilder output,
        IProgress<TransferProgress>? progress)
    {
        string trimmed = raw.Trim();
        if (string.IsNullOrEmpty(trimmed)) return;

        var m = ProgressRegex().Match(trimmed);
        if (m.Success && int.TryParse(m.Groups[1].Value, out int pct))
        {
            pct = Math.Clamp(pct, 0, 100);
            string status = m.Groups[2].Value.Trim();
            if (string.IsNullOrEmpty(status)) status = $"Đang xử lý... {pct}%";

            double mbps = 0;
            TimeSpan? eta = null;
            if (totalBytes > 0 && elapsed.TotalSeconds > 0.25)
            {
                double doneBytes = totalBytes * (pct / 100.0);
                mbps = (doneBytes / 1_048_576.0) / elapsed.TotalSeconds;
                if (pct is > 0 and < 100 && mbps > 0.01)
                {
                    double remainMB = (totalBytes - doneBytes) / 1_048_576.0;
                    eta = TimeSpan.FromSeconds(remainMB / mbps);
                }
            }
            progress?.Report(new TransferProgress(pct, status, mbps, eta));
        }
        else
        {
            output.AppendLine(trimmed);
            if (trimmed.StartsWith("Extracting ", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("Compressing ", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("Testing ", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("+ ") || trimmed.StartsWith("- "))
            {
                progress?.Report(new TransferProgress(-1, trimmed));
            }
        }
    }

    private static (List<ArchiveEntry> Entries, ArchiveSummary Summary) ParseSltOutput(string archivePath, string stdout)
    {
        var entries = new List<ArchiveEntry>();
        var summary = new ArchiveSummary { FilePath = archivePath };
        var lines = stdout.Split(["\r\n", "\n"], StringSplitOptions.None);
        bool inEntriesSection = false;
        ArchiveEntry? current = null;

        void CommitCurrent()
        {
            if (current == null || string.IsNullOrEmpty(current.FullPath)) return;

            string normalized = current.FullPath.Replace('/', '\\').Trim();
            while (normalized.StartsWith(@".\", StringComparison.Ordinal))
                normalized = normalized[2..];
            normalized = normalized.Trim('\\');
            if (string.IsNullOrEmpty(normalized)) { current = null; return; }

            current.FullPath = normalized;
            int lastSlash = normalized.LastIndexOf('\\');
            if (lastSlash >= 0)
            {
                current.DirectoryPath = normalized[..lastSlash];
                current.Name = normalized[(lastSlash + 1)..];
            }
            else
            {
                current.DirectoryPath = "";
                current.Name = normalized;
            }

            if (current.IsDirectory) summary.FolderCount++;
            else
            {
                summary.FileCount++;
                summary.TotalUncompressedSize += current.Size;
                summary.TotalCompressedSize += current.PackedSize;
            }

            if (current.Encrypted) summary.HasEncryptedEntries = true;
            entries.Add(current);
            current = null;
        }

        foreach (string rawLine in lines)
        {
            string line = rawLine.TrimEnd();
            if (line == "----------") { inEntriesSection = true; continue; }

            if (!inEntriesSection)
            {
                int eq = line.IndexOf(" = ", StringComparison.Ordinal);
                if (eq > 0)
                {
                    string key = line[..eq].Trim();
                    string val = line[(eq + 3)..].Trim();
                    switch (key)
                    {
                        case "Type": summary.ArchiveType = val; break;
                        case "Physical Size": if (long.TryParse(val, out long ps)) summary.PhysicalSize = ps; break;
                        case "Method": summary.Method = val; break;
                        case "Solid": summary.Solid = val == "+"; break;
                    }
                }
                continue;
            }

            if (string.IsNullOrWhiteSpace(line)) { CommitCurrent(); continue; }
            int idx = line.IndexOf(" = ", StringComparison.Ordinal);
            if (idx <= 0) continue;

            string k = line[..idx].Trim();
            string v = line[(idx + 3)..].Trim();

            if (k == "Path") { CommitCurrent(); current = new ArchiveEntry { FullPath = v }; continue; }
            if (current == null) continue;

            switch (k)
            {
                case "Folder": current.IsDirectory = v == "+"; break;
                case "Size": if (long.TryParse(v, out long sz)) current.Size = sz; break;
                case "Packed Size": if (long.TryParse(v, out long psz)) current.PackedSize = psz; break;
                case "Modified":
                    if (DateTime.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var dt))
                        current.Modified = dt;
                    break;
                case "Attributes":
                    current.Attributes = v;
                    if (v.Contains('D')) current.IsDirectory = true;
                    break;
                case "CRC": current.Crc32 = v; break;
                case "Method": current.Method = v; break;
                case "Encrypted": current.Encrypted = v == "+"; break;
            }
        }

        CommitCurrent();
        return (entries, summary);
    }

    private static async Task<(int ExitCode, string Stdout, string Stderr)> RunCaptureAsync(
        string exe, IReadOnlyList<string> args, string? workingDir, CancellationToken ct)
    {
        var psi = CreateStartInfo(exe, args, workingDir);
        using var proc = new Process { StartInfo = psi };
        proc.Start();
        var stdoutTask = proc.StandardOutput.ReadToEndAsync(ct);
        var stderrTask = proc.StandardError.ReadToEndAsync(ct);
        await proc.WaitForExitAsync(ct);
        return (proc.ExitCode, await stdoutTask, await stderrTask);
    }

    private static ProcessStartInfo CreateStartInfo(string exe, IReadOnlyList<string> args, string? workingDir)
    {
        var psi = new ProcessStartInfo(exe)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        if (!string.IsNullOrEmpty(workingDir) && Directory.Exists(workingDir))
            psi.WorkingDirectory = workingDir;
        foreach (string a in args) psi.ArgumentList.Add(a);
        return psi;
    }

    private static long EstimateSourceBytes(IReadOnlyList<string> paths)
    {
        long total = 0;
        foreach (string p in paths)
        {
            try
            {
                if (File.Exists(p)) total += new FileInfo(p).Length;
                else if (Directory.Exists(p))
                {
                    foreach (string f in Directory.EnumerateFiles(p, "*", SearchOption.AllDirectories))
                        total += new FileInfo(f).Length;
                }
            }
            catch { }
        }
        return total;
    }

    public static string FormatSize(long bytes)
    {
        if (bytes < 0) return "";
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double val = bytes;
        int u = 0;
        while (val >= 1024 && u < units.Length - 1) { val /= 1024; u++; }
        return u == 0 ? $"{bytes:N0} B" : $"{val:N1} {units[u]}";
    }
}
