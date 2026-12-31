using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace WinZ.Core;

public enum OverwriteMode
{
    OverwriteAll,      // -aoa
    SkipExisting,      // -aos
    RenameExtracted,   // -aou
    RenameExisting     // -aot
}

public sealed class AddArchiveOptions
{
    public required string ArchivePath { get; init; }
    public required IReadOnlyList<string> SourcePaths { get; init; }
    public string Format { get; init; } = "7z"; // 7z, zip, tar, gzip, bzip2, xz, wim
    public int CompressionLevel { get; init; } = 5; // 0, 1, 3, 5, 7, 9
    public string? SplitVolume { get; init; } // e.g., "10m", "100m", "700m", "4g"
    public string? Password { get; init; }
    public bool EncryptHeaders { get; init; }
    public bool SolidArchive { get; init; } = true;
    public bool DeleteAfterArchiving { get; init; }
    public string? WorkingDirectory { get; init; }
}

public sealed class ExtractOptions
{
    public required string ArchivePath { get; init; }
    public required string OutputDirectory { get; init; }
    public IReadOnlyList<string>? SpecificEntries { get; init; }
    public bool KeepFullPaths { get; init; } = true;
    public OverwriteMode Overwrite { get; init; } = OverwriteMode.OverwriteAll;
    public string? Password { get; init; }
}

public sealed record OperationProgress(int Percent, string StatusText);

public sealed record OperationResult(bool Success, int ExitCode, string Output, string ErrorMessage);

public static partial class SevenZipEngine
{
    [GeneratedRegex(@"^\s*(\d{1,3})%(.*)$")]
    private static partial Regex ProgressRegex();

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
        {
            if (File.Exists(c)) return c;
        }

        // Check PATH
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

    public static string RequireExecutable()
    {
        return FindExecutable()
            ?? throw new FileNotFoundException(
                "Không tìm thấy engine 7-Zip (7z.exe). Vui lòng cài đặt lại WinZ hoặc kiểm tra thư mục 7z\\.");
    }

    public static async Task<(List<ArchiveEntry> Entries, ArchiveSummary Summary)> ListArchiveAsync(
        string archivePath,
        string? password = null,
        CancellationToken ct = default)
    {
        string exe = RequireExecutable();
        var args = new List<string> { "l", "-slt", "-sccUTF-8", "-y" };
        args.Add(string.IsNullOrEmpty(password) ? "-p" : $"-p{password}");
        args.Add(archivePath);

        var (exitCode, stdout, stderr) = await RunProcessCaptureAsync(exe, args, null, ct);

        if (exitCode != 0 && string.IsNullOrWhiteSpace(stdout))
        {
            string msg = string.IsNullOrWhiteSpace(stderr) ? $"7z exited with code {exitCode}" : stderr.Trim();
            throw new InvalidOperationException(msg);
        }

        if (stderr.Contains("Wrong password", StringComparison.OrdinalIgnoreCase) ||
            stdout.Contains("Wrong password", StringComparison.OrdinalIgnoreCase) ||
            stderr.Contains("Can not open encrypted archive", StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Mật khẩu không đúng hoặc tệp nén được mã hóa.");
        }

        return ParseSltOutput(archivePath, stdout);
    }

    public static async Task<OperationResult> AddToArchiveAsync(
        AddArchiveOptions options,
        IProgress<OperationProgress>? progress = null,
        CancellationToken ct = default)
    {
        string exe = RequireExecutable();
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
        {
            args.Add(options.SolidArchive ? "-ms=on" : "-ms=off");
        }

        if (!string.IsNullOrWhiteSpace(options.SplitVolume))
        {
            args.Add($"-v{options.SplitVolume.Trim()}");
        }

        if (!string.IsNullOrEmpty(options.Password))
        {
            args.Add($"-p{options.Password}");
            if (options.EncryptHeaders && options.Format.Equals("7z", StringComparison.OrdinalIgnoreCase))
            {
                args.Add("-mhe=on");
            }
        }

        if (options.DeleteAfterArchiving)
        {
            args.Add("-sdel");
        }

        args.Add("--");
        args.Add(options.ArchivePath);
        args.AddRange(options.SourcePaths);

        return await RunWithProgressAsync(exe, args, options.WorkingDirectory, progress, ct);
    }

    public static async Task<OperationResult> ExtractArchiveAsync(
        ExtractOptions options,
        IProgress<OperationProgress>? progress = null,
        CancellationToken ct = default)
    {
        string exe = RequireExecutable();
        Directory.CreateDirectory(options.OutputDirectory);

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
            $"-o{options.OutputDirectory}",
            overwriteFlag,
            "-sccUTF-8",
            "-bsp1",
            "-y",
            string.IsNullOrEmpty(options.Password) ? "-p" : $"-p{options.Password}",
            "--",
            options.ArchivePath
        };

        if (options.SpecificEntries is { Count: > 0 })
        {
            args.AddRange(options.SpecificEntries);
        }

        return await RunWithProgressAsync(exe, args, null, progress, ct);
    }

    public static async Task<OperationResult> TestArchiveAsync(
        string archivePath,
        string? password = null,
        IProgress<OperationProgress>? progress = null,
        CancellationToken ct = default)
    {
        string exe = RequireExecutable();
        var args = new List<string>
        {
            "t",
            "-sccUTF-8",
            "-bsp1",
            "-y",
            string.IsNullOrEmpty(password) ? "-p" : $"-p{password}",
            "--",
            archivePath
        };

        return await RunWithProgressAsync(exe, args, null, progress, ct);
    }

    public static async Task<OperationResult> DeleteFromArchiveAsync(
        string archivePath,
        IReadOnlyList<string> entries,
        string? password = null,
        IProgress<OperationProgress>? progress = null,
        CancellationToken ct = default)
    {
        string exe = RequireExecutable();
        var args = new List<string>
        {
            "d",
            "-sccUTF-8",
            "-bsp1",
            "-y",
            string.IsNullOrEmpty(password) ? "-p" : $"-p{password}",
            "--",
            archivePath
        };
        args.AddRange(entries);

        return await RunWithProgressAsync(exe, args, null, progress, ct);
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
            while (normalized.StartsWith(".\\", StringComparison.Ordinal))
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
            if (line == "----------")
            {
                inEntriesSection = true;
                continue;
            }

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
                        case "Headers Size": if (long.TryParse(val, out long hs)) summary.HeadersSize = hs; break;
                        case "Method": summary.Method = val; break;
                        case "Solid": summary.Solid = val == "+"; break;
                    }
                }
                continue;
            }

            if (string.IsNullOrWhiteSpace(line))
            {
                CommitCurrent();
                continue;
            }

            int idx = line.IndexOf(" = ", StringComparison.Ordinal);
            if (idx <= 0) continue;

            string k = line[..idx].Trim();
            string v = line[(idx + 3)..].Trim();

            if (k == "Path")
            {
                CommitCurrent();
                current = new ArchiveEntry { FullPath = v };
                continue;
            }

            if (current == null) continue;

            switch (k)
            {
                case "Folder":
                    current.IsDirectory = v == "+";
                    break;
                case "Size":
                    if (long.TryParse(v, out long sz)) current.Size = sz;
                    break;
                case "Packed Size":
                    if (long.TryParse(v, out long psz)) current.PackedSize = psz;
                    break;
                case "Modified":
                    if (DateTime.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var dt))
                        current.Modified = dt;
                    break;
                case "Attributes":
                    current.Attributes = v;
                    if (v.Contains('D')) current.IsDirectory = true;
                    break;
                case "CRC":
                    current.Crc = v;
                    break;
                case "Method":
                    current.Method = v;
                    break;
                case "Encrypted":
                    current.Encrypted = v == "+";
                    break;
            }
        }

        CommitCurrent();
        return (entries, summary);
    }

    private static async Task<(int ExitCode, string Stdout, string Stderr)> RunProcessCaptureAsync(
        string exe,
        IReadOnlyList<string> args,
        string? workingDir,
        CancellationToken ct)
    {
        var psi = CreateStartInfo(exe, args, workingDir);
        using var proc = new Process { StartInfo = psi };
        proc.Start();

        var stdoutTask = proc.StandardOutput.ReadToEndAsync(ct);
        var stderrTask = proc.StandardError.ReadToEndAsync(ct);
        await proc.WaitForExitAsync(ct);

        return (proc.ExitCode, await stdoutTask, await stderrTask);
    }

    private static async Task<OperationResult> RunWithProgressAsync(
        string exe,
        IReadOnlyList<string> args,
        string? workingDir,
        IProgress<OperationProgress>? progress,
        CancellationToken ct)
    {
        var psi = CreateStartInfo(exe, args, workingDir);
        using var proc = new Process { StartInfo = psi };
        var outputBuilder = new StringBuilder();
        var errorBuilder = new StringBuilder();

        proc.Start();

        using var reg = ct.Register(() =>
        {
            try { if (!proc.HasExited) proc.Kill(entireProcessTree: true); } catch { }
        });

        var stderrTask = Task.Run(async () =>
        {
            while (await proc.StandardError.ReadLineAsync() is { } errLine)
            {
                errorBuilder.AppendLine(errLine);
            }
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
                    if (ch == '\r' || ch == '\n')
                    {
                        if (lineBuf.Length > 0)
                        {
                            string line = lineBuf.ToString();
                            lineBuf.Clear();
                            ProcessProgressLine(line, outputBuilder, progress);
                        }
                    }
                    else
                    {
                        lineBuf.Append(ch);
                    }
                }
            }

            if (lineBuf.Length > 0)
            {
                ProcessProgressLine(lineBuf.ToString(), outputBuilder, progress);
            }
        }, ct);

        try
        {
            await Task.WhenAll(stdoutTask, stderrTask, proc.WaitForExitAsync(ct));
        }
        catch (OperationCanceledException)
        {
            return new OperationResult(false, -1, outputBuilder.ToString(), "Thao tác đã bị hủy bởi người dùng.");
        }

        bool ok = proc.ExitCode == 0;
        if (ok) progress?.Report(new OperationProgress(100, "Hoàn tất!"));

        string errMsg = errorBuilder.ToString().Trim();
        if (!ok && string.IsNullOrEmpty(errMsg))
        {
            errMsg = outputBuilder.ToString().Trim();
        }

        return new OperationResult(ok, proc.ExitCode, outputBuilder.ToString(), errMsg);
    }

    private static void ProcessProgressLine(string line, StringBuilder output, IProgress<OperationProgress>? progress)
    {
        string trimmed = line.Trim();
        if (string.IsNullOrEmpty(trimmed)) return;

        var m = ProgressRegex().Match(trimmed);
        if (m.Success && int.TryParse(m.Groups[1].Value, out int pct))
        {
            string status = m.Groups[2].Value.Trim();
            if (string.IsNullOrEmpty(status)) status = $"Đang xử lý... {pct}%";
            progress?.Report(new OperationProgress(Math.Clamp(pct, 0, 100), status));
        }
        else
        {
            output.AppendLine(trimmed);
            if (trimmed.StartsWith("Extracting ", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("Compressing ", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("Testing ", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("+ ") || trimmed.StartsWith("- "))
            {
                progress?.Report(new OperationProgress(-1, trimmed));
            }
        }
    }

    private static ProcessStartInfo CreateStartInfo(string exe, IReadOnlyList<string> args, string? workingDir)
    {
        var psi = new ProcessStartInfo
        {
            FileName = exe,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        if (!string.IsNullOrEmpty(workingDir) && Directory.Exists(workingDir))
        {
            psi.WorkingDirectory = workingDir;
        }
        foreach (string a in args)
        {
            psi.ArgumentList.Add(a);
        }
        return psi;
    }

    public static string FormatSize(long bytes)
    {
        if (bytes < 0) return "";
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double val = bytes;
        int u = 0;
        while (val >= 1024 && u < units.Length - 1)
        {
            val /= 1024;
            u++;
        }
        return u == 0 ? $"{bytes:N0} B" : $"{val:N1} {units[u]}";
    }
}
