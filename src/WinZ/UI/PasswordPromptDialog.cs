namespace WinZ.UI;

public sealed class PasswordPromptDialog : Form
{
    private readonly TextBox _txtPassword;

    public string Password => _txtPassword.Text;

    public PasswordPromptDialog(string archiveName)
    {
        Text = "Nhập mật khẩu (WinZ)";
        Size = new Size(390, 175);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9f);

        var lbl = new Label
        {
            Text = $"Tệp nén '{archiveName}' được bảo vệ bằng mật khẩu:",
            Location = new Point(16, 14),
            Size = new Size(344, 34)
        };

        _txtPassword = new TextBox
        {
            Location = new Point(16, 52),
            Size = new Size(344, 24),
            UseSystemPasswordChar = true
        };

        var chkShow = new CheckBox
        {
            Text = "Hiện mật khẩu",
            Location = new Point(16, 82),
            AutoSize = true
        };
        chkShow.CheckedChanged += (_, _) => _txtPassword.UseSystemPasswordChar = !chkShow.Checked;

        var btnOk = new Button { Text = "OK", Location = new Point(196, 98), Size = new Size(78, 28), DialogResult = DialogResult.OK };
        var btnCancel = new Button { Text = "Hủy", Location = new Point(282, 98), Size = new Size(78, 28), DialogResult = DialogResult.Cancel };

        AcceptButton = btnOk;
        CancelButton = btnCancel;
        Controls.AddRange([lbl, _txtPassword, chkShow, btnOk, btnCancel]);
    }
}
