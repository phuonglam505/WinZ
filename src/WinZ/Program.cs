using WinZ.Core;
using WinZ.UI;

namespace WinZ;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        // CLI commands used by the installer, uninstaller, and Windows Explorer context menu
        if (args.Length > 0)
        {
            string cmd = args[0].ToLowerInvariant();
            switch (cmd)
            {
                case "--register-icons":
                case "--install":
                {
                    bool silent = args.Any(a => a.Equals("--silent", StringComparison.OrdinalIgnoreCase));
                    bool win10Menu = !args.Any(a => a.Equals("--no-context-menu", StringComparison.OrdinalIgnoreCase));
                    var menuStyle = args.Any(a => a.Equals("--menu-flat", StringComparison.OrdinalIgnoreCase))
                        ? ContextMenuStyle.Flat
                        : ContextMenuStyle.Cascading;
                    bool? win11Classic = args.Any(a => a.Equals("--win11-classic", StringComparison.OrdinalIgnoreCase))
                        ? true
                        : args.Any(a => a.Equals("--win11-modern", StringComparison.OrdinalIgnoreCase)) ? false : null;

                    var langArg = args.FirstOrDefault(a => a.StartsWith("--lang=", StringComparison.OrdinalIgnoreCase));
                    if (langArg != null)
                    {
                        LocalizationManager.SetLanguage(langArg["--lang=".Length..]);
                    }

                    AppSettings.Current.EnableWin10ClassicMenu = win10Menu;
                    AppSettings.Current.ClassicMenuStyle = menuStyle;
                    if (win11Classic.HasValue) AppSettings.Current.EnableWin11DirectMenu = win11Classic.Value;
                    AppSettings.Current.Save();

                    var defaultExts = FormatCatalog.All
                        .Where(f => f.DefaultAssociate)
                        .Select(f => f.Extension)
                        .ToList();
                    int count = FileAssociationManager.RegisterAssociations(
                        defaultExts,
                        registerContextMenu: win10Menu,
                        menuStyle: menuStyle,
                        enableWin11ClassicMenu: win11Classic);
                    if (!silent)
                    {
                        MessageBox.Show(
                            string.Format(LocalizationManager.T("MsgApplied"), count),
                            "WinZ Installer",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                    return 0;
                }

                case "--unregister-icons":
                case "--uninstall":
                {
                    FileAssociationManager.UnregisterAll();
                    return 0;
                }

                case "--add" when args.Length >= 2:
                {
                    var paths = args.Skip(1).Where(p => File.Exists(p) || Directory.Exists(p)).ToList();
                    if (paths.Count == 0) return 1;
                    string outDir = Path.GetDirectoryName(paths[0]) ?? Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                    string baseName = paths.Count == 1 ? Path.GetFileNameWithoutExtension(paths[0]) : new DirectoryInfo(outDir).Name;
                    using var dlg = new AddArchiveDialog(paths, outDir, baseName);
                    if (dlg.ShowDialog() == DialogResult.OK && dlg.Options != null)
                    {
                        var res = ProgressDialog.RunOperation(
                            null,
                            "Đang nén tệp (WinZ)...",
                            $"Đang tạo {Path.GetFileName(dlg.Options.ArchivePath)}",
                            (prog, ct) => SevenZipEngine.AddToArchiveAsync(dlg.Options, prog, ct));
                        if (!res.Success)
                            MessageBox.Show($"Nén không thành công:\n{res.ErrorMessage}", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    return 0;
                }

                case "--quick-7z" when args.Length >= 2:
                case "--quick-zip" when args.Length >= 2:
                {
                    string format = cmd == "--quick-7z" ? "7z" : "zip";
                    string ext = "." + format;
                    string src = args[1];
                    string outDir = Path.GetDirectoryName(src) ?? Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                    string archivePath = Path.Combine(outDir, Path.GetFileNameWithoutExtension(src) + ext);

                    var res = ProgressDialog.RunOperation(
                        null,
                        $"Đang nén nhanh thành {ext} (WinZ)...",
                        $"Đang tạo {Path.GetFileName(archivePath)}",
                        (prog, ct) => SevenZipEngine.AddToArchiveAsync(new AddArchiveOptions
                        {
                            ArchivePath = archivePath,
                            SourcePaths = [src],
                            Format = format,
                            CompressionLevel = 5,
                            WorkingDirectory = outDir
                        }, prog, ct));

                    if (!res.Success)
                        MessageBox.Show($"Nén không thành công:\n{res.ErrorMessage}", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return res.Success ? 0 : 1;
                }

                case "--extract" when args.Length >= 2:
                {
                    string archive = args[1];
                    string dest = Path.Combine(
                        Path.GetDirectoryName(archive) ?? Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                        Path.GetFileNameWithoutExtension(archive));
                    using var dlg = new ExtractDialog(archive, dest);
                    if (dlg.ShowDialog() == DialogResult.OK && dlg.Options != null)
                    {
                        var res = ProgressDialog.RunOperation(
                            null,
                            "Đang giải nén (WinZ)...",
                            $"Giải nén {Path.GetFileName(archive)}",
                            (prog, ct) => SevenZipEngine.ExtractArchiveAsync(dlg.Options, prog, ct));
                        if (!res.Success)
                            MessageBox.Show($"Giải nén thất bại:\n{res.ErrorMessage}", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    return 0;
                }

                case "--extract-here" when args.Length >= 2:
                {
                    string archive = args[1];
                    string dest = Path.GetDirectoryName(archive) ?? Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                    var res = ProgressDialog.RunOperation(
                        null,
                        "Giải nén tại đây (WinZ)...",
                        $"Đang giải nén {Path.GetFileName(archive)}",
                        (prog, ct) => SevenZipEngine.ExtractArchiveAsync(new ExtractOptions
                        {
                            ArchivePath = archive,
                            OutputDirectory = dest
                        }, prog, ct));
                    if (!res.Success)
                        MessageBox.Show($"Giải nén thất bại:\n{res.ErrorMessage}", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return res.Success ? 0 : 1;
                }

                case "--extract-folder" when args.Length >= 2:
                {
                    string archive = args[1];
                    string dest = Path.Combine(
                        Path.GetDirectoryName(archive) ?? Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                        Path.GetFileNameWithoutExtension(archive));
                    var res = ProgressDialog.RunOperation(
                        null,
                        "Giải nén vào thư mục riêng (WinZ)...",
                        $"Đang giải nén vào {Path.GetFileName(dest)}\\",
                        (prog, ct) => SevenZipEngine.ExtractArchiveAsync(new ExtractOptions
                        {
                            ArchivePath = archive,
                            OutputDirectory = dest
                        }, prog, ct));
                    if (!res.Success)
                        MessageBox.Show($"Giải nén thất bại:\n{res.ErrorMessage}", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return res.Success ? 0 : 1;
                }
            }
        }

        string? initialPath = args.Length > 0 ? args[0] : null;
        Application.Run(new MainForm(initialPath));
        return 0;
    }
}
