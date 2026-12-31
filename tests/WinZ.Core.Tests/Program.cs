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

// 1. Zip Slip / Path Traversal protection
foreach (string bad in new[] { "../../Windows/System32/evil.dll", "a/b/../../../../evil.exe", @"C:\Windows\win.ini", @"\abs\path.txt" })
{
    bool blocked = false;
    try { _ = ArchiveSecurity.GetSafeExtractPath(@"C:\Temp\Dest", bad); }
    catch (SecurityException) { blocked = true; }
    Check($"ZipSlip blocks '{bad}'", blocked);
}

// 2. Safe nested path + Long Path > 260 chars
string safe = ArchiveSecurity.GetSafeExtractPath(@"C:\Temp\Dest", "en_office_2016/setup.exe");
Check("Safe nested path resolves cleanly", safe.Equals(@"C:\Temp\Dest\en_office_2016\setup.exe", StringComparison.OrdinalIgnoreCase));

string deep = @"C:\Temp\" + string.Concat(Enumerable.Repeat(@"sub\", 70)) + "file.txt";
string extPath = LongPathHelper.ToExtendedPath(deep);
Check("LongPath > 260 gets \\\\?\\ prefix", deep.Length > 260 && extPath.StartsWith(@"\\?\"));

// 3. Multi-select archive base name
string multiName = CliArgumentHandler.SuggestArchiveBaseName([@"D:\DuAn2026\a.txt", @"D:\DuAn2026\b.txt"]);
Check("Multi-select uses parent folder name", multiName == "DuAn2026");

// 4. 7-Zip Service E2E (Add -> List -> Quick Preview in RAM -> Extract with Zip Slip check)
string tmp = Path.Combine(Path.GetTempPath(), "WinZ_CoreTest_" + Guid.NewGuid().ToString("N")[..8]);
Directory.CreateDirectory(Path.Combine(tmp, "nested"));
File.WriteAllText(Path.Combine(tmp, "nested", "demo.txt"), "Xin chao WinZ v2.0.0!", Encoding.UTF8);

var svc = new SevenZipService();
string arc = Path.Combine(tmp, "nested.7z");
var addRes = await svc.AddToArchiveAsync(new AddArchiveOptions
{
    ArchivePath = arc,
    SourcePaths = [Path.Combine(tmp, "nested")],
    Format = "7z",
    CompressionLevel = 5
});
Check("SevenZipService.AddToArchiveAsync creates .7z", addRes.Success && File.Exists(arc));

var (entries, summary) = await svc.ListArchiveAsync(arc);
Check("SevenZipService.ListArchiveAsync parses nested entries", entries.Count >= 2 && summary.FileCount == 1);

byte[]? preview = await svc.ReadEntryBytesForPreviewAsync(arc, @"nested\demo.txt");
string previewText = preview != null ? Encoding.UTF8.GetString(preview).TrimStart('\uFEFF').Trim() : "";
Check("Quick Preview reads file into RAM without full extract", previewText == "Xin chao WinZ v2.0.0!");

string outDir = Path.Combine(tmp, "out");
var extRes = await svc.ExtractArchiveAsync(new ExtractOptions { ArchivePath = arc, OutputDirectory = outDir });
Check("SevenZipService.ExtractArchiveAsync extracts safely", extRes.Success && File.Exists(Path.Combine(outDir, "nested", "demo.txt")));

Directory.Delete(tmp, recursive: true);

Console.WriteLine($"\nTOTAL: {passed} passed, {failed} failed");
return failed == 0 ? 0 : 1;
