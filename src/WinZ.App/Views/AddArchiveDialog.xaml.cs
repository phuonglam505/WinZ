using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using WinZ.App.Themes;
using WinZ.Core.Engine;

namespace WinZ.App.Views;

public partial class AddArchiveDialog : Window
{
    private readonly IReadOnlyList<string> _sourcePaths;
    private readonly string _workingDir;

    public AddArchiveOptions? ResultOptions { get; private set; }

    public AddArchiveDialog(IReadOnlyList<string> sourcePaths, string defaultOutputDir, string suggestedBaseName)
    {
        InitializeComponent();
        MicaHelper.TryEnableMica(this);
        _sourcePaths = sourcePaths;
        _workingDir = defaultOutputDir;

        TxtArchivePath.Text = Path.Combine(defaultOutputDir, suggestedBaseName + ".7z");

        foreach (string f in new[] { "7z", "zip", "tar", "gzip", "bzip2", "xz", "wim" }) CmbFormat.Items.Add(f);
        CmbFormat.SelectedIndex = 0;

        foreach (string l in new[] { "0 - Không nén (Lưu trữ)", "1 - Rất nhanh", "3 - Nhanh", "5 - Bình thường", "7 - Tối đa", "9 - Siêu nén" })
            CmbLevel.Items.Add(l);
        CmbLevel.SelectedIndex = 3;

        foreach (string s in new[] { "", "10m", "50m", "100m", "700m", "4g" }) CmbSplit.Items.Add(s);
    }

    private void OnFormatChanged(object sender, SelectionChangedEventArgs e)
    {
        string fmt = CmbFormat.SelectedItem?.ToString() ?? "7z";
        string ext = fmt switch { "gzip" => ".gz", "bzip2" => ".bz2", _ => "." + fmt };
        if (!string.IsNullOrWhiteSpace(TxtArchivePath.Text))
            TxtArchivePath.Text = Path.ChangeExtension(TxtArchivePath.Text.Trim(), ext);

        bool is7z = fmt.Equals("7z", StringComparison.OrdinalIgnoreCase);
        ChkSolid.IsEnabled = is7z;
        ChkEncryptHeaders.IsEnabled = is7z;
    }

    private void OnTogglePwd(object sender, RoutedEventArgs e)
    {
        if (ChkShowPwd.IsChecked == true)
        {
            TxtPwdVisible.Text = PwdBox.Password;
            PwdBox.Visibility = Visibility.Collapsed;
            TxtPwdVisible.Visibility = Visibility.Visible;
        }
        else
        {
            PwdBox.Password = TxtPwdVisible.Text;
            TxtPwdVisible.Visibility = Visibility.Collapsed;
            PwdBox.Visibility = Visibility.Visible;
        }
    }

    private void OnBrowseClick(object sender, RoutedEventArgs e)
    {
        var sfd = new SaveFileDialog
        {
            Title = "Chọn nơi lưu tệp nén",
            FileName = Path.GetFileName(TxtArchivePath.Text),
            InitialDirectory = Path.GetDirectoryName(TxtArchivePath.Text) ?? _workingDir,
            Filter = "Tệp nén 7-Zip (*.7z)|*.7z|Tệp nén ZIP (*.zip)|*.zip|Tệp nén TAR (*.tar)|*.tar|GZIP (*.gz)|*.gz|BZIP2 (*.bz2)|*.bz2|XZ (*.xz)|*.xz|WIM (*.wim)|*.wim"
        };
        if (sfd.ShowDialog(this) == true) TxtArchivePath.Text = sfd.FileName;
    }

    private void OnOkClick(object sender, RoutedEventArgs e)
    {
        string path = TxtArchivePath.Text.Trim();
        if (string.IsNullOrEmpty(path))
        {
            MessageBox.Show(this, "Vui lòng nhập tên tệp nén.", "WinZ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        int[] levels = [0, 1, 3, 5, 7, 9];
        string fmt = CmbFormat.SelectedItem?.ToString() ?? "7z";
        string pwd = ChkShowPwd.IsChecked == true ? TxtPwdVisible.Text : PwdBox.Password;

        ResultOptions = new AddArchiveOptions
        {
            ArchivePath = path,
            SourcePaths = _sourcePaths,
            Format = fmt,
            CompressionLevel = levels[Math.Clamp(CmbLevel.SelectedIndex, 0, levels.Length - 1)],
            SplitVolume = string.IsNullOrWhiteSpace(CmbSplit.Text) ? null : CmbSplit.Text.Trim(),
            Password = string.IsNullOrEmpty(pwd) ? null : pwd,
            EncryptHeaders = ChkEncryptHeaders.IsEnabled && ChkEncryptHeaders.IsChecked == true,
            SolidArchive = ChkSolid.IsEnabled && ChkSolid.IsChecked == true,
            DeleteAfterArchiving = ChkDeleteAfter.IsChecked == true,
            WorkingDirectory = _workingDir
        };
        DialogResult = true;
    }
}
