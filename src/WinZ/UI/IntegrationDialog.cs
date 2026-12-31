using WinZ.Core;

namespace WinZ.UI;

public sealed class IntegrationDialog : Form
{
    private readonly TabControl _tabs;
    private readonly ListView _lvFormats;
    private readonly ImageList _iconList;

    // Context Menu tab controls
    private readonly CheckBox _chkEnableWin10Menu;
    private readonly RadioButton _rbCascade;
    private readonly RadioButton _rbFlat;
    private readonly RadioButton _rbWin11Default;
    private readonly RadioButton _rbWin11Classic;

    // Language tab controls
    private readonly ListBox _lstLanguages;

    public IntegrationDialog(int initialTab = 0)
    {
        Text = LocalizationManager.T("IntTitle");
        Size = new Size(610, 535);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9f);

        _tabs = new TabControl
        {
            Location = new Point(14, 12),
            Size = new Size(566, 428)
        };

        // ================= TAB 1: FORMATS & ICONS =================
        var tabFormats = new TabPage(LocalizationManager.T("IntTabFormats"));
        var lblHeader = new Label
        {
            Text = LocalizationManager.T("IntFormatsDesc"),
            Location = new Point(12, 10),
            Size = new Size(534, 34)
        };

        _iconList = new ImageList { ImageSize = new Size(24, 24), ColorDepth = ColorDepth.Depth32Bit };
        _lvFormats = new ListView
        {
            Location = new Point(12, 48),
            Size = new Size(534, 300),
            View = View.Details,
            CheckBoxes = true,
            FullRowSelect = true,
            GridLines = true,
            SmallImageList = _iconList
        };
        _lvFormats.Columns.Add(LocalizationManager.T("IntColFormat"), 105);
        _lvFormats.Columns.Add(LocalizationManager.T("IntColDesc"), 270);
        _lvFormats.Columns.Add(LocalizationManager.T("IntColIcon"), 130);
        PopulateFormats();

        var btnSelectAll = new Button { Text = LocalizationManager.T("BtnSelectAll"), Location = new Point(12, 356), Size = new Size(110, 28) };
        btnSelectAll.Click += (_, _) => SetChecks(_ => true);

        var btnSelectPopular = new Button { Text = LocalizationManager.T("BtnSelectPopular"), Location = new Point(128, 356), Size = new Size(120, 28) };
        btnSelectPopular.Click += (_, _) => SetChecks(f => f.DefaultAssociate);

        var btnClearAll = new Button { Text = LocalizationManager.T("BtnClearAll"), Location = new Point(254, 356), Size = new Size(110, 28) };
        btnClearAll.Click += (_, _) => SetChecks(_ => false);

        tabFormats.Controls.AddRange([lblHeader, _lvFormats, btnSelectAll, btnSelectPopular, btnClearAll]);

        // ================= TAB 2: CONTEXT MENU (WIN 10 & WIN 11) =================
        var tabMenu = new TabPage(LocalizationManager.T("IntTabContextMenu"));

        var grpWin10 = new GroupBox
        {
            Text = LocalizationManager.T("Win10Group"),
            Location = new Point(12, 14),
            Size = new Size(534, 150)
        };

        _chkEnableWin10Menu = new CheckBox
        {
            Text = LocalizationManager.T("ChkWin10Enable"),
            Location = new Point(16, 28),
            Size = new Size(500, 24),
            Checked = AppSettings.Current.EnableWin10ClassicMenu
        };

        _rbCascade = new RadioButton
        {
            Text = LocalizationManager.T("RbCascading"),
            Location = new Point(36, 62),
            Size = new Size(480, 24),
            Checked = AppSettings.Current.ClassicMenuStyle == ContextMenuStyle.Cascading
        };

        _rbFlat = new RadioButton
        {
            Text = LocalizationManager.T("RbFlat"),
            Location = new Point(36, 94),
            Size = new Size(480, 24),
            Checked = AppSettings.Current.ClassicMenuStyle == ContextMenuStyle.Flat
        };

        _chkEnableWin10Menu.CheckedChanged += (_, _) =>
        {
            _rbCascade.Enabled = _chkEnableWin10Menu.Checked;
            _rbFlat.Enabled = _chkEnableWin10Menu.Checked;
        };

        grpWin10.Controls.AddRange([_chkEnableWin10Menu, _rbCascade, _rbFlat]);

        var grpWin11 = new GroupBox
        {
            Text = LocalizationManager.T("Win11Group"),
            Location = new Point(12, 178),
            Size = new Size(534, 185)
        };

        bool win11ClassicActive = FileAssociationManager.IsWin11ClassicMenuActive();
        _rbWin11Default = new RadioButton
        {
            Text = LocalizationManager.T("RbWin11Default"),
            Location = new Point(16, 30),
            Size = new Size(504, 38),
            Checked = !win11ClassicActive
        };

        _rbWin11Classic = new RadioButton
        {
            Text = LocalizationManager.T("RbWin11Classic"),
            Location = new Point(16, 74),
            Size = new Size(504, 42),
            Checked = win11ClassicActive
        };

        var btnRestartExplorer = new Button
        {
            Text = LocalizationManager.T("BtnRestartExplorer"),
            Location = new Point(16, 130),
            Size = new Size(270, 32)
        };
        btnRestartExplorer.Click += (_, _) =>
        {
            FileAssociationManager.SetWin11ClassicMenu(_rbWin11Classic.Checked);
            FileAssociationManager.RestartExplorer();
            MessageBox.Show(this, LocalizationManager.T("MsgExplorerRestarted"), "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Information);
        };

        grpWin11.Controls.AddRange([_rbWin11Default, _rbWin11Classic, btnRestartExplorer]);
        tabMenu.Controls.AddRange([grpWin10, grpWin11]);

        // ================= TAB 3: LANGUAGE (16 LANGUAGES) =================
        var tabLang = new TabPage(LocalizationManager.T("IntTabLanguage"));
        var lblLang = new Label
        {
            Text = LocalizationManager.T("LangDesc"),
            Location = new Point(12, 14),
            Size = new Size(534, 28)
        };

        _lstLanguages = new ListBox
        {
            Location = new Point(12, 46),
            Size = new Size(534, 336),
            Font = new Font("Segoe UI", 10f),
            ItemHeight = 24
        };
        foreach (var lang in LocalizationManager.SupportedLanguages)
        {
            int idx = _lstLanguages.Items.Add($"{lang.NativeName}  —  {lang.EnglishName} ({lang.Code})");
            if (lang.Code.Equals(LocalizationManager.CurrentLanguage, StringComparison.OrdinalIgnoreCase))
            {
                _lstLanguages.SelectedIndex = idx;
            }
        }

        tabLang.Controls.AddRange([lblLang, _lstLanguages]);

        _tabs.TabPages.AddRange([tabFormats, tabMenu, tabLang]);
        if (initialTab >= 0 && initialTab < _tabs.TabPages.Count)
            _tabs.SelectedIndex = initialTab;

        // Bottom buttons
        var btnApply = new Button
        {
            Text = LocalizationManager.T("BtnApply"),
            Location = new Point(214, 450),
            Size = new Size(175, 34),
            Font = new Font("Segoe UI", 9f, FontStyle.Bold)
        };
        btnApply.Click += OnApply;

        var btnUnregister = new Button
        {
            Text = LocalizationManager.T("BtnUnregister"),
            Location = new Point(395, 450),
            Size = new Size(102, 34)
        };
        btnUnregister.Click += OnUnregister;

        var btnClose = new Button
        {
            Text = LocalizationManager.T("BtnClose"),
            Location = new Point(503, 450),
            Size = new Size(77, 34),
            DialogResult = DialogResult.Cancel
        };

        CancelButton = btnClose;
        Controls.AddRange([_tabs, btnApply, btnUnregister, btnClose]);
    }

    private void PopulateFormats()
    {
        bool anyAssociated = FormatCatalog.All.Any(f => FileAssociationManager.IsExtensionAssociated(f.Extension));
        int imgIdx = 0;

        foreach (var fmt in FormatCatalog.All)
        {
            string icoPath = FormatCatalog.GetIconPathForExtension(fmt.Extension);
            if (File.Exists(icoPath))
            {
                try
                {
                    using var ico = new Icon(icoPath, 24, 24);
                    _iconList.Images.Add(ico.ToBitmap());
                }
                catch { _iconList.Images.Add(ToolbarIconFactory.CreateFileSmallIcon(24)); }
            }
            else
            {
                _iconList.Images.Add(ToolbarIconFactory.CreateFileSmallIcon(24));
            }

            var item = new ListViewItem(fmt.Extension.ToUpperInvariant(), imgIdx++)
            {
                Tag = fmt,
                Checked = anyAssociated
                    ? FileAssociationManager.IsExtensionAssociated(fmt.Extension)
                    : fmt.DefaultAssociate
            };
            item.SubItems.Add(fmt.Description);
            item.SubItems.Add(fmt.IconFileName);
            _lvFormats.Items.Add(item);
        }
    }

    private void SetChecks(Func<ArchiveFormatInfo, bool> predicate)
    {
        foreach (ListViewItem item in _lvFormats.Items)
        {
            if (item.Tag is ArchiveFormatInfo fmt)
                item.Checked = predicate(fmt);
        }
    }

    private void OnApply(object? sender, EventArgs e)
    {
        // 1. Apply Language first so context menus use the new language!
        if (_lstLanguages.SelectedIndex >= 0 && _lstLanguages.SelectedIndex < LocalizationManager.SupportedLanguages.Count)
        {
            string newLang = LocalizationManager.SupportedLanguages[_lstLanguages.SelectedIndex].Code;
            if (!newLang.Equals(LocalizationManager.CurrentLanguage, StringComparison.OrdinalIgnoreCase))
            {
                LocalizationManager.SetLanguage(newLang);
            }
        }

        // 2. Save menu settings
        var style = _rbCascade.Checked ? ContextMenuStyle.Cascading : ContextMenuStyle.Flat;
        AppSettings.Current.EnableWin10ClassicMenu = _chkEnableWin10Menu.Checked;
        AppSettings.Current.ClassicMenuStyle = style;
        AppSettings.Current.EnableWin11DirectMenu = _rbWin11Classic.Checked;
        AppSettings.Current.Save();

        // 3. Apply file associations + icons + Win10/Win11 context menus
        var selected = _lvFormats.CheckedItems
            .Cast<ListViewItem>()
            .Select(i => ((ArchiveFormatInfo)i.Tag!).Extension)
            .ToList();

        try
        {
            int count = FileAssociationManager.RegisterAssociations(
                selected,
                registerContextMenu: _chkEnableWin10Menu.Checked,
                menuStyle: style,
                enableWin11ClassicMenu: _rbWin11Classic.Checked);

            MessageBox.Show(
                this,
                string.Format(LocalizationManager.T("MsgApplied"), count),
                "WinZ",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Error:\n{ex.Message}", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void OnUnregister(object? sender, EventArgs e)
    {
        FileAssociationManager.UnregisterAll();
        SetChecks(_ => false);
        MessageBox.Show(this, LocalizationManager.T("MsgUnregistered"), "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _iconList.Dispose();
        base.Dispose(disposing);
    }
}
