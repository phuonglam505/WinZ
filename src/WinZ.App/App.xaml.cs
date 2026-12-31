using System.IO;
using System.Windows;
using WinZ.App.Views;
using WinZ.Core.Cli;
using WinZ.Core.Engine;
using WinZ.Core.Localization;
using WinZ.Core.Settings;
using WinZ.Core.Shell;

namespace WinZ.App;

public partial class App : Application
{
    public static void ApplyThemePreference(AppThemePreference pref)
    {
        if (Current == null) return;
#pragma warning disable WPF0001
        Current.ThemeMode = pref switch
        {
            AppThemePreference.Light => ThemeMode.Light,
            AppThemePreference.Dark => ThemeMode.Dark,
            _ => ThemeMode.System
        };
#pragma warning restore WPF0001
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += (_, exArgs) =>
        {
            MessageBox.Show($"Đã xảy ra lỗi không mong muốn:\n{exArgs.Exception.Message}", "WinZ", MessageBoxButton.OK, MessageBoxImage.Error);
            exArgs.Handled = true;
        };

        base.OnStartup(e);
        ApplyThemePreference(AppSettings.Current.Theme);

        string[] args = e.Args;
        if (args.Length > 0)
        {
            string cmd = args[0].ToLowerInvariant();
            switch (cmd)
            {
                case "--register-icons":
                case "--install":
                    HandleRegisterCommand(args);
                    Shutdown(0);
                    return;

                case "--unregister-icons":
                case "--uninstall":
                    ShellIntegrationManager.UnregisterAll();
                    Shutdown(0);
                    return;

                case "--add" when args.Length >= 2:
                    HandleAddCommand(args.Skip(1).ToList());
                    Shutdown(0);
                    return;

                case "--quick-7z" when args.Length >= 2:
                case "--quick-zip" when args.Length >= 2:
                    int qCode = HandleQuickCompress(cmd == "--quick-7z" ? "7z" : "zip", args.Skip(1).ToList());
                    Shutdown(qCode);
                    return;

                case "--extract" when args.Length >= 2:
                    HandleExtractDialogCommand(args[1]);
                    Shutdown(0);
                    return;

                case "--extract-here" when args.Length >= 2:
                    int ehCode = HandleQuickExtract(args[1], toSubfolder: false);
                    Shutdown(ehCode);
                    return;

                case "--extract-folder" when args.Length >= 2:
                    int efCode = HandleQuickExtract(args[1], toSubfolder: true);
                    Shutdown(efCode);
                    return;

                case "--test" when args.Length >= 2:
                {
                    var svc = new SevenZipService();
                    var res = ProgressDialog.Run(null, "Đang kiểm tra tệp nén...", $"Kiểm tra {Path.GetFileName(args[1])}", svc,
                        (p, ct) => svc.TestArchiveAsync(args[1], null, p, ct));
                    if (res.Success)
                        MessageBox.Show("Không tìm thấy lỗi nào trong tệp nén! Tệp hoàn toàn nguyên vẹn.", "WinZ", MessageBoxButton.OK, MessageBoxImage.Information);
                    else
                        MessageBox.Show($"Phát hiện lỗi trong tệp nén:\n{res.ErrorMessage}", "WinZ", MessageBoxButton.OK, MessageBoxImage.Error);
                    Shutdown(res.Success ? 0 : 1);
                    return;
                }
            }

            // Direct archive or folder argument -> skip startup splash, open MainWindow immediately!
            var mainDirect = new MainWindow(args[0]);
            MainWindow = mainDirect;
            mainDirect.Show();
            return;
        }

        // Launched directly with no arguments -> show fast StartupWindow with Recent Archives
        var startup = new StartupWindow();
        MainWindow = startup;
        startup.Show();
    }

    private static void HandleRegisterCommand(string[] args)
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
        if (langArg != null) LocalizationService.SetLanguage(langArg["--lang=".Length..]);

        AppSettings.Current.EnableWin10ClassicMenu = win10Menu;
        AppSettings.Current.ClassicMenuStyle = menuStyle;
        if (win11Classic.HasValue) AppSettings.Current.EnableWin11DirectMenu = win11Classic.Value;
        AppSettings.Current.Save();

        var defaultExts = FormatCatalog.All.Where(f => f.DefaultAssociate).Select(f => f.Extension).ToList();
        int count = ShellIntegrationManager.RegisterAssociations(defaultExts, win10Menu, menuStyle, win11Classic);
        if (!silent)
        {
            MessageBox.Show(string.Format(LocalizationService.T("MsgApplied"), count), "WinZ", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private static void HandleAddCommand(List<string> rawPaths)
    {
        var paths = rawPaths.Where(p => File.Exists(p) || Directory.Exists(p)).ToList();
        if (paths.Count == 0) return;
        string outDir = Path.GetDirectoryName(paths[0].TrimEnd('\\')) ?? Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        string baseName = CliArgumentHandler.SuggestArchiveBaseName(paths);

        var dlg = new AddArchiveDialog(paths, outDir, baseName);
        if (dlg.ShowDialog() == true && dlg.ResultOptions != null)
        {
            var svc = new SevenZipService();
            var res = ProgressDialog.Run(null, "Đang nén tệp...", $"Đang tạo {Path.GetFileName(dlg.ResultOptions.ArchivePath)}", svc,
                (p, ct) => svc.AddToArchiveAsync(dlg.ResultOptions, p, ct));
            if (!res.Success)
                MessageBox.Show($"Nén không thành công:\n{res.ErrorMessage}", "WinZ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static int HandleQuickCompress(string format, List<string> rawPaths)
    {
        var paths = rawPaths.Where(p => File.Exists(p) || Directory.Exists(p)).ToList();
        if (paths.Count == 0) return 1;
        string outDir = Path.GetDirectoryName(paths[0].TrimEnd('\\')) ?? Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        string baseName = CliArgumentHandler.SuggestArchiveBaseName(paths);
        string archivePath = Path.Combine(outDir, baseName + "." + format);

        var svc = new SevenZipService();
        var res = ProgressDialog.Run(null, $"Đang nén nhanh thành .{format}...", $"Đang tạo {Path.GetFileName(archivePath)}", svc,
            (p, ct) => svc.AddToArchiveAsync(new AddArchiveOptions
            {
                ArchivePath = archivePath,
                SourcePaths = paths,
                Format = format,
                CompressionLevel = 5,
                WorkingDirectory = outDir
            }, p, ct));

        if (!res.Success)
            MessageBox.Show($"Nén không thành công:\n{res.ErrorMessage}", "WinZ", MessageBoxButton.OK, MessageBoxImage.Error);
        return res.Success ? 0 : 1;
    }

    private static void HandleExtractDialogCommand(string archive)
    {
        string dest = Path.Combine(
            Path.GetDirectoryName(archive) ?? Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            Path.GetFileNameWithoutExtension(archive));
        var dlg = new ExtractDialog(archive, dest);
        if (dlg.ShowDialog() == true && dlg.ResultOptions != null)
        {
            var svc = new SevenZipService();
            var res = ProgressDialog.Run(null, "Đang giải nén...", $"Giải nén {Path.GetFileName(archive)}", svc,
                (p, ct) => svc.ExtractArchiveAsync(dlg.ResultOptions, p, ct));
            if (!res.Success)
                MessageBox.Show($"Giải nén thất bại:\n{res.ErrorMessage}", "WinZ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static int HandleQuickExtract(string archive, bool toSubfolder)
    {
        string baseDir = Path.GetDirectoryName(archive) ?? Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        string dest = toSubfolder ? Path.Combine(baseDir, Path.GetFileNameWithoutExtension(archive)) : baseDir;
        var svc = new SevenZipService();
        var res = ProgressDialog.Run(null, "Đang giải nén...", $"Giải nén {Path.GetFileName(archive)}", svc,
            (p, ct) => svc.ExtractArchiveAsync(new ExtractOptions
            {
                ArchivePath = archive,
                OutputDirectory = dest
            }, p, ct));

        if (!res.Success)
            MessageBox.Show($"Giải nén thất bại:\n{res.ErrorMessage}", "WinZ", MessageBoxButton.OK, MessageBoxImage.Error);
        return res.Success ? 0 : 1;
    }
}
