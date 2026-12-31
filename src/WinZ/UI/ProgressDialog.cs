using WinZ.Core;

namespace WinZ.UI;

public sealed class ProgressDialog : Form
{
    private readonly Label _lblAction;
    private readonly Label _lblStatus;
    private readonly ProgressBar _progressBar;
    private readonly Label _lblPercent;
    private readonly Button _btnCancel;
    private CancellationTokenSource? _cts;

    public OperationResult? Result { get; private set; }

    public ProgressDialog(string title, string actionDescription)
    {
        Text = title;
        Size = new Size(480, 195);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9f);

        _lblAction = new Label
        {
            Text = actionDescription,
            Location = new Point(16, 14),
            Size = new Size(432, 22),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            AutoEllipsis = true
        };

        _lblStatus = new Label
        {
            Text = "Đang khởi tạo 7-Zip engine...",
            Location = new Point(16, 40),
            Size = new Size(375, 22),
            AutoEllipsis = true
        };

        _lblPercent = new Label
        {
            Text = "0%",
            Location = new Point(396, 40),
            Size = new Size(52, 22),
            TextAlign = ContentAlignment.MiddleRight,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold)
        };

        _progressBar = new ProgressBar
        {
            Location = new Point(16, 68),
            Size = new Size(432, 24),
            Minimum = 0,
            Maximum = 100,
            Style = ProgressBarStyle.Continuous
        };

        _btnCancel = new Button
        {
            Text = "Hủy bỏ (Cancel)",
            Location = new Point(332, 108),
            Size = new Size(116, 30)
        };
        _btnCancel.Click += (_, _) =>
        {
            _btnCancel.Enabled = false;
            _lblStatus.Text = "Đang hủy thao tác...";
            _cts?.Cancel();
        };

        Controls.AddRange([_lblAction, _lblStatus, _lblPercent, _progressBar, _btnCancel]);
    }

    public static OperationResult RunOperation(
        IWin32Window? owner,
        string title,
        string description,
        Func<IProgress<OperationProgress>, CancellationToken, Task<OperationResult>> work)
    {
        using var dlg = new ProgressDialog(title, description);
        dlg.Shown += async (_, _) =>
        {
            dlg._cts = new CancellationTokenSource();
            var progress = new Progress<OperationProgress>(p =>
            {
                if (dlg.IsDisposed) return;
                if (p.Percent >= 0)
                {
                    dlg._progressBar.Value = Math.Clamp(p.Percent, 0, 100);
                    dlg._lblPercent.Text = $"{p.Percent}%";
                }
                if (!string.IsNullOrWhiteSpace(p.StatusText))
                {
                    dlg._lblStatus.Text = p.StatusText;
                }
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
                if (!dlg.IsDisposed) dlg.Close();
            }
        };

        dlg.ShowDialog(owner);
        return dlg.Result ?? new OperationResult(false, -1, "", "Thao tác không hoàn tất.");
    }
}
