using System.IO;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using WinZ.App.Themes;
using WinZ.Core.Engine;
using WinZ.Core.Settings;
using WinZ.Core.Shell;

namespace WinZ.App.Views;

public partial class StartupWindow : Window
{
    public StartupWindow()
    {
        InitializeComponent();
        MicaHelper.TryEnableMica(this);

        string? engine = SevenZipService.FindExecutable();
        TxtEngineStatus.Text = engine != null
            ? $"✓ Lõi 7-Zip sẵn sàng ({Path.GetFileName(engine)})"
            : "⚠ Chưa tìm thấy 7z.exe!";

        foreach (string path in AppSettings.Current.RecentArchives)
        {
            if (File.Exists(path)) LstRecent.Items.Add(path);
        }
        if (LstRecent.Items.Count == 0)
        {
            LstRecent.Items.Add("(Chưa có tệp nén nào được mở gần đây)");
            LstRecent.IsEnabled = false;
        }
    }

    private void OnOpenArchiveClick(object sender, RoutedEventArgs e)
    {
        var ofd = new OpenFileDialog
        {
            Title = "Chọn tệp nén cần mở",
            Filter = FormatCatalog.BuildOpenFileFilter()
        };
        if (ofd.ShowDialog(this) == true)
        {
            LaunchMain(ofd.FileName);
        }
    }

    private void OnOpenManagerClick(object sender, RoutedEventArgs e) => LaunchMain(null);

    private void OnOpenSettingsClick(object sender, RoutedEventArgs e)
    {
        var dlg = new SettingsDialog { Owner = this };
        dlg.ShowDialog();
    }

    private void OnRecentDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (LstRecent.SelectedItem is string path && File.Exists(path))
        {
            LaunchMain(path);
        }
    }

    private void LaunchMain(string? initialPath)
    {
        var main = new MainWindow(initialPath);
        Application.Current.MainWindow = main;
        main.Show();
        Close();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
