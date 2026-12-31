using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WinZ.App.Themes;
using WinZ.Core.Localization;
using WinZ.Core.Settings;
using WinZ.Core.Shell;

namespace WinZ.App.Views;

public sealed class FormatCheckItem : INotifyPropertyChanged
{
    private bool _isSelected;
    public required string Extension { get; init; }
    public required string Description { get; init; }
    public required string IconFileName { get; init; }
    public ImageSource? IconImage { get; init; }
    public bool DefaultAssociate { get; init; }

    public bool IsSelected
    {
        get => _isSelected;
        set { if (_isSelected != value) { _isSelected = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected))); } }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

public partial class SettingsDialog : Window
{
    private readonly ObservableCollection<FormatCheckItem> _formats = [];

    public SettingsDialog(int initialTab = 0)
    {
        InitializeComponent();
        MicaHelper.TryEnableMica(this);

        bool anyAssoc = FormatCatalog.All.Any(f => ShellIntegrationManager.IsExtensionAssociated(f.Extension));
        foreach (var fmt in FormatCatalog.All)
        {
            string icoPath = FormatCatalog.GetIconPathForExtension(fmt.Extension);
            ImageSource? iconImg = null;
            if (File.Exists(icoPath))
            {
                try
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.DecodePixelWidth = 32;
                    bmp.UriSource = new Uri(icoPath, UriKind.Absolute);
                    bmp.EndInit();
                    bmp.Freeze();
                    iconImg = bmp;
                }
                catch { }
            }

            _formats.Add(new FormatCheckItem
            {
                Extension = fmt.Extension.ToUpperInvariant(),
                Description = fmt.Description,
                IconFileName = fmt.IconFileName,
                IconImage = iconImg,
                DefaultAssociate = fmt.DefaultAssociate,
                IsSelected = anyAssoc ? ShellIntegrationManager.IsExtensionAssociated(fmt.Extension) : fmt.DefaultAssociate
            });
        }
        LstFormats.ItemsSource = _formats;

        ChkEnableClassic.IsChecked = AppSettings.Current.EnableWin10ClassicMenu;
        RbCascade.IsChecked = AppSettings.Current.ClassicMenuStyle == ContextMenuStyle.Cascading;
        RbFlat.IsChecked = AppSettings.Current.ClassicMenuStyle == ContextMenuStyle.Flat;

        bool win11Classic = ShellIntegrationManager.IsWin11ClassicMenuActive();
        RbWin11Classic.IsChecked = win11Classic;
        RbWin11Default.IsChecked = !win11Classic;

        RbThemeSystem.IsChecked = AppSettings.Current.Theme == AppThemePreference.System;
        RbThemeLight.IsChecked = AppSettings.Current.Theme == AppThemePreference.Light;
        RbThemeDark.IsChecked = AppSettings.Current.Theme == AppThemePreference.Dark;

        foreach (var lang in LocalizationService.SupportedLanguages)
        {
            int idx = LstLanguages.Items.Add($"{lang.NativeName}  —  {lang.EnglishName}");
            if (lang.Code.Equals(LocalizationService.CurrentLanguage, StringComparison.OrdinalIgnoreCase))
                LstLanguages.SelectedIndex = idx;
        }

        if (initialTab >= 0 && initialTab < Tabs.Items.Count)
            Tabs.SelectedIndex = initialTab;
    }

    private void OnSelectAllClick(object sender, RoutedEventArgs e) { foreach (var f in _formats) f.IsSelected = true; }
    private void OnSelectPopularClick(object sender, RoutedEventArgs e) { foreach (var f in _formats) f.IsSelected = f.DefaultAssociate; }
    private void OnClearAllClick(object sender, RoutedEventArgs e) { foreach (var f in _formats) f.IsSelected = false; }

    private void OnRestartExplorerClick(object sender, RoutedEventArgs e)
    {
        ShellIntegrationManager.SetWin11ClassicMenu(RbWin11Classic.IsChecked == true);
        ShellIntegrationManager.RestartExplorer();
        MessageBox.Show(this, "Đã khởi động lại trình quản lý tệp Windows để áp dụng kiểu trình đơn chuột phải mới.", "WinZ", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void OnApplyClick(object sender, RoutedEventArgs e)
    {
        if (LstLanguages.SelectedIndex >= 0 && LstLanguages.SelectedIndex < LocalizationService.SupportedLanguages.Count)
            LocalizationService.SetLanguage(LocalizationService.SupportedLanguages[LstLanguages.SelectedIndex].Code);

        var theme = RbThemeLight.IsChecked == true ? AppThemePreference.Light
                  : RbThemeDark.IsChecked == true ? AppThemePreference.Dark
                  : AppThemePreference.System;
        AppSettings.Current.Theme = theme;
        App.ApplyThemePreference(theme);

        var style = RbCascade.IsChecked == true ? ContextMenuStyle.Cascading : ContextMenuStyle.Flat;
        AppSettings.Current.EnableWin10ClassicMenu = ChkEnableClassic.IsChecked == true;
        AppSettings.Current.ClassicMenuStyle = style;
        AppSettings.Current.EnableWin11DirectMenu = RbWin11Classic.IsChecked == true;
        AppSettings.Current.Save();

        var selectedExts = _formats.Where(f => f.IsSelected).Select(f => f.Extension.ToLowerInvariant()).ToList();
        int count = ShellIntegrationManager.RegisterAssociations(
            selectedExts,
            registerContextMenu: ChkEnableClassic.IsChecked == true,
            menuStyle: style,
            enableWin11ClassicMenu: RbWin11Classic.IsChecked == true);

        MessageBox.Show(this, string.Format(LocalizationService.T("MsgApplied"), count), "WinZ", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void OnUnregisterClick(object sender, RoutedEventArgs e)
    {
        ShellIntegrationManager.UnregisterAll();
        foreach (var f in _formats) f.IsSelected = false;
        MessageBox.Show(this, LocalizationService.T("MsgUnregistered"), "WinZ", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
