using System.Windows;
using WinZ.App.Themes;
using WinZ.Core.Engine;

namespace WinZ.App.Views;

public partial class ProgressDialog : Window
{
    private readonly SevenZipService _service;
    private CancellationTokenSource? _cts;

    public OperationResult? Result { get; private set; }

    public ProgressDialog(string title, string actionDescription, SevenZipService service)
    {
        InitializeComponent();
        MicaHelper.TryEnableMica(this);
        Title = title;
        TxtAction.Text = actionDescription;
        _service = service;
    }

    public static OperationResult Run(
        Window? owner,
        string title,
        string description,
        SevenZipService service,
        Func<IProgress<TransferProgress>, CancellationToken, Task<OperationResult>> work)
    {
        var dlg = new ProgressDialog(title, description, service);
        if (owner != null && owner.IsLoaded) dlg.Owner = owner;
        else dlg.WindowStartupLocation = WindowStartupLocation.CenterScreen;

        dlg.Loaded += async (_, _) =>
        {
            dlg._cts = new CancellationTokenSource();
            var progress = new Progress<TransferProgress>(p =>
            {
                if (p.Percent >= 0)
                {
                    dlg.BarProgress.Value = Math.Clamp(p.Percent, 0, 100);
                    dlg.TxtPercent.Text = $"{p.Percent}%";
                }
                if (!string.IsNullOrWhiteSpace(p.StatusText))
                    dlg.TxtStatus.Text = p.StatusText;
                if (p.SpeedMBps > 0.01)
                    dlg.TxtSpeed.Text = $"Tốc độ: {p.SpeedMBps:N1} MB/s";
                if (p.Eta.HasValue)
                    dlg.TxtEta.Text = $"Còn lại: {p.Eta.Value:mm\\:ss}";
            });

            try
            {
                dlg.Result = await work(progress, dlg._cts.Token);
            }
            catch (Exception ex)
            {
                dlg.Result = new OperationResult(false, -1, "", ex.Message);
            }
            finally
            {
                dlg._cts.Dispose();
                dlg._cts = null;
                dlg.Close();
            }
        };

        dlg.ShowDialog();
        return dlg.Result ?? new OperationResult(false, -1, "", "Thao tác không hoàn tất.");
    }

    private void OnPauseClick(object sender, RoutedEventArgs e)
    {
        bool paused = _service.TogglePause();
        BtnPause.Content = paused ? "Tiếp tục" : "Tạm dừng";
        TxtStatus.Text = paused ? "Đã tạm dừng..." : "Đang tiếp tục...";
    }

    private void OnBackgroundClick(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void OnCancelClick(object sender, RoutedEventArgs e)
    {
        BtnCancel.IsEnabled = false;
        BtnPause.IsEnabled = false;
        TxtStatus.Text = "Đang hủy thao tác...";
        _cts?.Cancel();
    }
}
