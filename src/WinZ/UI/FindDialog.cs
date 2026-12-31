using WinZ.Core;

namespace WinZ.UI;

public sealed class FindDialog : Form
{
    private readonly TextBox _txtQuery;
    private readonly ListView _lvResults;
    private readonly IReadOnlyList<ArchiveEntry> _entries;

    public ArchiveEntry? SelectedEntry { get; private set; }

    public FindDialog(string archiveName, IReadOnlyList<ArchiveEntry> entries)
    {
        _entries = entries;

        Text = $"Tìm kiếm trong {archiveName}";
        Size = new Size(560, 400);
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimumSize = new Size(450, 300);
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9f);

        var lbl = new Label { Text = "Tên tệp cần tìm:", Location = new Point(14, 15), AutoSize = true };
        _txtQuery = new TextBox { Location = new Point(120, 12), Size = new Size(315, 24), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
        var btnFind = new Button { Text = "Tìm ngay", Location = new Point(445, 11), Size = new Size(88, 26), Anchor = AnchorStyles.Top | AnchorStyles.Right };
        btnFind.Click += (_, _) => RunSearch();

        _lvResults = new ListView
        {
            Location = new Point(14, 48),
            Size = new Size(518, 266),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            View = View.Details,
            FullRowSelect = true,
            GridLines = true
        };
        _lvResults.Columns.Add("Tên tệp", 210);
        _lvResults.Columns.Add("Đường dẫn", 205);
        _lvResults.Columns.Add("Kích thước", 85, HorizontalAlignment.Right);
        _lvResults.DoubleClick += (_, _) =>
        {
            if (_lvResults.SelectedItems.Count > 0)
            {
                SelectedEntry = _lvResults.SelectedItems[0].Tag as ArchiveEntry;
                DialogResult = DialogResult.OK;
                Close();
            }
        };

        var btnClose = new Button
        {
            Text = "Đóng",
            Location = new Point(444, 322),
            Size = new Size(88, 28),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
            DialogResult = DialogResult.Cancel
        };

        AcceptButton = btnFind;
        CancelButton = btnClose;
        Controls.AddRange([lbl, _txtQuery, btnFind, _lvResults, btnClose]);
    }

    private void RunSearch()
    {
        string q = _txtQuery.Text.Trim();
        _lvResults.BeginUpdate();
        _lvResults.Items.Clear();

        foreach (var e in _entries)
        {
            if (string.IsNullOrEmpty(q) ||
                e.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                e.FullPath.Contains(q, StringComparison.OrdinalIgnoreCase))
            {
                var item = new ListViewItem(e.Name) { Tag = e };
                item.SubItems.Add(string.IsNullOrEmpty(e.DirectoryPath) ? "\\" : e.DirectoryPath);
                item.SubItems.Add(e.IsDirectory ? "<DIR>" : SevenZipEngine.FormatSize(e.Size));
                _lvResults.Items.Add(item);
            }
        }

        _lvResults.EndUpdate();
    }
}
