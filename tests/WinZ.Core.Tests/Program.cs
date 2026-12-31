using System.Security;
using System.Text;
using WinZ.Core.Cli;
using WinZ.Core.Engine;
using WinZ.Core.Security;

int passed = 0, failed = 0;

void Check(string name, bool condition)
{
    if (condition) { passed++; Console.WriteLine($"[PASS] {name}"); }
    else { failed++; Console.WriteLine($"[FAIL] {name}"); }
}

// 1. Zip Slip & Malicious Symlink protection
foreach (string bad in new[] { "../../Windows/System32/evil.dll", "a/b/../../../../evil.exe", @"C:\Windows\win.ini", @"\abs\path.txt" })
{
    bool blocked = false;
    try { _ = ArchiveSecurity.GetSafeExtractPath(@"C:\Temp\Dest", bad); }
    catch (SecurityException) { blocked = true; }
    Check($"ZipSlip blocks '{bad}'", blocked);
}

bool symlinkBlocked = false;
try { ArchiveSecurity.ValidateEntryNotMaliciousSymlink("link_to_sys", "L"); }
catch (SecurityException) { symlinkBlocked = true; }
Check("Symlink guard blocks malicious symlink attribute", symlinkBlocked);

// 2. Long Path > 260 chars
string deep = @"C:\Temp\" + string.Concat(Enumerable.Repeat(@"sub\", 70)) + "file.txt";
string extPath = LongPathHelper.ToExtendedPath(deep);
Check("LongPath > 260 gets \\\\?\\ prefix", deep.Length > 260 && extPath.StartsWith(@"\\?\"));

// 3. Multi-select archive base name (with Vietnamese Unicode)
string multiName = CliArgumentHandler.SuggestArchiveBaseName([@"D:\Dự Án Tiếng Việt 2026\a.txt", @"D:\Dự Án Tiếng Việt 2026\b.txt"]);
Check("Multi-select Unicode parent folder name", multiName == "Dự Án Tiếng Việt 2026");

// 4. Vietnamese Unicode filename E2E (Add -> List -> Quick Preview -> Extract)
string tmp = Path.Combine(Path.GetTempPath(), "WinZ_Test_" + Guid.NewGuid().ToString("N")[..8]);
string vnFolder = Path.Combine(tmp, "Tài liệu tiếng Việt");
Directory.CreateDirectory(vnFolder);
string vnFile = Path.Combine(vnFolder, "Báo cáo tổng hợp năm 2026 — Đặng Phương Lâm.txt");
File.WriteAllText(vnFile, "Nội dung tiếng Việt có dấu 100% chuẩn UTF-8!", Encoding.UTF8);

var svc = new SevenZipService();
string arc = Path.Combine(tmp, "Tài liệu nén.7z");
var addRes = await svc.AddToArchiveAsync(new AddArchiveOptions
{
    ArchivePath = arc,
    SourcePaths = [vnFolder],
    Format = "7z",
    CompressionLevel = 5
});
Check("Vietnamese Unicode archive creation (.7z)", addRes.Success && File.Exists(arc));

var (entries, summary) = await svc.ListArchiveAsync(arc);
var vnEntry = entries.FirstOrDefault(e => e.Name.Contains("Báo cáo tổng hợp"));
Check("Vietnamese Unicode listing parses accented filename", vnEntry != null && summary.FileCount == 1);

byte[]? preview = vnEntry != null ? await svc.ReadEntryBytesForPreviewAsync(arc, vnEntry.FullPath) : null;
string previewText = preview != null ? Encoding.UTF8.GetString(preview).TrimStart('\uFEFF').Trim() : "";
Check("Quick Preview reads Vietnamese UTF-8 file from RAM", previewText == "Nội dung tiếng Việt có dấu 100% chuẩn UTF-8!");

string outDir = Path.Combine(tmp, "Giải nén");
var extRes = await svc.ExtractArchiveAsync(new ExtractOptions { ArchivePath = arc, OutputDirectory = outDir });
Check("Vietnamese Unicode extraction succeeds", extRes.Success && File.Exists(Path.Combine(outDir, "Tài liệu tiếng Việt", "Báo cáo tổng hợp năm 2026 — Đặng Phương Lâm.txt")));

// 5. Locked file handling (FileShare.None)
string lockedFile = Path.Combine(tmp, "locked.bin");
using (var fs = new FileStream(lockedFile, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
{
    fs.Write(new byte[1024]);
    fs.Flush();
    var lockedRes = await svc.AddToArchiveAsync(new AddArchiveOptions
    {
        ArchivePath = Path.Combine(tmp, "locked.7z"),
        SourcePaths = [lockedFile],
        Format = "7z"
    });
    Check("Locked file handled gracefully without hanging", !lockedRes.Success || lockedRes.ExitCode != 0);
}

// 6. Mid-operation CancellationToken test
using (var cts = new CancellationTokenSource())
{
    cts.Cancel();
    var cancelRes = await svc.AddToArchiveAsync(new AddArchiveOptions
    {
        ArchivePath = Path.Combine(tmp, "cancelled.7z"),
        SourcePaths = [vnFolder],
        Format = "7z"
    }, ct: cts.Token);
    Check("CancellationToken cancels cleanly", !cancelRes.Success);
}

Directory.Delete(tmp, recursive: true);

Console.WriteLine($"\nTOTAL: {passed} passed, {failed} failed");
return failed == 0 ? 0 : 1;
