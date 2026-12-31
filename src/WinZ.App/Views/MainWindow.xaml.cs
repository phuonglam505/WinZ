using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using WinZ.App.Themes;
using WinZ.Core.Cli;
using WinZ.Core.Engine;
using WinZ.Core.Localization;
using WinZ.Core.Settings;
using WinZ.Core.Shell;
using WinZ.Core.Update;

namespace WinZ.App.Views;

public sealed class FileRowItem
{
    public string DisplayName { get; init; } = "";
    public string SizeDisplay { get; init; } = "";
    public string PackedSizeDisplay { get; init; } = "";
    public string RatioDisplay { get; init; } = "";
    public string TypeDisplay { get; init; } = "";
    public string ModifiedDisplay { get; init; } = "";
    public string Crc32 { get; init; } = "";
    public bool IsUpRow { get; init; }
    public ArchiveEntry? ArchiveEntry { get; init; }
    public FileSystemInfo? FileSystemItem { get; init; }
}

public partial class MainWindow : Window
{
    private readonly SevenZipService _engine = new();
    private readonly ObservableCollection<FileRowItem> _rows = [];
    private CancellationTokenSource? _previewCts;

    private string _currentFolder = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
    private string? _openArchivePath;
    private string _archiveSubPath = "";
    private string? _archivePassword;
    private List<ArchiveEntry> _archiveEntries = [];
    private ArchiveSummary? _archiveSummary;

    private static readonly HashSet<string> ImageExts = new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp", ".ico" };
    private static readonly HashSet<string> TextExts = new(StringComparer.OrdinalIgnoreCase) { ".txt", ".md", ".json", ".xml", ".csv", ".log", ".ini", ".cfg", ".cs", ".cpp", ".h", ".py", ".js", ".ts", ".html", ".css", ".ps1", ".bat", ".yaml", ".yml" };

    public MainWindow(string? initialPath = null)
    {
        InitializeComponent();
        MicaHelper.TryEnableMica(this);

        GridEntries.ItemsSource = _rows;
        BtnTogglePreview.IsChecked = AppSettings.Current.ShowPreviewPane;
        ApplyPreviewVisibility();

        LocalizationService.LanguageChanged += ApplyLocalization;
        ApplyLocalization();

        Loaded += async (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(initialPath))
                await NavigateToPathAsync(initialPath);
            else
                RenderCurrentList();

            // Silent background update check on GitHub
            _ = CheckForUpdatesAsync(silentIfUpToDate: true);
        };

        Closed += (_, _) => LocalizationService.LanguageChanged -= ApplyLocalization;
    }

    private void ApplyLocalization()
    {
        LblTbAdd.Text = LocalizationService.T("TbAdd");
        LblTbExtract.Text = LocalizationService.T("TbExtract");
        LblTbTest.Text = LocalizationService.T("TbTest");
        LblTbDelete.Text = LocalizationService.T("TbDelete");
        LblTbInfo.Text = LocalizationService.T("TbInfo");
        LblTbPassword.Text = LocalizationService.T("TbPassword");
        LblTbSettings.Text = LocalizationService.T("TbSettings");
        BtnUp.Content = LocalizationService.T("BtnUp");
        BtnTogglePreview.Content = LocalizationService.T("BtnPreview");

        ColName.Header = LocalizationService.T("ColName");
        ColSize.Header = LocalizationService.T("ColSize");
        ColPacked.Header = LocalizationService.T("ColPacked");
        ColRatio.Header = LocalizationService.T("ColRatio");
        ColType.Header = LocalizationService.T("ColType");
        ColModified.Header = LocalizationService.T("ColModified");
        ColCrc.Header = LocalizationService.T("ColCrc");

        TxtEngineStatus.Text = SevenZipService.FindExecutable() != null
            ? LocalizationService.T("EngineReady")
            : LocalizationService.T("EngineMissing");
    }

    public async Task NavigateToPathAsync(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;
        if (File.Exists(path) && FormatCatalog.IsArchiveExtension(Path.GetExtension(path)))
        {
            await OpenArchiveAsync(path);
        }
        else if (Directory.Exists(path))
        {
            CloseArchiveState();
            _currentFolder = Path.GetFullPath(path);
            RenderCurrentList();
        }
        else
        {
            MessageBox.Show(this, $"Đường dẫn không tồn tại:\n{path}", "WinZ", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    public async Task OpenArchiveAsync(string archivePath, string? password = null)
    {
        try
        {
            Cursor = Cursors.Wait;
            var (entries, summary) = await _engine.ListArchiveAsync(archivePath, password);
            _openArchivePath = Path.GetFullPath(archivePath);
            _currentFolder = Path.GetDirectoryName(_openArchivePath) ?? _currentFolder;
            _archiveSubPath = "";
            _archivePassword = password;
            _archiveEntries = entries;
            _archiveSummary = summary;
            TxtFilter.Text = "";

            AppSettings.Current.AddRecentArchive(_openArchivePath);
            RenderCurrentList();
        }
        catch (UnauthorizedAccessException)
        {
            Cursor = Cursors.Arrow;
            var pwdDlg = new PasswordDialog($"Tệp nén '{Path.GetFileName(archivePath)}' được bảo vệ bằng mật khẩu:") { Owner = this };
            if (pwdDlg.ShowDialog() == true)
                await OpenArchiveAsync(archivePath, pwdDlg.Password);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Không thể mở tệp nén:\n{ex.Message}", "WinZ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            Cursor = Cursors.Arrow;
        }
    }

    private void CloseArchiveState()
    {
        _openArchivePath = null;
        _archiveSubPath = "";
        _archivePassword = null;
        _archiveEntries.Clear();
        _archiveSummary = null;
        ClearPreview();
    }

    private void RenderCurrentList()
    {
        string filter = TxtFilter.Text.Trim();
        _rows.Clear();
        ClearPreview();

        if (_openArchivePath != null)
        {
            TxtAddress.Text = string.IsNullOrEmpty(_archiveSubPath)
                ? _openArchivePath
                : $"{_openArchivePath}\\{_archiveSubPath}";
            Title = $"{Path.GetFileName(_openArchivePath)} — WinZ";
            BadgeEncrypted.Visibility = _archiveSummary?.HasEncryptedEntries == true ? Visibility.Visible : Visibility.Collapsed;

            _rows.Add(new FileRowItem { DisplayName = "⬆ ..", TypeDisplay = "Thư mục cha", IsUpRow = true });

            var virtualDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var directFiles = new List<ArchiveEntry>();

            foreach (var entry in _archiveEntries)
            {
                string rel;
                if (string.IsNullOrEmpty(_archiveSubPath))
                {
                    rel = entry.FullPath;
                }
                else
                {
                    string prefix = _archiveSubPath + "\\";
                    if (!entry.FullPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                    rel = entry.FullPath[prefix.Length..];
                }

                if (string.IsNullOrEmpty(rel)) continue;
                int slash = rel.IndexOf('\\');
                if (slash >= 0) virtualDirs.Add(rel[..slash]);
                else if (entry.IsDirectory) virtualDirs.Add(rel);
                else directFiles.Add(entry);
            }

            foreach (string dir in virtualDirs.OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrEmpty(filter) && !dir.Contains(filter, StringComparison.OrdinalIgnoreCase)) continue;
                string fullDir = string.IsNullOrEmpty(_archiveSubPath) ? dir : $"{_archiveSubPath}\\{dir}";
                _rows.Add(new FileRowItem
                {
                    DisplayName = "📁 " + dir,
                    TypeDisplay = "Thư mục",
                    ArchiveEntry = new ArchiveEntry { FullPath = fullDir, Name = dir, IsDirectory = true }
                });
            }

            foreach (var e in directFiles.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrEmpty(filter) && !e.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)) continue;
                string icon = e.Encrypted ? "🔒 " : (FormatCatalog.IsArchiveExtension(Path.GetExtension(e.Name)) ? "📦 " : "📄 ");
                _rows.Add(new FileRowItem
                {
                    DisplayName = icon + e.Name,
                    SizeDisplay = e.SizeDisplay,
                    PackedSizeDisplay = e.PackedSizeDisplay,
                    RatioDisplay = e.RatioDisplay,
                    TypeDisplay = e.TypeDisplay,
                    ModifiedDisplay = e.ModifiedDisplay,
                    Crc32 = !string.IsNullOrEmpty(e.Crc32) ? e.Crc32 : e.Method,
                    ArchiveEntry = e
                });
            }
        }
        else
        {
            TxtAddress.Text = _currentFolder;
            Title = $"{_currentFolder} — WinZ";
            BadgeEncrypted.Visibility = Visibility.Collapsed;

            if (Directory.GetParent(_currentFolder) != null)
                _rows.Add(new FileRowItem { DisplayName = "⬆ ..", TypeDisplay = "Thư mục cha", IsUpRow = true });

            try
            {
                var di = new DirectoryInfo(_currentFolder);
                foreach (var sub in di.GetDirectories().OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase))
                {
                    if ((sub.Attributes & FileAttributes.System) != 0) continue;
                    if (!string.IsNullOrEmpty(filter) && !sub.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)) continue;
                    _rows.Add(new FileRowItem
                    {
                        DisplayName = "📁 " + sub.Name,
                        TypeDisplay = "Thư mục",
                        ModifiedDisplay = sub.LastWriteTime.ToString("dd/MM/yyyy HH:mm"),
                        FileSystemItem = sub
                    });
                }

                foreach (var fi in di.GetFiles().OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase))
                {
                    if ((fi.Attributes & FileAttributes.System) != 0) continue;
                    if (!string.IsNullOrEmpty(filter) && !fi.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)) continue;
                    var fmt = FormatCatalog.FindByExtension(fi.Extension);
                    _rows.Add(new FileRowItem
                    {
                        DisplayName = (fmt != null ? "📦 " : "📄 ") + fi.Name,
                        SizeDisplay = SevenZipService.FormatSize(fi.Length),
                        TypeDisplay = fmt?.Description ?? $"Tệp {fi.Extension.TrimStart('.').ToUpperInvariant()}",
                        ModifiedDisplay = fi.LastWriteTime.ToString("dd/MM/yyyy HH:mm"),
                        FileSystemItem = fi
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Không thể đọc thư mục:\n{ex.Message}", "WinZ", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        UpdateStatusBar();
    }

    private void UpdateStatusBar()
    {
        int total = _rows.Count(r => !r.IsUpRow);
        var selected = GridEntries.SelectedItems.Cast<FileRowItem>().Where(r => !r.IsUpRow).ToList();
        long selBytes = selected.Sum(r => r.ArchiveEntry?.Size ?? (r.FileSystemItem as FileInfo)?.Length ?? 0);

        TxtStatusSelection.Text = selected.Count > 0
            ? $"Đã chọn: {selected.Count} mục ({SevenZipService.FormatSize(selBytes)})"
            : "Đã chọn: 0 mục";

        if (_openArchivePath != null && _archiveSummary != null)
        {
            TxtStatusTotal.Text = $"Trong thư mục này: {total} mục | Tổng tệp nén: {_archiveSummary.FileCount:N0} tệp, {_archiveSummary.FolderCount:N0} thư mục ({SevenZipService.FormatSize(_archiveSummary.TotalUncompressedSize)} → {SevenZipService.FormatSize(_archiveSummary.PhysicalSize)})";
        }
        else
        {
            TxtStatusTotal.Text = $"Thư mục hiện tại: {total} mục";
        }
    }

    private void NavigateUp()
    {
        if (_openArchivePath != null)
        {
            if (string.IsNullOrEmpty(_archiveSubPath))
            {
                CloseArchiveState();
                RenderCurrentList();
            }
            else
            {
                int idx = _archiveSubPath.LastIndexOf('\\');
                _archiveSubPath = idx >= 0 ? _archiveSubPath[..idx] : "";
                RenderCurrentList();
            }
        }
        else
        {
            var parent = Directory.GetParent(_currentFolder);
            if (parent != null)
            {
                _currentFolder = parent.FullName;
                RenderCurrentList();
            }
        }
    }

    private async Task ActivateSelectedRowAsync()
    {
        if (GridEntries.SelectedItem is not FileRowItem row) return;
        if (row.IsUpRow) { NavigateUp(); return; }

        if (_openArchivePath != null && row.ArchiveEntry is { } entry)
        {
            if (entry.IsDirectory)
            {
                _archiveSubPath = entry.FullPath;
                RenderCurrentList();
            }
            else
            {
                await ExtractAndOpenTempEntryAsync(entry);
            }
        }
        else if (row.FileSystemItem is DirectoryInfo di)
        {
            _currentFolder = di.FullName;
            TxtFilter.Text = "";
            RenderCurrentList();
        }
        else if (row.FileSystemItem is FileInfo fi)
        {
            if (FormatCatalog.IsArchiveExtension(fi.Extension))
                await OpenArchiveAsync(fi.FullName);
            else
                OpenWithDefaultApp(fi.FullName);
        }
    }

    private async Task ExtractAndOpenTempEntryAsync(ArchiveEntry entry)
    {
        if (_openArchivePath == null) return;
        string tempDir = Path.Combine(Path.GetTempPath(), "WinZ_View", Guid.NewGuid().ToString("N")[..8]);
        var res = ProgressDialog.Run(this, "Đang mở tệp...", $"Trích xuất tạm {entry.Name}", _engine,
            (p, ct) => _engine.ExtractArchiveAsync(new ExtractOptions
            {
                ArchivePath = _openArchivePath,
                OutputDirectory = tempDir,
                SpecificEntries = [entry.FullPath],
                KeepFullPaths = false,
                Password = _archivePassword,
                ExpectedTotalBytes = entry.Size
            }, p, ct));

        if (!res.Success)
        {
            MessageBox.Show(this, $"Không thể mở tệp:\n{res.ErrorMessage}", "WinZ", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        string file = Path.Combine(tempDir, entry.Name);
        if (File.Exists(file)) OpenWithDefaultApp(file);
        await Task.CompletedTask;
    }

    // ================= QUICK PREVIEW PANE =================
    private void ApplyPreviewVisibility()
    {
        if (PreviewPanel == null || PreviewSplitter == null || ColPreview == null) return;
        bool show = BtnTogglePreview.IsChecked == true;
        PreviewPanel.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        PreviewSplitter.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        ColPreview.Width = show ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
    }

    private void ClearPreview()
    {
        _previewCts?.Cancel();
        TxtPreviewHeader.Text = "Xem nhanh";
        ImgPreview.Source = null;
        ImgPreview.Visibility = Visibility.Collapsed;
        TxtPreviewContent.Text = "";
        TxtPreviewContent.Visibility = Visibility.Collapsed;
        TxtPreviewEmpty.Text = "Chọn tệp ảnh hoặc văn bản để xem nhanh không cần giải nén toàn bộ.";
        TxtPreviewEmpty.Visibility = Visibility.Visible;
    }

    private async void OnGridSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateStatusBar();
        if (BtnTogglePreview.IsChecked != true) return;
        if (GridEntries.SelectedItem is not FileRowItem row || row.IsUpRow) { ClearPreview(); return; }

        _previewCts?.Cancel();
        _previewCts = new CancellationTokenSource();
        var ct = _previewCts.Token;

        string? ext = null;
        string? name = null;
        byte[]? data = null;

        try
        {
            if (_openArchivePath != null && row.ArchiveEntry is { IsDirectory: false } ae)
            {
                name = ae.Name;
                ext = Path.GetExtension(ae.Name);
                if (!ImageExts.Contains(ext) && !TextExts.Contains(ext)) { ClearPreview(); return; }
                TxtPreviewHeader.Text = $"Đang tải xem nhanh: {name}...";
                data = await _engine.ReadEntryBytesForPreviewAsync(_openArchivePath, ae.FullPath, _archivePassword, 6 * 1024 * 1024, ct);
            }
            else if (row.FileSystemItem is FileInfo fi)
            {
                name = fi.Name;
                ext = fi.Extension;
                if (!ImageExts.Contains(ext) && !TextExts.Contains(ext)) { ClearPreview(); return; }
                if (fi.Length > 6 * 1024 * 1024) { ClearPreview(); return; }
                data = await File.ReadAllBytesAsync(fi.FullName, ct);
            }

            if (ct.IsCancellationRequested || data == null || ext == null) return;

            TxtPreviewHeader.Text = $"Xem nhanh: {name}";
            TxtPreviewEmpty.Visibility = Visibility.Collapsed;

            if (ImageExts.Contains(ext))
            {
                using var ms = new MemoryStream(data);
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.StreamSource = ms;
                bmp.EndInit();
                bmp.Freeze();
                ImgPreview.Source = bmp;
                ImgPreview.Visibility = Visibility.Visible;
                TxtPreviewContent.Visibility = Visibility.Collapsed;
            }
            else
            {
                string text = Encoding.UTF8.GetString(data, 0, Math.Min(data.Length, 128 * 1024)).TrimStart('\uFEFF');
                TxtPreviewContent.Text = text;
                TxtPreviewContent.Visibility = Visibility.Visible;
                ImgPreview.Visibility = Visibility.Collapsed;
            }
        }
        catch (OperationCanceledException) { }
        catch
        {
            ClearPreview();
        }
    }

    // ================= COMMAND HANDLERS =================
    private async void OnOpenArchiveClick(object sender, RoutedEventArgs e)
    {
        var ofd = new OpenFileDialog { Title = "Mở tệp nén", Filter = FormatCatalog.BuildOpenFileFilter(), InitialDirectory = _currentFolder };
        if (ofd.ShowDialog(this) == true) await OpenArchiveAsync(ofd.FileName);
    }

    private void OnCloseArchiveClick(object sender, RoutedEventArgs e) { CloseArchiveState(); RenderCurrentList(); }
    private void OnOpenExplorerClick(object sender, RoutedEventArgs e) => OpenInExplorer(_currentFolder);
    private void OnExitClick(object sender, RoutedEventArgs e) => Close();
    private void OnUpClick(object sender, RoutedEventArgs e) => NavigateUp();
    private async void OnRefreshClick(object sender, RoutedEventArgs e)
    {
        if (_openArchivePath != null && File.Exists(_openArchivePath))
        {
            string sub = _archiveSubPath;
            await OpenArchiveAsync(_openArchivePath, _archivePassword);
            _archiveSubPath = sub;
            RenderCurrentList();
        }
        else RenderCurrentList();
    }

    private async void OnAddressKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) await NavigateToPathAsync(TxtAddress.Text.Trim());
    }

    private void OnFilterChanged(object sender, TextChangedEventArgs e)
    {
        if (!IsLoaded) return;
        RenderCurrentList();
    }

    private void OnPreviewToggled(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        AppSettings.Current.ShowPreviewPane = BtnTogglePreview.IsChecked == true;
        AppSettings.Current.Save();
        ApplyPreviewVisibility();
    }

    private async void OnEntryDoubleClick(object sender, MouseButtonEventArgs e) => await ActivateSelectedRowAsync();
    private async void OnOpenSelectedClick(object sender, RoutedEventArgs e) => await ActivateSelectedRowAsync();

    private async void OnAddClick(object sender, RoutedEventArgs e)
    {
        var sources = new List<string>();
        string outputDir = _currentFolder;

        if (_openArchivePath != null)
        {
            var ofd = new OpenFileDialog { Title = "Chọn tệp để thêm vào tệp nén", Multiselect = true };
            if (ofd.ShowDialog(this) != true) return;
            sources.AddRange(ofd.FileNames);

            var res = ProgressDialog.Run(this, "Đang thêm vào tệp nén...", $"Cập nhật {Path.GetFileName(_openArchivePath)}", _engine,
                (p, ct) => _engine.AddToArchiveAsync(new AddArchiveOptions
                {
                    ArchivePath = _openArchivePath,
                    SourcePaths = sources,
                    Format = Path.GetExtension(_openArchivePath).TrimStart('.').ToLowerInvariant() switch
                    {
                        "gz" => "gzip", "bz2" => "bzip2",
                        var x when x is "7z" or "zip" or "tar" or "xz" or "wim" => x,
                        _ => "7z"
                    },
                    Password = _archivePassword
                }, p, ct));
            if (!res.Success) MessageBox.Show(this, $"Lỗi:\n{res.ErrorMessage}", "WinZ", MessageBoxButton.OK, MessageBoxImage.Error);
            else await OpenArchiveAsync(_openArchivePath, _archivePassword);
            return;
        }

        foreach (FileRowItem row in GridEntries.SelectedItems)
            if (row.FileSystemItem != null) sources.Add(row.FileSystemItem.FullName);

        if (sources.Count == 0)
        {
            var ofd = new OpenFileDialog { Title = "Chọn các tệp cần nén", Multiselect = true, InitialDirectory = _currentFolder };
            if (ofd.ShowDialog(this) != true) return;
            sources.AddRange(ofd.FileNames);
            outputDir = Path.GetDirectoryName(sources[0]) ?? _currentFolder;
        }

        string baseName = CliArgumentHandler.SuggestArchiveBaseName(sources);
        var dlg = new AddArchiveDialog(sources, outputDir, baseName) { Owner = this };
        if (dlg.ShowDialog() != true || dlg.ResultOptions == null) return;

        var result = ProgressDialog.Run(this, "Đang nén tệp...", $"Đang tạo {Path.GetFileName(dlg.ResultOptions.ArchivePath)}", _engine,
            (p, ct) => _engine.AddToArchiveAsync(dlg.ResultOptions, p, ct));

        if (!result.Success) MessageBox.Show(this, $"Nén không thành công:\n{result.ErrorMessage}", "WinZ", MessageBoxButton.OK, MessageBoxImage.Error);
        else RenderCurrentList();
    }

    private void OnExtractClick(object sender, RoutedEventArgs e)
    {
        string? archive = _openArchivePath;
        List<string>? specific = null;

        if (archive != null)
        {
            var sel = GridEntries.SelectedItems.Cast<FileRowItem>()
                .Select(r => r.ArchiveEntry).Where(x => x != null).Select(x => x!.FullPath).ToList();
            if (sel.Count > 0) specific = sel;
        }
        else
        {
            archive = GridEntries.SelectedItems.Cast<FileRowItem>()
                .Select(r => r.FileSystemItem as FileInfo)
                .FirstOrDefault(f => f != null && FormatCatalog.IsArchiveExtension(f.Extension))?.FullName;

            if (archive == null)
            {
                var ofd = new OpenFileDialog { Title = "Chọn tệp nén cần giải nén", Filter = FormatCatalog.BuildOpenFileFilter(), InitialDirectory = _currentFolder };
                if (ofd.ShowDialog(this) != true) return;
                archive = ofd.FileName;
            }
        }

        string defaultDest = Path.Combine(Path.GetDirectoryName(archive) ?? _currentFolder, Path.GetFileNameWithoutExtension(archive));
        var dlg = new ExtractDialog(archive, defaultDest, specific, _archivePassword, _archiveSummary?.TotalUncompressedSize ?? 0) { Owner = this };
        if (dlg.ShowDialog() != true || dlg.ResultOptions == null) return;

        var res = ProgressDialog.Run(this, "Đang giải nén...", $"Giải nén {Path.GetFileName(archive)}", _engine,
            (p, ct) => _engine.ExtractArchiveAsync(dlg.ResultOptions, p, ct));

        if (!res.Success) MessageBox.Show(this, $"Giải nén thất bại:\n{res.ErrorMessage}", "WinZ", MessageBoxButton.OK, MessageBoxImage.Error);
        else if (dlg.OpenFolderAfter) OpenInExplorer(dlg.ResultOptions.OutputDirectory);
    }

    private void OnExtractHereClick(object sender, RoutedEventArgs e)
    {
        string? archive = _openArchivePath ?? GridEntries.SelectedItems.Cast<FileRowItem>()
            .Select(r => r.FileSystemItem as FileInfo)
            .FirstOrDefault(f => f != null && FormatCatalog.IsArchiveExtension(f.Extension))?.FullName;
        if (archive == null) return;

        string dest = Path.GetDirectoryName(archive) ?? _currentFolder;
        var res = ProgressDialog.Run(this, "Giải nén tại đây...", $"Giải nén {Path.GetFileName(archive)}", _engine,
            (p, ct) => _engine.ExtractArchiveAsync(new ExtractOptions
            {
                ArchivePath = archive, OutputDirectory = dest, Password = _archivePassword,
                ExpectedTotalBytes = _archiveSummary?.TotalUncompressedSize ?? 0
            }, p, ct));

        if (!res.Success) MessageBox.Show(this, $"Giải nén thất bại:\n{res.ErrorMessage}", "WinZ", MessageBoxButton.OK, MessageBoxImage.Error);
        else if (_openArchivePath == null) RenderCurrentList();
    }

    private void OnTestClick(object sender, RoutedEventArgs e)
    {
        string? archive = _openArchivePath ?? GridEntries.SelectedItems.Cast<FileRowItem>()
            .Select(r => r.FileSystemItem as FileInfo)
            .FirstOrDefault(f => f != null && FormatCatalog.IsArchiveExtension(f.Extension))?.FullName;
        if (archive == null)
        {
            MessageBox.Show(this, "Vui lòng chọn hoặc mở một tệp nén để kiểm tra.", "WinZ", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var res = ProgressDialog.Run(this, "Đang kiểm tra tệp nén...", $"Kiểm tra {Path.GetFileName(archive)}", _engine,
            (p, ct) => _engine.TestArchiveAsync(archive, _archivePassword, p, ct));

        if (res.Success)
            MessageBox.Show(this, "Không tìm thấy lỗi nào trong tệp nén! Tệp hoàn toàn nguyên vẹn.", "WinZ", MessageBoxButton.OK, MessageBoxImage.Information);
        else
            MessageBox.Show(this, $"Phát hiện lỗi trong tệp nén:\n{res.ErrorMessage}", "WinZ", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private async void OnDeleteClick(object sender, RoutedEventArgs e)
    {
        var selected = GridEntries.SelectedItems.Cast<FileRowItem>().Where(r => !r.IsUpRow).ToList();
        if (selected.Count == 0) return;

        if (_openArchivePath != null)
        {
            var targets = selected.Select(r => r.ArchiveEntry?.FullPath).Where(p => p != null).Cast<string>().ToList();
            if (targets.Count == 0) return;
            if (MessageBox.Show(this, $"Xóa {targets.Count} mục khỏi tệp nén?", "WinZ", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

            var res = ProgressDialog.Run(this, "Đang xóa khỏi tệp nén...", $"Cập nhật {Path.GetFileName(_openArchivePath)}", _engine,
                (p, ct) => _engine.DeleteFromArchiveAsync(_openArchivePath, targets, _archivePassword, p, ct));
            if (!res.Success) MessageBox.Show(this, $"Không thể xóa:\n{res.ErrorMessage}", "WinZ", MessageBoxButton.OK, MessageBoxImage.Error);
            else await OpenArchiveAsync(_openArchivePath, _archivePassword);
        }
        else
        {
            var targets = selected.Select(r => r.FileSystemItem).Where(x => x != null).ToList();
            if (MessageBox.Show(this, $"Xóa vĩnh viễn {targets.Count} mục đã chọn?", "WinZ", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            foreach (var fsi in targets)
            {
                try { if (fsi is DirectoryInfo di) di.Delete(true); else fsi!.Delete(); }
                catch (Exception ex) { MessageBox.Show(this, $"Lỗi xóa {fsi!.Name}: {ex.Message}", "WinZ", MessageBoxButton.OK, MessageBoxImage.Error); }
            }
            RenderCurrentList();
        }
    }

    private void OnInfoClick(object sender, RoutedEventArgs e)
    {
        if (_archiveSummary == null)
        {
            MessageBox.Show(this, "Vui lòng mở một tệp nén để xem thông tin chi tiết.", "WinZ", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        double saved = _archiveSummary.TotalUncompressedSize > 0
            ? (1.0 - (double)_archiveSummary.PhysicalSize / _archiveSummary.TotalUncompressedSize) * 100.0 : 0;

        MessageBox.Show(this,
            $"Tệp nén: {_archiveSummary.FilePath}\n" +
            $"Định dạng: {_archiveSummary.ArchiveType} | Thuật toán: {_archiveSummary.Method}\n" +
            $"Nén khối đặc: {(_archiveSummary.Solid ? "Có" : "Không")} | Mã hóa: {(_archiveSummary.HasEncryptedEntries ? "Có (AES-256)" : "Không")}\n\n" +
            $"Số tệp: {_archiveSummary.FileCount:N0} | Số thư mục: {_archiveSummary.FolderCount:N0}\n" +
            $"Dung lượng gốc: {SevenZipService.FormatSize(_archiveSummary.TotalUncompressedSize)}\n" +
            $"Dung lượng nén: {SevenZipService.FormatSize(_archiveSummary.PhysicalSize)} (Tiết kiệm {saved:N1}%)",
            "Thông tin tệp nén — WinZ", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void OnPasswordClick(object sender, RoutedEventArgs e)
    {
        var dlg = new PasswordDialog("Nhập mật khẩu mặc định cho phiên làm việc hiện tại:") { Owner = this };
        if (dlg.ShowDialog() == true) _archivePassword = string.IsNullOrEmpty(dlg.Password) ? null : dlg.Password;
    }

    private void OnSettingsClick(object sender, RoutedEventArgs e) => new SettingsDialog(0) { Owner = this }.ShowDialog();
    private void OnContextMenuSettingsClick(object sender, RoutedEventArgs e) => new SettingsDialog(1) { Owner = this }.ShowDialog();
    private void OnLanguageSettingsClick(object sender, RoutedEventArgs e) => new SettingsDialog(2) { Owner = this }.ShowDialog();

    private async void OnCheckUpdateClick(object sender, RoutedEventArgs e)
    {
        await CheckForUpdatesAsync(silentIfUpToDate: false);
    }

    private async Task CheckForUpdatesAsync(bool silentIfUpToDate)
    {
        try
        {
            var info = await GitHubUpdateService.CheckForUpdateAsync();
            if (info == null)
            {
                if (!silentIfUpToDate)
                    MessageBox.Show(this, "Không thể kết nối GitHub để kiểm tra cập nhật lúc này.", "WinZ", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!info.IsUpdateAvailable)
            {
                if (!silentIfUpToDate)
                    MessageBox.Show(this, $"Bạn đang sử dụng phiên bản mới nhất (v{GitHubUpdateService.GetCurrentVersion()}).", "Cập nhật WinZ", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var choice = MessageBox.Show(
                this,
                $"Đã có phiên bản mới: WinZ {info.TagName} (bạn đang dùng v{GitHubUpdateService.GetCurrentVersion()}).\n\nBạn có muốn tải về và cập nhật tự động ngay bây giờ không?",
                "Cập nhật WinZ mới",
                MessageBoxButton.YesNo,
                MessageBoxImage.Information);

            if (choice == MessageBoxResult.Yes)
            {
                if (!string.IsNullOrEmpty(info.DownloadUrl))
                {
                    var res = ProgressDialog.Run(this, "Đang tải bản cập nhật WinZ...", $"Tải xuống WinZ {info.TagName} từ GitHub", null,
                        (p, ct) => GitHubUpdateService.DownloadAndLaunchInstallerAsync(info.DownloadUrl, p, ct));
                    if (res.Success) Close();
                    else MessageBox.Show(this, $"Tải cập nhật thất bại:\n{res.ErrorMessage}", "WinZ", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                else
                {
                    Process.Start(new ProcessStartInfo(info.ReleasePageUrl) { UseShellExecute = true });
                }
            }
        }
        catch (Exception ex)
        {
            if (!silentIfUpToDate)
                MessageBox.Show(this, $"Lỗi khi kiểm tra cập nhật:\n{ex.Message}", "WinZ", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OnAboutClick(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(this,
            $"WinZ v{GitHubUpdateService.GetCurrentVersion()} (WPF .NET 9 Fluent)\n\n" +
            "• Giao diện hiện đại theo hệ thống Windows 10/11 (Sáng/Tối + Mica).\n" +
            "• Lõi nén/giải nén mã nguồn mở 7-Zip (LGPL), chống Zip Slip & hỗ trợ đường dẫn dài >260 ký tự.\n" +
            "• Xem nhanh ảnh/văn bản trong tệp nén, hiển thị tốc độ MB/s, ETA, tạm dừng/tiếp tục.\n" +
            "• 60 biểu tượng định dạng nén/ISO/máy ảo, trình đơn chuột phải 0ms, tự động cập nhật GitHub & 16 ngôn ngữ.",
            "Giới thiệu WinZ", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void OnWindowDragOver(object sender, DragEventArgs e)
    {
        bool ok = e.Data.GetDataPresent(DataFormats.FileDrop);
        e.Effects = ok ? DragDropEffects.Copy : DragDropEffects.None;
        if (DropOverlay != null) DropOverlay.Visibility = ok ? Visibility.Visible : Visibility.Collapsed;
        e.Handled = true;
    }

    private void OnWindowDragLeave(object sender, DragEventArgs e)
    {
        if (DropOverlay != null) DropOverlay.Visibility = Visibility.Collapsed;
    }

    private async void OnWindowDrop(object sender, DragEventArgs e)
    {
        if (DropOverlay != null) DropOverlay.Visibility = Visibility.Collapsed;
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] files || files.Length == 0) return;
        if (files.Length == 1 && File.Exists(files[0]) && FormatCatalog.IsArchiveExtension(Path.GetExtension(files[0])))
        {
            await OpenArchiveAsync(files[0]);
            return;
        }

        string outDir = Path.GetDirectoryName(files[0]) ?? _currentFolder;
        string baseName = CliArgumentHandler.SuggestArchiveBaseName(files);
        var dlg = new AddArchiveDialog(files, outDir, baseName) { Owner = this };
        if (dlg.ShowDialog() == true && dlg.ResultOptions != null)
        {
            var res = ProgressDialog.Run(this, "Đang nén tệp...", $"Đang tạo {Path.GetFileName(dlg.ResultOptions.ArchivePath)}", _engine,
                (p, ct) => _engine.AddToArchiveAsync(dlg.ResultOptions, p, ct));
            if (!res.Success) MessageBox.Show(this, $"Lỗi:\n{res.ErrorMessage}", "WinZ", MessageBoxButton.OK, MessageBoxImage.Error);
            else RenderCurrentList();
        }
    }

    private async void OnWindowKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Back && !TxtAddress.IsFocused && !TxtFilter.IsFocused) { NavigateUp(); e.Handled = true; }
        else if (e.Key == Key.F5) { OnRefreshClick(sender, e); e.Handled = true; }
        else if (e.Key == Key.Delete && GridEntries.IsKeyboardFocusWithin) { OnDeleteClick(sender, e); e.Handled = true; }
        else if (Keyboard.Modifiers == ModifierKeys.Alt && e.SystemKey == Key.A) { OnAddClick(sender, e); e.Handled = true; }
        else if (Keyboard.Modifiers == ModifierKeys.Alt && e.SystemKey == Key.E) { OnExtractClick(sender, e); e.Handled = true; }
        else if (Keyboard.Modifiers == ModifierKeys.Alt && e.SystemKey == Key.T) { OnTestClick(sender, e); e.Handled = true; }
        else if (Keyboard.Modifiers == ModifierKeys.Alt && e.SystemKey == Key.I) { OnInfoClick(sender, e); e.Handled = true; }
        else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.O) { OnOpenArchiveClick(sender, e); e.Handled = true; }
        await Task.CompletedTask;
    }

    private static void OpenInExplorer(string path)
    {
        try { Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true }); } catch { }
    }

    private static void OpenWithDefaultApp(string filePath)
    {
        try { Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show($"Không thể mở tệp:\n{ex.Message}", "WinZ", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }
}
