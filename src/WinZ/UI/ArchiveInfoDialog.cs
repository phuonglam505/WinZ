using WinZ.Core;

namespace WinZ.UI;

public sealed class ArchiveInfoDialog : Form
{
    public ArchiveInfoDialog(ArchiveSummary summary)
    {
        Text = $"Thông tin tệp nén - {Path.GetFileName(summary.FilePath)}";
        Size = new Size(460, 320);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9f);

        double ratio = summary.TotalUncompressedSize > 0
            ? (1.0 - (double)summary.PhysicalSize / summary.TotalUncompressedSize) * 100.0
            : 0;

        string infoText =
            $"Tệp nén:         {summary.FilePath}\r\n" +
            $"Định dạng:       {summary.ArchiveType}\r\n" +
            $"Thuật toán:      {(string.IsNullOrEmpty(summary.Method) ? "Mặc định" : summary.Method)}\r\n" +
            $"Nén khối Solid:  {(summary.Solid ? "Có" : "Không")}\r\n" +
            $"Mã hóa:          {(summary.HasEncryptedEntries ? "Có (Bảo vệ bằng mật khẩu)" : "Không")}\r\n" +
            $"--------------------------------------------------\r\n" +
            $"Số tệp tin:      {summary.FileCount:N0}\r\n" +
            $"Số thư mục:      {summary.FolderCount:N0}\r\n" +
            $"Dung lượng gốc:  {SevenZipEngine.FormatSize(summary.TotalUncompressedSize)} ({summary.TotalUncompressedSize:N0} bytes)\r\n" +
            $"Dung lượng nén:  {SevenZipEngine.FormatSize(summary.PhysicalSize)} ({summary.PhysicalSize:N0} bytes)\r\n" +
            $"Tỷ lệ tiết kiệm: {ratio:N1}%";

        var txt = new TextBox
        {
            Text = infoText,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Location = new Point(16, 16),
            Size = new Size(412, 212),
            Font = new Font("Consolas", 9.5f),
            BackColor = SystemColors.Window
        };

        var btnClose = new Button
        {
            Text = "Đóng",
            Location = new Point(340, 238),
            Size = new Size(88, 30),
            DialogResult = DialogResult.OK
        };

        AcceptButton = btnClose;
        CancelButton = btnClose;
        Controls.AddRange([txt, btnClose]);
    }
}
