namespace WinZ.UI;

public enum WizardAction
{
    None,
    ExtractArchive,
    CreateArchive
}

public sealed class WizardDialog : Form
{
    private readonly RadioButton _rbExtract;
    private readonly RadioButton _rbCreate;

    public WizardAction SelectedAction { get; private set; } = WizardAction.None;

    public WizardDialog()
    {
        Text = "Trình hướng dẫn nhanh - WinZ Wizard";
        Size = new Size(440, 235);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9.5f);

        var lbl = new Label
        {
            Text = "Bạn muốn làm gì với WinZ?",
            Location = new Point(18, 16),
            AutoSize = true,
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold)
        };

        _rbExtract = new RadioButton
        {
            Text = "Giải nén một tệp nén có sẵn (.zip, .rar, .7z, .tar, .iso...)",
            Location = new Point(26, 56),
            AutoSize = true,
            Checked = true
        };

        _rbCreate = new RadioButton
        {
            Text = "Tạo tệp nén mới từ các tệp / thư mục (.7z, .zip, .tar...)",
            Location = new Point(26, 92),
            AutoSize = true
        };

        var btnNext = new Button
        {
            Text = "Tiếp tục >",
            Location = new Point(226, 148),
            Size = new Size(96, 32),
            DialogResult = DialogResult.OK
        };
        btnNext.Click += (_, _) =>
        {
            SelectedAction = _rbExtract.Checked ? WizardAction.ExtractArchive : WizardAction.CreateArchive;
        };

        var btnCancel = new Button
        {
            Text = "Hủy bỏ",
            Location = new Point(330, 148),
            Size = new Size(84, 32),
            DialogResult = DialogResult.Cancel
        };

        AcceptButton = btnNext;
        CancelButton = btnCancel;
        Controls.AddRange([lbl, _rbExtract, _rbCreate, btnNext, btnCancel]);
    }
}
