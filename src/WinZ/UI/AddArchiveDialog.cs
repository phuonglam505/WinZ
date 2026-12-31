using WinZ.Core;

namespace WinZ.UI;

public sealed class AddArchiveDialog : Form
{
    private readonly TextBox _txtArchivePath;
    private readonly ComboBox _cmbFormat;
    private readonly ComboBox _cmbLevel;
    private readonly ComboBox _cmbSplit;
    private readonly CheckBox _chkSolid;
    private readonly CheckBox _chkDeleteAfter;
    private readonly TextBox _txtPassword;
    private readonly CheckBox _chkShowPassword;
    private readonly CheckBox _chkEncryptHeaders;

    private readonly IReadOnlyList<string> _sourcePaths;
    private readonly string _workingDir;

    public AddArchiveOptions? Options { get; private set; }

    public AddArchiveDialog(IReadOnlyList<string> sourcePaths, string defaultOutputDir, string suggestedBaseName)
    {
        _sourcePaths = sourcePaths;
        _workingDir = defaultOutputDir;

        Text = "Tên tệp nén và tham số (WinZ)";
        Size = new Size(520, 415);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9f);

        // Archive Name
        var lblName = new Label { Text = "Tên tệp nén (Archive name):", Location = new Point(16, 14), AutoSize = true };
        _txtArchivePath = new TextBox
        {
            Text = Path.Combine(defaultOutputDir, suggestedBaseName + ".7z"),
            Location = new Point(16, 36),
            Size = new Size(392, 24)
        };
        var btnBrowse = new Button { Text = "Duyệt...", Location = new Point(416, 35), Size = new Size(76, 26) };
        btnBrowse.Click += OnBrowse;

        // Format & Compression group
        var grpFormat = new GroupBox
        {
            Text = "Định dạng & Mức độ nén (7-Zip Engine)",
            Location = new Point(16, 72),
            Size = new Size(476, 125)
        };

        var lblFmt = new Label { Text = "Định dạng nén:", Location = new Point(14, 28), AutoSize = true };
        _cmbFormat = new ComboBox
        {
            Location = new Point(130, 24),
            Size = new Size(130, 24),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _cmbFormat.Items.AddRange(["7z", "zip", "tar", "gzip", "bzip2", "xz", "wim"]);
        _cmbFormat.SelectedIndex = 0;
        _cmbFormat.SelectedIndexChanged += OnFormatChanged;

        var lblLvl = new Label { Text = "Mức độ nén:", Location = new Point(14, 60), AutoSize = true };
        _cmbLevel = new ComboBox
        {
            Location = new Point(130, 56),
            Size = new Size(190, 24),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _cmbLevel.Items.AddRange([
            "0 - Store (Không nén)",
            "1 - Fastest (Rất nhanh)",
            "3 - Fast (Nhanh)",
            "5 - Normal (Bình thường)",
            "7 - Maximum (Tối đa)",
            "9 - Ultra (Siêu nén)"
        ]);
        _cmbLevel.SelectedIndex = 3;

        var lblSplit = new Label { Text = "Chia nhỏ tệp (Split):", Location = new Point(14, 92), AutoSize = true };
        _cmbSplit = new ComboBox
        {
            Location = new Point(130, 88),
            Size = new Size(130, 24),
            DropDownStyle = ComboBoxStyle.DropDown
        };
        _cmbSplit.Items.AddRange(["", "10m", "50m", "100m", "700m", "4g"]);

        _chkSolid = new CheckBox
        {
            Text = "Nén khối (Solid archive)",
            Location = new Point(280, 26),
            AutoSize = true,
            Checked = true
        };
        _chkDeleteAfter = new CheckBox
        {
            Text = "Xóa tệp gốc sau khi nén",
            Location = new Point(280, 90),
            AutoSize = true
        };

        grpFormat.Controls.AddRange([lblFmt, _cmbFormat, lblLvl, _cmbLevel, lblSplit, _cmbSplit, _chkSolid, _chkDeleteAfter]);

        // Security / Password group
        var grpSec = new GroupBox
        {
            Text = "Bảo mật & Mật khẩu (AES-256)",
            Location = new Point(16, 206),
            Size = new Size(476, 112)
        };

        var lblPwd = new Label { Text = "Nhập mật khẩu:", Location = new Point(14, 28), AutoSize = true };
        _txtPassword = new TextBox
        {
            Location = new Point(130, 24),
            Size = new Size(220, 24),
            UseSystemPasswordChar = true
        };

        _chkShowPassword = new CheckBox
        {
            Text = "Hiện mật khẩu",
            Location = new Point(360, 26),
            AutoSize = true
        };
        _chkShowPassword.CheckedChanged += (_, _) => _txtPassword.UseSystemPasswordChar = !_chkShowPassword.Checked;

        _chkEncryptHeaders = new CheckBox
        {
            Text = "Mã hóa cả tên tệp bên trong (chỉ hỗ trợ .7z)",
            Location = new Point(130, 62),
            AutoSize = true
        };

        grpSec.Controls.AddRange([lblPwd, _txtPassword, _chkShowPassword, _chkEncryptHeaders]);

        // OK / Cancel
        var btnOk = new Button
        {
            Text = "Bắt đầu nén (OK)",
            Location = new Point(276, 334),
            Size = new Size(120, 32),
            DialogResult = DialogResult.OK
        };
        btnOk.Click += OnOk;

        var btnCancel = new Button
        {
            Text = "Hủy bỏ",
            Location = new Point(404, 334),
            Size = new Size(88, 32),
            DialogResult = DialogResult.Cancel
        };

        AcceptButton = btnOk;
        CancelButton = btnCancel;
        Controls.AddRange([lblName, _txtArchivePath, btnBrowse, grpFormat, grpSec, btnOk, btnCancel]);
    }

    private void OnFormatChanged(object? sender, EventArgs e)
    {
        string fmt = _cmbFormat.SelectedItem?.ToString() ?? "7z";
        string ext = fmt switch
        {
            "gzip" => ".gz",
            "bzip2" => ".bz2",
            _ => "." + fmt
        };

        string current = _txtArchivePath.Text.Trim();
        if (!string.IsNullOrEmpty(current))
        {
            _txtArchivePath.Text = Path.ChangeExtension(current, ext);
        }

        bool is7z = fmt.Equals("7z", StringComparison.OrdinalIgnoreCase);
        _chkSolid.Enabled = is7z;
        _chkEncryptHeaders.Enabled = is7z;
    }

    private void OnBrowse(object? sender, EventArgs e)
    {
        using var sfd = new SaveFileDialog
        {
            Title = "Chọn nơi lưu tệp nén",
            FileName = Path.GetFileName(_txtArchivePath.Text),
            InitialDirectory = Path.GetDirectoryName(_txtArchivePath.Text) ?? _workingDir,
            Filter = "7-Zip Archive (*.7z)|*.7z|ZIP Archive (*.zip)|*.zip|TAR Archive (*.tar)|*.tar|GZIP (*.gz)|*.gz|BZIP2 (*.bz2)|*.bz2|XZ (*.xz)|*.xz|WIM (*.wim)|*.wim"
        };
        if (sfd.ShowDialog(this) == DialogResult.OK)
        {
            _txtArchivePath.Text = sfd.FileName;
        }
    }

    private void OnOk(object? sender, EventArgs e)
    {
        string archivePath = _txtArchivePath.Text.Trim();
        if (string.IsNullOrEmpty(archivePath))
        {
            MessageBox.Show(this, "Vui lòng nhập tên tệp nén.", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            DialogResult = DialogResult.None;
            return;
        }

        int[] levelMap = [0, 1, 3, 5, 7, 9];
        int level = levelMap[Math.Clamp(_cmbLevel.SelectedIndex, 0, levelMap.Length - 1)];
        string fmt = _cmbFormat.SelectedItem?.ToString() ?? "7z";

        Options = new AddArchiveOptions
        {
            ArchivePath = archivePath,
            SourcePaths = _sourcePaths,
            Format = fmt,
            CompressionLevel = level,
            SplitVolume = string.IsNullOrWhiteSpace(_cmbSplit.Text) ? null : _cmbSplit.Text.Trim(),
            Password = string.IsNullOrEmpty(_txtPassword.Text) ? null : _txtPassword.Text,
            EncryptHeaders = _chkEncryptHeaders.Enabled && _chkEncryptHeaders.Checked,
            SolidArchive = _chkSolid.Enabled && _chkSolid.Checked,
            DeleteAfterArchiving = _chkDeleteAfter.Checked,
            WorkingDirectory = _workingDir
        };
    }
}
