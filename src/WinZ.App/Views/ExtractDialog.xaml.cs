using System.Windows;
using Microsoft.Win32;
using WinZ.App.Themes;
using WinZ.Core.Engine;

namespace WinZ.App.Views;

public partial class ExtractDialog : Window
{
    private readonly string _archivePath;
    private readonly IReadOnlyList<string>? _specificEntries;
    private readonly long _expectedBytes;

    public ExtractOptions? ResultOptions { get; private set; }
    public bool OpenFolderAfter => ChkOpenAfter.IsChecked == true;

    public ExtractDialog(string archivePath, string defaultDestDir, IReadOnlyList<string>? specificEntries = null, string? presetPassword = null, long expectedBytes = 0)
    {
        InitializeComponent();
        MicaHelper.TryEnableMica(this);
        _archivePath = archivePath;
        _specificEntries = specificEntries;
        _expectedBytes = expectedBytes;

        TxtDest.Text = defaultDestDir;
        if (!string.IsNullOrEmpty(presetPassword)) PwdBox.Password = presetPassword;
        TxtScopeNote.Text = specificEntries is { Count: > 0 }
            ? $"Đang chọn giải nén {specificEntries.Count} mục."
            : "Giải nén toàn bộ tệp nén (đã bật kiểm tra chống Zip Slip).";
    }

    private void OnBrowseClick(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = "Chọn thư mục giải nén" };
        if (dlg.ShowDialog(this) == true) TxtDest.Text = dlg.FolderName;
    }

    private void OnOkClick(object sender, RoutedEventArgs e)
    {
        string dest = TxtDest.Text.Trim();
        if (string.IsNullOrEmpty(dest))
        {
            MessageBox.Show(this, "Vui lòng chọn thư mục giải nén.", "WinZ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        OverwriteMode mode = OverwriteMode.OverwriteAll;
        if (RbSkip.IsChecked == true) mode = OverwriteMode.SkipExisting;
        else if (RbRenameNew.IsChecked == true) mode = OverwriteMode.RenameExtracted;
        else if (RbRenameOld.IsChecked == true) mode = OverwriteMode.RenameExisting;

        ResultOptions = new ExtractOptions
        {
            ArchivePath = _archivePath,
            OutputDirectory = dest,
            SpecificEntries = _specificEntries,
            KeepFullPaths = ChkFullPaths.IsChecked == true,
            Overwrite = mode,
            Password = string.IsNullOrEmpty(PwdBox.Password) ? null : PwdBox.Password,
            ExpectedTotalBytes = _expectedBytes
        };
        DialogResult = true;
    }
}
