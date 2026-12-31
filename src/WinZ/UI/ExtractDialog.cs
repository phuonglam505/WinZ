using WinZ.Core;

namespace WinZ.UI;

public sealed class ExtractDialog : Form
{
    private readonly TextBox _txtDestPath;
    private readonly RadioButton _rbOverwrite;
    private readonly RadioButton _rbSkip;
    private readonly RadioButton _rbRenameNew;
    private readonly RadioButton _rbRenameOld;
    private readonly CheckBox _chkFullPaths;
    private readonly CheckBox _chkOpenAfter;
    private readonly TextBox _txtPassword;

    private readonly string _archivePath;
    private readonly IReadOnlyList<string>? _specificEntries;

    public ExtractOptions? Options { get; private set; }
    public bool OpenFolderAfter => _chkOpenAfter.Checked;

    public ExtractDialog(string archivePath, string defaultDestDir, IReadOnlyList<string>? specificEntries = null, string? presetPassword = null)
    {
        _archivePath = archivePath;
        _specificEntries = specificEntries;

        Text = "Đường dẫn và tùy chọn giải nén (WinZ)";
        Size = new Size(510, 355);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9f);

        var lblDest = new Label { Text = "Thư mục đích (Destination path):", Location = new Point(16, 14), AutoSize = true };
        _txtDestPath = new TextBox
        {
            Text = defaultDestDir,
            Location = new Point(16, 36),
            Size = new Size(382, 24)
        };
        var btnBrowse = new Button { Text = "Duyệt...", Location = new Point(406, 35), Size = new Size(76, 26) };
        btnBrowse.Click += (_, _) =>
        {
            using var fbd = new FolderBrowserDialog
            {
                Description = "Chọn thư mục giải nén",
                SelectedPath = Directory.Exists(_txtDestPath.Text) ? _txtDestPath.Text : Environment.GetFolderPath(Environment.SpecialFolder.Desktop)
            };
            if (fbd.ShowDialog(this) == DialogResult.OK)
            {
                _txtDestPath.Text = fbd.SelectedPath;
            }
        };

        // Overwrite mode
        var grpOverwrite = new GroupBox
        {
            Text = "Chế độ ghi đè (Overwrite mode)",
            Location = new Point(16, 72),
            Size = new Size(235, 134)
        };
        _rbOverwrite = new RadioButton { Text = "Ghi đè không hỏi (Overwrite all)", Location = new Point(12, 24), AutoSize = true, Checked = true };
        _rbSkip = new RadioButton { Text = "Bỏ qua tệp đã có (Skip existing)", Location = new Point(12, 50), AutoSize = true };
        _rbRenameNew = new RadioButton { Text = "Tự đổi tên tệp mới", Location = new Point(12, 76), AutoSize = true };
        _rbRenameOld = new RadioButton { Text = "Tự đổi tên tệp cũ", Location = new Point(12, 102), AutoSize = true };
        grpOverwrite.Controls.AddRange([_rbOverwrite, _rbSkip, _rbRenameNew, _rbRenameOld]);

        // Misc options
        var grpMisc = new GroupBox
        {
            Text = "Tùy chọn khác",
            Location = new Point(262, 72),
            Size = new Size(220, 134)
        };
        _chkFullPaths = new CheckBox { Text = "Giữ nguyên cấu trúc thư mục", Location = new Point(12, 28), AutoSize = true, Checked = true };
        _chkOpenAfter = new CheckBox { Text = "Mở thư mục sau khi giải nén", Location = new Point(12, 58), AutoSize = true, Checked = true };
        var lblNote = new Label
        {
            Text = specificEntries is { Count: > 0 }
                ? $"Đang chọn: {specificEntries.Count} mục"
                : "Giải nén toàn bộ tệp nén",
            Location = new Point(12, 94),
            Size = new Size(196, 26),
            ForeColor = Color.FromArgb(40, 96, 168)
        };
        grpMisc.Controls.AddRange([_chkFullPaths, _chkOpenAfter, lblNote]);

        // Password
        var lblPwd = new Label { Text = "Mật khẩu (nếu có):", Location = new Point(16, 222), AutoSize = true };
        _txtPassword = new TextBox
        {
            Text = presetPassword ?? "",
            Location = new Point(136, 218),
            Size = new Size(220, 24),
            UseSystemPasswordChar = true
        };

        var btnOk = new Button
        {
            Text = "Giải nén (OK)",
            Location = new Point(276, 268),
            Size = new Size(110, 32),
            DialogResult = DialogResult.OK
        };
        btnOk.Click += OnOk;

        var btnCancel = new Button
        {
            Text = "Hủy bỏ",
            Location = new Point(394, 268),
            Size = new Size(88, 32),
            DialogResult = DialogResult.Cancel
        };

        AcceptButton = btnOk;
        CancelButton = btnCancel;
        Controls.AddRange([lblDest, _txtDestPath, btnBrowse, grpOverwrite, grpMisc, lblPwd, _txtPassword, btnOk, btnCancel]);
    }

    private void OnOk(object? sender, EventArgs e)
    {
        string dest = _txtDestPath.Text.Trim();
        if (string.IsNullOrEmpty(dest))
        {
            MessageBox.Show(this, "Vui lòng chọn thư mục giải nén.", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            DialogResult = DialogResult.None;
            return;
        }

        OverwriteMode mode = OverwriteMode.OverwriteAll;
        if (_rbSkip.Checked) mode = OverwriteMode.SkipExisting;
        else if (_rbRenameNew.Checked) mode = OverwriteMode.RenameExtracted;
        else if (_rbRenameOld.Checked) mode = OverwriteMode.RenameExisting;

        Options = new ExtractOptions
        {
            ArchivePath = _archivePath,
            OutputDirectory = dest,
            SpecificEntries = _specificEntries,
            KeepFullPaths = _chkFullPaths.Checked,
            Overwrite = mode,
            Password = string.IsNullOrEmpty(_txtPassword.Text) ? null : _txtPassword.Text
        };
    }
}
