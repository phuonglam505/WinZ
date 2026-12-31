using System.Collections;
using System.Diagnostics;
using WinZ.Core;

namespace WinZ.UI;

public sealed class MainForm : Form
{
    // UI Controls
    private readonly MenuStrip _menuStrip;
    private readonly ToolStrip _toolStrip;
    private readonly Panel _addressPanel;
    private readonly Button _btnUp;
    private readonly Button _btnRefresh;
    private readonly ComboBox _cmbAddress;
    private readonly TextBox _txtFilter;
    private readonly SplitContainer _splitContainer;
    private readonly TreeView _treeFolders;
    private readonly ListView _listView;
    private readonly StatusStrip _statusStrip;
    private readonly ToolStripStatusLabel _lblStatusSelection;
    private readonly ToolStripStatusLabel _lblStatusTotal;
    private readonly ToolStripStatusLabel _lblStatusEngine;
    private readonly ContextMenuStrip _listContextMenu;

    // Icons
    private readonly ImageList _smallIcons;
    private readonly Dictionary<string, int> _extIconMap = new(StringComparer.OrdinalIgnoreCase);

    // State: File Manager mode vs Archive mode
    private string _currentFolder = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
    private string? _openArchivePath;
    private string _archiveSubPath = "";
    private string? _archivePassword;
    private List<ArchiveEntry> _archiveEntries = [];
    private ArchiveSummary? _archiveSummary;

    private int _sortColumn = 0;
    private bool _sortAsc = true;

    public MainForm(string? initialPath = null)
    {
        Text = "WinZ - Trình quản lý tệp nén (7-Zip Engine)";
        Size = new Size(1020, 660);
        MinimumSize = new Size(760, 480);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9f);
        AllowDrop = true;

        string appIco = FormatCatalog.GetAppIconPath();
        if (File.Exists(appIco))
        {
            try { Icon = new Icon(appIco); } catch { }
        }

        _smallIcons = new ImageList { ImageSize = new Size(18, 18), ColorDepth = ColorDepth.Depth32Bit };
        LoadSmallIcons();

        // 1. Classic WinRAR Menu Bar
        _menuStrip = BuildMenuStrip();

        // 2. Classic WinRAR Large-Icon Toolbar
        _toolStrip = BuildToolStrip();

        // 3. Address Bar + Quick Filter
        _addressPanel = new Panel { Dock = DockStyle.Top, Height = 34, Padding = new Padding(6, 4, 6, 4), BackColor = SystemColors.Control };

        _btnUp = new Button { Text = "↑ Lên", Dock = DockStyle.Left, Width = 64, FlatStyle = FlatStyle.System };
        _btnUp.Click += (_, _) => NavigateUp();

        _btnRefresh = new Button { Text = "⟳", Dock = DockStyle.Left, Width = 32, FlatStyle = FlatStyle.System };
        _btnRefresh.Click += async (_, _) => await RefreshCurrentViewAsync();

        _txtFilter = new TextBox
        {
            Dock = DockStyle.Right,
            Width = 170,
            PlaceholderText = "Lọc nhanh tệp..."
        };
        _txtFilter.TextChanged += (_, _) => RenderCurrentList();

        _cmbAddress = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDown
        };
        _cmbAddress.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await NavigateToPathAsync(_cmbAddress.Text.Trim());
            }
        };

        var sepLeft = new Panel { Dock = DockStyle.Left, Width = 6 };
        var sepRight = new Panel { Dock = DockStyle.Right, Width = 6 };
        _addressPanel.Controls.AddRange([_cmbAddress, sepLeft, _btnRefresh, _btnUp, sepRight, _txtFilter]);

        // 4. SplitContainer (Folders Tree + File ListView)
        _splitContainer = new SplitContainer
        {
            Dock = DockStyle.Fill,
            FixedPanel = FixedPanel.Panel1,
            Panel1MinSize = 140,
            Panel2MinSize = 320,
            BorderStyle = BorderStyle.Fixed3D
        };

        _treeFolders = new TreeView
        {
            Dock = DockStyle.Fill,
            ImageList = _smallIcons,
            HideSelection = false,
            BorderStyle = BorderStyle.None
        };
        _treeFolders.BeforeExpand += OnTreeBeforeExpand;
        _treeFolders.AfterSelect += async (_, e) =>
        {
            if (e.Node?.Tag is string path && Directory.Exists(path))
            {
                if (_openArchivePath != null || !string.Equals(_currentFolder, path, StringComparison.OrdinalIgnoreCase))
                {
                    CloseArchiveState();
                    _currentFolder = path;
                    await RefreshCurrentViewAsync();
                }
            }
        };

        _listView = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            GridLines = true,
            SmallImageList = _smallIcons,
            BorderStyle = BorderStyle.None,
            AllowDrop = true
        };
        _listView.Columns.Add("Tên (Name)", 310);
        _listView.Columns.Add("Kích thước", 95, HorizontalAlignment.Right);
        _listView.Columns.Add("Đã nén", 95, HorizontalAlignment.Right);
        _listView.Columns.Add("Loại (Type)", 120);
        _listView.Columns.Add("Ngày sửa đổi", 145);
        _listView.Columns.Add("CRC32 / Thuật toán", 120);

        _listView.ItemActivate += async (_, _) => await OnListItemActivatedAsync();
        _listView.SelectedIndexChanged += (_, _) => UpdateStatusBar();
        _listView.ColumnClick += OnListColumnClick;
        _listView.KeyDown += async (_, e) => await OnListKeyDownAsync(e);

        _listContextMenu = BuildListContextMenu();
        _listView.ContextMenuStrip = _listContextMenu;

        _splitContainer.Panel1.Controls.Add(_treeFolders);
        _splitContainer.Panel2.Controls.Add(_listView);

        // 5. Status Bar
        _statusStrip = new StatusStrip();
        _lblStatusSelection = new ToolStripStatusLabel("Đã chọn: 0 mục") { Spring = false, Width = 240, TextAlign = ContentAlignment.MiddleLeft };
        _lblStatusTotal = new ToolStripStatusLabel("Tổng: 0 mục") { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        _lblStatusEngine = new ToolStripStatusLabel(SevenZipEngine.FindExecutable() != null ? "7-Zip Engine: Sẵn sàng" : "7-Zip Engine: Chưa tìm thấy!")
        {
            ForeColor = SevenZipEngine.FindExecutable() != null ? Color.DarkGreen : Color.DarkRed
        };
        _statusStrip.Items.AddRange([_lblStatusSelection, _lblStatusTotal, _lblStatusEngine]);

        // Drag & Drop support
        DragEnter += (_, e) =>
        {
            if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
                e.Effect = DragDropEffects.Copy;
        };
        DragDrop += async (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
            {
                await HandleDroppedFilesAsync(files);
            }
        };

        // Add controls in correct docking order
        Controls.Add(_splitContainer);
        Controls.Add(_addressPanel);
        Controls.Add(_toolStrip);
        Controls.Add(_menuStrip);
        Controls.Add(_statusStrip);
        MainMenuStrip = _menuStrip;

        LocalizationManager.LanguageChanged += ApplyLocalization;
        ApplyLocalization();
        PopulateDriveTree();

        Load += (_, _) =>
        {
            int desired = Math.Min(210, Math.Max(150, ClientSize.Width / 5));
            if (ClientSize.Width > desired + _splitContainer.Panel2MinSize)
            {
                _splitContainer.SplitterDistance = desired;
            }
        };

        Shown += async (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(initialPath))
            {
                await NavigateToPathAsync(initialPath);
            }
            else
            {
                await RefreshCurrentViewAsync();
            }
        };
    }

    private void LoadSmallIcons()
    {
        _smallIcons.Images.Add("folder", ToolbarIconFactory.CreateFolderSmallIcon(18));
        _smallIcons.Images.Add("up", ToolbarIconFactory.CreateUpFolderSmallIcon(18));
        _smallIcons.Images.Add("file", ToolbarIconFactory.CreateFileSmallIcon(18));
        _smallIcons.Images.Add("drive", ToolbarIconFactory.CreateDriveSmallIcon(18));

        foreach (var fmt in FormatCatalog.All)
        {
            if (_extIconMap.ContainsKey(fmt.Extension)) continue;
            string icoPath = FormatCatalog.GetIconPathForExtension(fmt.Extension);
            if (File.Exists(icoPath))
            {
                try
                {
                    using var ico = new Icon(icoPath, 18, 18);
                    _smallIcons.Images.Add(ico.ToBitmap());
                    _extIconMap[fmt.Extension] = _smallIcons.Images.Count - 1;
                }
                catch { }
            }
        }
    }

    private MenuStrip BuildMenuStrip()
    {
        var ms = new MenuStrip();

        var mFile = new ToolStripMenuItem("&Tệp");
        mFile.DropDownItems.Add("Mở tệp nén... (Ctrl+O)", null, async (_, _) => await OpenArchiveDialogAsync());
        mFile.DropDownItems.Add("Đóng tệp nén", null, async (_, _) => { CloseArchiveState(); await RefreshCurrentViewAsync(); });
        mFile.DropDownItems.Add(new ToolStripSeparator());
        mFile.DropDownItems.Add("Mở thư mục hiện tại", null, (_, _) => OpenInExplorer(_currentFolder));
        mFile.DropDownItems.Add(new ToolStripSeparator());
        mFile.DropDownItems.Add("Thoát (Alt+F4)", null, (_, _) => Close());

        var mCommands = new ToolStripMenuItem("&Lệnh");
        mCommands.DropDownItems.Add("Thêm tệp vào tệp nén... (Alt+A)", null, async (_, _) => await CommandAddAsync());
        mCommands.DropDownItems.Add("Giải nén đến thư mục... (Alt+E)", null, async (_, _) => await CommandExtractAsync());
        mCommands.DropDownItems.Add("Kiểm tra tệp nén (Alt+T)", null, (_, _) => CommandTest());
        mCommands.DropDownItems.Add("Xem tệp (Alt+V)", null, async (_, _) => await CommandViewAsync());
        mCommands.DropDownItems.Add("Xóa (Delete)", null, async (_, _) => await CommandDeleteAsync());

        var mTools = new ToolStripMenuItem("&Công cụ");
        mTools.DropDownItems.Add("Hướng dẫn nhanh", null, async (_, _) => await CommandWizardAsync());
        mTools.DropDownItems.Add("Tìm tệp trong tệp nén (F3)", null, (_, _) => CommandFind());
        mTools.DropDownItems.Add("Thông tin tệp nén (Alt+I)", null, (_, _) => CommandInfo());

        var mOptions = new ToolStripMenuItem("&Cài đặt");
        mOptions.DropDownItems.Add("Tích hợp hệ thống, Trình đơn chuột phải && Biểu tượng...", null, (_, _) => OpenIntegrationDialog(0));
        mOptions.DropDownItems.Add("Cài đặt trình đơn chuột phải (Win 10 / Win 11)...", null, (_, _) => OpenIntegrationDialog(1));

        var mLang = new ToolStripMenuItem("Ngôn ngữ");
        foreach (var lang in LocalizationManager.SupportedLanguages)
        {
            string code = lang.Code;
            var item = new ToolStripMenuItem($"{lang.NativeName} ({lang.EnglishName})")
            {
                Checked = code.Equals(LocalizationManager.CurrentLanguage, StringComparison.OrdinalIgnoreCase),
                Tag = code
            };
            item.Click += (_, _) =>
            {
                LocalizationManager.SetLanguage(code);
                foreach (ToolStripMenuItem sub in mLang.DropDownItems)
                    sub.Checked = string.Equals(sub.Tag as string, code, StringComparison.OrdinalIgnoreCase);
            };
            mLang.DropDownItems.Add(item);
        }
        mOptions.DropDownItems.Add(mLang);
        mOptions.DropDownItems.Add(new ToolStripSeparator());

        var toggleTree = new ToolStripMenuItem("Hiện cây thư mục (Ctrl+T)") { Checked = true, CheckOnClick = true };
        toggleTree.CheckedChanged += (_, _) => _splitContainer.Panel1Collapsed = !toggleTree.Checked;
        mOptions.DropDownItems.Add(toggleTree);

        var mHelp = new ToolStripMenuItem("&Trợ giúp");
        mHelp.DropDownItems.Add("Giới thiệu WinZ...", null, (_, _) => ShowAboutDialog());

        ms.Items.AddRange([mFile, mCommands, mTools, mOptions, mHelp]);
        return ms;
    }

    private ToolStrip BuildToolStrip()
    {
        var ts = new ToolStrip
        {
            ImageScalingSize = new Size(36, 36),
            GripStyle = ToolStripGripStyle.Hidden,
            BackColor = Color.FromArgb(245, 247, 250),
            Padding = new Padding(4, 2, 4, 2)
        };

        ToolStripButton MakeBtn(string text, string tooltip, Bitmap icon, EventHandler onClick)
        {
            var b = new ToolStripButton(text, icon, onClick)
            {
                TextImageRelation = TextImageRelation.ImageAboveText,
                ImageAlign = ContentAlignment.TopCenter,
                TextAlign = ContentAlignment.BottomCenter,
                AutoSize = false,
                Size = new Size(68, 60),
                ToolTipText = tooltip,
                Font = new Font("Segoe UI", 8.5f)
            };
            return b;
        }

        ts.Items.Add(MakeBtn("Nén (Add)", "Thêm tệp/thư mục vào tệp nén (Alt+A)", ToolbarIconFactory.CreateAddIcon(), async (_, _) => await CommandAddAsync()));
        ts.Items.Add(MakeBtn("Giải nén", "Giải nén tệp nén đến thư mục (Alt+E)", ToolbarIconFactory.CreateExtractIcon(), async (_, _) => await CommandExtractAsync()));
        ts.Items.Add(MakeBtn("Kiểm tra", "Kiểm tra tính toàn vẹn của tệp nén (Alt+T)", ToolbarIconFactory.CreateTestIcon(), (_, _) => CommandTest()));
        ts.Items.Add(MakeBtn("Xem tệp", "Xem nội dung tệp đã chọn (Alt+V)", ToolbarIconFactory.CreateViewIcon(), async (_, _) => await CommandViewAsync()));
        ts.Items.Add(MakeBtn("Xóa", "Xóa tệp đã chọn (Delete)", ToolbarIconFactory.CreateDeleteIcon(), async (_, _) => await CommandDeleteAsync()));
        ts.Items.Add(new ToolStripSeparator());
        ts.Items.Add(MakeBtn("Tìm kiếm", "Tìm tệp bên trong tệp nén (F3)", ToolbarIconFactory.CreateFindIcon(), (_, _) => CommandFind()));
        ts.Items.Add(MakeBtn("Wizard", "Trình hướng dẫn nén/giải nén nhanh", ToolbarIconFactory.CreateWizardIcon(), async (_, _) => await CommandWizardAsync()));
        ts.Items.Add(MakeBtn("Thông tin", "Xem thông tin chi tiết tệp nén (Alt+I)", ToolbarIconFactory.CreateInfoIcon(), (_, _) => CommandInfo()));
        ts.Items.Add(new ToolStripSeparator());
        ts.Items.Add(MakeBtn("Cài Icon", "Đặt lại icon cho các định dạng tệp nén & tích hợp Windows", ToolbarIconFactory.CreateSettingsIcon(), (_, _) => OpenIntegrationDialog()));

        return ts;
    }

    private ContextMenuStrip BuildListContextMenu()
    {
        var cms = new ContextMenuStrip();
        cms.Items.Add("Mở / Xem tệp", null, async (_, _) => await CommandViewAsync());
        cms.Items.Add(new ToolStripSeparator());
        cms.Items.Add("Thêm vào tệp nén...", null, async (_, _) => await CommandAddAsync());
        cms.Items.Add("Giải nén đến thư mục...", null, async (_, _) => await CommandExtractAsync());
        cms.Items.Add("Giải nén tại đây", null, async (_, _) => await CommandExtractHereAsync());
        cms.Items.Add(new ToolStripSeparator());
        cms.Items.Add("Kiểm tra tệp nén", null, (_, _) => CommandTest());
        cms.Items.Add("Xóa", null, async (_, _) => await CommandDeleteAsync());
        return cms;
    }

    private void PopulateDriveTree()
    {
        _treeFolders.BeginUpdate();
        _treeFolders.Nodes.Clear();

        // Quick access nodes
        void AddQuickNode(string title, string path)
        {
            if (!Directory.Exists(path)) return;
            var node = new TreeNode(title) { Tag = path, ImageKey = "folder", SelectedImageKey = "folder" };
            node.Nodes.Add(new TreeNode("..."));
            _treeFolders.Nodes.Add(node);
        }

        AddQuickNode("Màn hình chính", Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
        AddQuickNode("Tài liệu", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
        AddQuickNode("Tải xuống", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"));

        foreach (var drive in DriveInfo.GetDrives())
        {
            if (!drive.IsReady) continue;
            string label = string.IsNullOrEmpty(drive.VolumeLabel) ? drive.Name : $"{drive.VolumeLabel} ({drive.Name.TrimEnd('\\')})";
            var node = new TreeNode(label) { Tag = drive.RootDirectory.FullName, ImageKey = "drive", SelectedImageKey = "drive" };
            node.Nodes.Add(new TreeNode("..."));
            _treeFolders.Nodes.Add(node);
        }

        _treeFolders.EndUpdate();
    }

    private void OnTreeBeforeExpand(object? sender, TreeViewCancelEventArgs e)
    {
        if (e.Node?.Tag is not string dirPath) return;
        if (e.Node.Nodes.Count == 1 && e.Node.Nodes[0].Text == "...")
        {
            e.Node.Nodes.Clear();
            try
            {
                foreach (string sub in Directory.GetDirectories(dirPath))
                {
                    var di = new DirectoryInfo(sub);
                    if ((di.Attributes & FileAttributes.System) != 0) continue;
                    var child = new TreeNode(di.Name) { Tag = di.FullName, ImageKey = "folder", SelectedImageKey = "folder" };
                    child.Nodes.Add(new TreeNode("..."));
                    e.Node.Nodes.Add(child);
                }
            }
            catch { }
        }
    }

    private async Task NavigateToPathAsync(string path)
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
            await RefreshCurrentViewAsync();
        }
        else
        {
            MessageBox.Show(this, $"Đường dẫn không tồn tại:\n{path}", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    public async Task OpenArchiveAsync(string archivePath, string? password = null)
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            var (entries, summary) = await SevenZipEngine.ListArchiveAsync(archivePath, password);
            _openArchivePath = Path.GetFullPath(archivePath);
            _currentFolder = Path.GetDirectoryName(_openArchivePath) ?? _currentFolder;
            _archiveSubPath = "";
            _archivePassword = password;
            _archiveEntries = entries;
            _archiveSummary = summary;
            _txtFilter.Text = "";
            RenderCurrentList();
        }
        catch (UnauthorizedAccessException)
        {
            Cursor = Cursors.Default;
            using var pwdDlg = new PasswordPromptDialog(Path.GetFileName(archivePath));
            if (pwdDlg.ShowDialog(this) == DialogResult.OK)
            {
                await OpenArchiveAsync(archivePath, pwdDlg.Password);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Không thể mở tệp nén:\n{ex.Message}", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void CloseArchiveState()
    {
        _openArchivePath = null;
        _archiveSubPath = "";
        _archivePassword = null;
        _archiveEntries.Clear();
        _archiveSummary = null;
    }

    private async Task RefreshCurrentViewAsync()
    {
        if (_openArchivePath != null)
        {
            if (File.Exists(_openArchivePath))
            {
                string keepSub = _archiveSubPath;
                await OpenArchiveAsync(_openArchivePath, _archivePassword);
                _archiveSubPath = keepSub;
                RenderCurrentList();
            }
            else
            {
                CloseArchiveState();
                RenderCurrentList();
            }
        }
        else
        {
            RenderCurrentList();
        }
    }

    private void RenderCurrentList()
    {
        string filter = _txtFilter.Text.Trim();
        _listView.BeginUpdate();
        _listView.Items.Clear();

        if (_openArchivePath != null)
        {
            string displayPath = string.IsNullOrEmpty(_archiveSubPath)
                ? _openArchivePath
                : $"{_openArchivePath}\\{_archiveSubPath}";
            _cmbAddress.Text = displayPath;
            Text = $"{Path.GetFileName(_openArchivePath)} - WinZ";

            // Up item (..)
            var upItem = new ListViewItem("..") { ImageKey = "up", Tag = "UP" };
            upItem.SubItems.AddRange(["", "", "Thư mục cha", "", ""]);
            _listView.Items.Add(upItem);

            // Synthesize virtual directories + direct children under _archiveSubPath
            var virtualDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var directEntries = new List<ArchiveEntry>();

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
                if (slash >= 0)
                {
                    virtualDirs.Add(rel[..slash]);
                }
                else if (entry.IsDirectory)
                {
                    virtualDirs.Add(rel);
                }
                else
                {
                    directEntries.Add(entry);
                }
            }

            foreach (string dirName in virtualDirs.OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrEmpty(filter) && !dirName.Contains(filter, StringComparison.OrdinalIgnoreCase)) continue;
                string fullDir = string.IsNullOrEmpty(_archiveSubPath) ? dirName : $"{_archiveSubPath}\\{dirName}";
                var item = new ListViewItem(dirName)
                {
                    ImageKey = "folder",
                    Tag = new ArchiveEntry { FullPath = fullDir, Name = dirName, IsDirectory = true }
                };
                item.SubItems.AddRange(["", "", "Thư mục", "", ""]);
                _listView.Items.Add(item);
            }

            foreach (var entry in directEntries.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase))
            {
                if (!string.IsNullOrEmpty(filter) && !entry.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)) continue;
                string displayName = entry.Encrypted ? entry.Name + " *" : entry.Name;
                var item = new ListViewItem(displayName) { Tag = entry };
                SetFileIcon(item, Path.GetExtension(entry.Name));
                item.SubItems.Add(SevenZipEngine.FormatSize(entry.Size));
                item.SubItems.Add(entry.PackedSize > 0 ? SevenZipEngine.FormatSize(entry.PackedSize) : "");
                item.SubItems.Add(entry.TypeDescription);
                item.SubItems.Add(entry.Modified?.ToString("dd/MM/yyyy HH:mm") ?? "");
                item.SubItems.Add(!string.IsNullOrEmpty(entry.Crc) ? entry.Crc : entry.Method);
                _listView.Items.Add(item);
            }
        }
        else
        {
            _cmbAddress.Text = _currentFolder;
            Text = $"{_currentFolder} - WinZ";

            var parent = Directory.GetParent(_currentFolder);
            if (parent != null)
            {
                var upItem = new ListViewItem("..") { ImageKey = "up", Tag = "UP" };
                upItem.SubItems.AddRange(["", "", "Thư mục cha", "", ""]);
                _listView.Items.Add(upItem);
            }

            try
            {
                var di = new DirectoryInfo(_currentFolder);
                foreach (var sub in di.GetDirectories().OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase))
                {
                    if ((sub.Attributes & FileAttributes.System) != 0) continue;
                    if (!string.IsNullOrEmpty(filter) && !sub.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)) continue;

                    var item = new ListViewItem(sub.Name) { ImageKey = "folder", Tag = sub };
                    item.SubItems.Add("");
                    item.SubItems.Add("");
                    item.SubItems.Add("Thư mục");
                    item.SubItems.Add(sub.LastWriteTime.ToString("dd/MM/yyyy HH:mm"));
                    item.SubItems.Add("");
                    _listView.Items.Add(item);
                }

                foreach (var fi in di.GetFiles().OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase))
                {
                    if ((fi.Attributes & FileAttributes.System) != 0) continue;
                    if (!string.IsNullOrEmpty(filter) && !fi.Name.Contains(filter, StringComparison.OrdinalIgnoreCase)) continue;

                    var item = new ListViewItem(fi.Name) { Tag = fi };
                    SetFileIcon(item, fi.Extension);
                    item.SubItems.Add(SevenZipEngine.FormatSize(fi.Length));
                    item.SubItems.Add("");
                    var fmt = FormatCatalog.FindByExtension(fi.Extension);
                    item.SubItems.Add(fmt != null ? fmt.Description : $"{fi.Extension.TrimStart('.').ToUpperInvariant()} File");
                    item.SubItems.Add(fi.LastWriteTime.ToString("dd/MM/yyyy HH:mm"));
                    item.SubItems.Add("");
                    _listView.Items.Add(item);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Không thể đọc thư mục:\n{ex.Message}", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        _listView.EndUpdate();
        UpdateStatusBar();
    }

    private void SetFileIcon(ListViewItem item, string ext)
    {
        if (!string.IsNullOrEmpty(ext) && _extIconMap.TryGetValue(ext, out int idx))
        {
            item.ImageIndex = idx;
        }
        else
        {
            item.ImageKey = "file";
        }
    }

    private void UpdateStatusBar()
    {
        int total = _listView.Items.Count;
        if (total > 0 && _listView.Items[0].Tag as string == "UP") total--;

        int selectedCount = 0;
        long selectedBytes = 0;
        foreach (ListViewItem item in _listView.SelectedItems)
        {
            if (item.Tag as string == "UP") continue;
            selectedCount++;
            if (item.Tag is FileInfo fi) selectedBytes += fi.Length;
            else if (item.Tag is ArchiveEntry ae && !ae.IsDirectory) selectedBytes += ae.Size;
        }

        _lblStatusSelection.Text = selectedCount > 0
            ? $"Đã chọn: {selectedCount} mục ({SevenZipEngine.FormatSize(selectedBytes)})"
            : "Đã chọn: 0 mục";

        _lblStatusTotal.Text = _openArchivePath != null
            ? $"Trong tệp nén: {total} mục | Tổng: {_archiveSummary?.FileCount ?? 0} tệp, {_archiveSummary?.FolderCount ?? 0} thư mục"
            : $"Thư mục hiện tại: {total} mục";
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

    private async Task OnListItemActivatedAsync()
    {
        if (_listView.SelectedItems.Count == 0) return;
        var item = _listView.SelectedItems[0];

        if (item.Tag as string == "UP")
        {
            NavigateUp();
            return;
        }

        if (_openArchivePath != null && item.Tag is ArchiveEntry entry)
        {
            if (entry.IsDirectory)
            {
                _archiveSubPath = entry.FullPath;
                RenderCurrentList();
            }
            else
            {
                await ExtractAndViewEntryAsync(entry);
            }
        }
        else if (item.Tag is DirectoryInfo di)
        {
            _currentFolder = di.FullName;
            _txtFilter.Text = "";
            RenderCurrentList();
        }
        else if (item.Tag is FileInfo fi)
        {
            if (FormatCatalog.IsArchiveExtension(fi.Extension))
            {
                await OpenArchiveAsync(fi.FullName);
            }
            else
            {
                OpenWithDefaultApp(fi.FullName);
            }
        }
    }

    private async Task CommandAddAsync()
    {
        List<string> sources = [];
        string outputDir = _currentFolder;
        string suggestedName = "Archive";

        if (_openArchivePath != null)
        {
            // Adding external files into the currently open archive
            using var ofd = new OpenFileDialog { Title = "Chọn tệp để thêm vào tệp nén", Multiselect = true };
            if (ofd.ShowDialog(this) != DialogResult.OK) return;
            sources.AddRange(ofd.FileNames);

            var res = ProgressDialog.RunOperation(
                this,
                "Đang thêm vào tệp nén...",
                $"Đang cập nhật {Path.GetFileName(_openArchivePath)}",
                (prog, ct) => SevenZipEngine.AddToArchiveAsync(new AddArchiveOptions
                {
                    ArchivePath = _openArchivePath,
                    SourcePaths = sources,
                    Format = Path.GetExtension(_openArchivePath).TrimStart('.').ToLowerInvariant() switch
                    {
                        "gz" => "gzip",
                        "bz2" => "bzip2",
                        var x when x is "7z" or "zip" or "tar" or "xz" or "wim" => x,
                        _ => "7z"
                    },
                    Password = _archivePassword
                }, prog, ct));

            if (!res.Success)
                MessageBox.Show(this, $"Lỗi khi thêm tệp:\n{res.ErrorMessage}", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            else
                await RefreshCurrentViewAsync();
            return;
        }

        // File Manager mode: collect selected files/folders
        foreach (ListViewItem item in _listView.SelectedItems)
        {
            if (item.Tag is FileSystemInfo fsi)
                sources.Add(fsi.FullName);
        }

        if (sources.Count == 0)
        {
            using var ofd = new OpenFileDialog { Title = "Chọn các tệp cần nén", Multiselect = true, InitialDirectory = _currentFolder };
            if (ofd.ShowDialog(this) != DialogResult.OK) return;
            sources.AddRange(ofd.FileNames);
            outputDir = Path.GetDirectoryName(sources[0]) ?? _currentFolder;
        }

        suggestedName = sources.Count == 1
            ? Path.GetFileNameWithoutExtension(sources[0])
            : new DirectoryInfo(outputDir).Name;

        using var dlg = new AddArchiveDialog(sources, outputDir, suggestedName);
        if (dlg.ShowDialog(this) != DialogResult.OK || dlg.Options == null) return;

        var result = ProgressDialog.RunOperation(
            this,
            "Đang nén tệp (WinZ)...",
            $"Đang tạo {Path.GetFileName(dlg.Options.ArchivePath)}",
            (prog, ct) => SevenZipEngine.AddToArchiveAsync(dlg.Options, prog, ct));

        if (!result.Success)
        {
            MessageBox.Show(this, $"Nén không thành công:\n{result.ErrorMessage}", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        else
        {
            await RefreshCurrentViewAsync();
        }
    }

    private async Task CommandExtractAsync()
    {
        string? archiveToExtract = _openArchivePath;
        List<string>? specificEntries = null;

        if (archiveToExtract != null)
        {
            var sel = _listView.SelectedItems
                .Cast<ListViewItem>()
                .Select(i => i.Tag as ArchiveEntry)
                .Where(e => e != null)
                .Select(e => e!.FullPath)
                .ToList();
            if (sel.Count > 0) specificEntries = sel;
        }
        else
        {
            var selArchive = _listView.SelectedItems
                .Cast<ListViewItem>()
                .Select(i => i.Tag as FileInfo)
                .FirstOrDefault(f => f != null && FormatCatalog.IsArchiveExtension(f.Extension));

            if (selArchive != null)
            {
                archiveToExtract = selArchive.FullName;
            }
            else
            {
                using var ofd = new OpenFileDialog
                {
                    Title = "Chọn tệp nén cần giải nén",
                    Filter = FormatCatalog.BuildOpenFileFilter(),
                    InitialDirectory = _currentFolder
                };
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                archiveToExtract = ofd.FileName;
            }
        }

        string defaultDest = Path.Combine(
            Path.GetDirectoryName(archiveToExtract) ?? _currentFolder,
            Path.GetFileNameWithoutExtension(archiveToExtract));

        using var dlg = new ExtractDialog(archiveToExtract, defaultDest, specificEntries, _archivePassword);
        if (dlg.ShowDialog(this) != DialogResult.OK || dlg.Options == null) return;

        var result = ProgressDialog.RunOperation(
            this,
            "Đang giải nén (WinZ)...",
            $"Giải nén {Path.GetFileName(archiveToExtract)}",
            (prog, ct) => SevenZipEngine.ExtractArchiveAsync(dlg.Options, prog, ct));

        if (!result.Success)
        {
            MessageBox.Show(this, $"Giải nén thất bại:\n{result.ErrorMessage}", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        else
        {
            if (dlg.OpenFolderAfter) OpenInExplorer(dlg.Options.OutputDirectory);
            await RefreshCurrentViewAsync();
        }
    }

    private async Task CommandExtractHereAsync()
    {
        string? archivePath = _openArchivePath ??
            _listView.SelectedItems.Cast<ListViewItem>()
                .Select(i => i.Tag as FileInfo)
                .FirstOrDefault(f => f != null && FormatCatalog.IsArchiveExtension(f.Extension))?.FullName;

        if (archivePath == null) return;

        string dest = Path.GetDirectoryName(archivePath) ?? _currentFolder;
        var res = ProgressDialog.RunOperation(
            this,
            "Giải nén tại đây (WinZ)...",
            $"Đang giải nén {Path.GetFileName(archivePath)}",
            (prog, ct) => SevenZipEngine.ExtractArchiveAsync(new ExtractOptions
            {
                ArchivePath = archivePath,
                OutputDirectory = dest,
                Password = _archivePassword
            }, prog, ct));

        if (!res.Success)
            MessageBox.Show(this, $"Giải nén thất bại:\n{res.ErrorMessage}", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Error);
        else
            await RefreshCurrentViewAsync();
    }

    private void CommandTest()
    {
        string? archivePath = _openArchivePath ??
            _listView.SelectedItems.Cast<ListViewItem>()
                .Select(i => i.Tag as FileInfo)
                .FirstOrDefault(f => f != null && FormatCatalog.IsArchiveExtension(f.Extension))?.FullName;

        if (archivePath == null)
        {
            MessageBox.Show(this, "Vui lòng chọn hoặc mở một tệp nén để kiểm tra.", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var res = ProgressDialog.RunOperation(
            this,
            "Đang kiểm tra tệp nén (WinZ)...",
            $"Kiểm tra {Path.GetFileName(archivePath)}",
            (prog, ct) => SevenZipEngine.TestArchiveAsync(archivePath, _archivePassword, prog, ct));

        if (res.Success)
        {
            MessageBox.Show(this, "Không tìm thấy lỗi nào trong tệp nén! Tệp hoàn toàn nguyên vẹn.", "WinZ - Kiểm tra thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else
        {
            MessageBox.Show(this, $"Phát hiện lỗi trong tệp nén:\n{res.ErrorMessage}", "WinZ - Lỗi tệp nén", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task CommandViewAsync()
    {
        await OnListItemActivatedAsync();
    }

    private async Task ExtractAndViewEntryAsync(ArchiveEntry entry)
    {
        if (_openArchivePath == null) return;
        string tempDir = Path.Combine(Path.GetTempPath(), "WinZ_View", Guid.NewGuid().ToString("N")[..8]);
        var res = ProgressDialog.RunOperation(
            this,
            "Đang mở tệp...",
            $"Trích xuất tạm {entry.Name}",
            (prog, ct) => SevenZipEngine.ExtractArchiveAsync(new ExtractOptions
            {
                ArchivePath = _openArchivePath,
                OutputDirectory = tempDir,
                SpecificEntries = [entry.FullPath],
                KeepFullPaths = false,
                Password = _archivePassword
            }, prog, ct));

        if (!res.Success)
        {
            MessageBox.Show(this, $"Không thể mở tệp:\n{res.ErrorMessage}", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        string extractedFile = Path.Combine(tempDir, entry.Name);
        if (File.Exists(extractedFile))
        {
            OpenWithDefaultApp(extractedFile);
        }
        await Task.CompletedTask;
    }

    private async Task CommandDeleteAsync()
    {
        if (_listView.SelectedItems.Count == 0) return;

        if (_openArchivePath != null)
        {
            var targets = _listView.SelectedItems
                .Cast<ListViewItem>()
                .Select(i => i.Tag as ArchiveEntry)
                .Where(e => e != null)
                .Select(e => e!.FullPath)
                .ToList();
            if (targets.Count == 0) return;

            if (MessageBox.Show(this, $"Xóa {targets.Count} mục khỏi tệp nén?", "WinZ", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            var res = ProgressDialog.RunOperation(
                this,
                "Đang xóa khỏi tệp nén...",
                $"Đang cập nhật {Path.GetFileName(_openArchivePath)}",
                (prog, ct) => SevenZipEngine.DeleteFromArchiveAsync(_openArchivePath, targets, _archivePassword, prog, ct));

            if (!res.Success)
                MessageBox.Show(this, $"Không thể xóa:\n{res.ErrorMessage}", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            else
                await RefreshCurrentViewAsync();
        }
        else
        {
            var targets = _listView.SelectedItems
                .Cast<ListViewItem>()
                .Select(i => i.Tag as FileSystemInfo)
                .Where(f => f != null)
                .ToList();
            if (targets.Count == 0) return;

            if (MessageBox.Show(this, $"Bạn có chắc muốn xóa vĩnh viễn {targets.Count} mục đã chọn?", "WinZ", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            foreach (var fsi in targets)
            {
                try
                {
                    if (fsi is DirectoryInfo di) di.Delete(recursive: true);
                    else fsi!.Delete();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, $"Không thể xóa {fsi!.Name}:\n{ex.Message}", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            await RefreshCurrentViewAsync();
        }
    }

    private void CommandFind()
    {
        if (_openArchivePath == null)
        {
            _txtFilter.Focus();
            return;
        }

        using var dlg = new FindDialog(Path.GetFileName(_openArchivePath), _archiveEntries);
        if (dlg.ShowDialog(this) == DialogResult.OK && dlg.SelectedEntry != null)
        {
            _archiveSubPath = dlg.SelectedEntry.DirectoryPath;
            RenderCurrentList();
        }
    }

    private async Task CommandWizardAsync()
    {
        using var wiz = new WizardDialog();
        if (wiz.ShowDialog(this) != DialogResult.OK) return;

        if (wiz.SelectedAction == WizardAction.ExtractArchive)
        {
            await CommandExtractAsync();
        }
        else if (wiz.SelectedAction == WizardAction.CreateArchive)
        {
            await CommandAddAsync();
        }
    }

    private void CommandInfo()
    {
        if (_archiveSummary == null)
        {
            MessageBox.Show(this, "Vui lòng mở một tệp nén trước để xem thông tin chi tiết.", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dlg = new ArchiveInfoDialog(_archiveSummary);
        dlg.ShowDialog(this);
    }

    private void OpenIntegrationDialog(int initialTab = 0)
    {
        using var dlg = new IntegrationDialog(initialTab);
        dlg.ShowDialog(this);
    }

    private void ApplyLocalization()
    {
        if (IsDisposed) return;
        if (_openArchivePath == null) Text = LocalizationManager.T("AppTitle");

        if (_menuStrip.Items.Count >= 5)
        {
            _menuStrip.Items[0].Text = LocalizationManager.T("MenuFile");
            _menuStrip.Items[1].Text = LocalizationManager.T("MenuCommands");
            _menuStrip.Items[2].Text = LocalizationManager.T("MenuTools");
            _menuStrip.Items[3].Text = LocalizationManager.T("MenuOptions");
            _menuStrip.Items[4].Text = LocalizationManager.T("MenuHelp");
        }

        string[] tbKeys = ["TbAdd", "TbExtract", "TbTest", "TbView", "TbDelete", "", "TbFind", "TbWizard", "TbInfo", "", "TbSettings"];
        for (int i = 0; i < Math.Min(_toolStrip.Items.Count, tbKeys.Length); i++)
        {
            if (!string.IsNullOrEmpty(tbKeys[i]))
                _toolStrip.Items[i].Text = LocalizationManager.T(tbKeys[i]);
        }

        _btnUp.Text = LocalizationManager.T("BtnUp");
        _txtFilter.PlaceholderText = LocalizationManager.T("FilterPlaceholder");

        if (_listView.Columns.Count >= 6)
        {
            _listView.Columns[0].Text = LocalizationManager.T("ColName");
            _listView.Columns[1].Text = LocalizationManager.T("ColSize");
            _listView.Columns[2].Text = LocalizationManager.T("ColPacked");
            _listView.Columns[3].Text = LocalizationManager.T("ColType");
            _listView.Columns[4].Text = LocalizationManager.T("ColModified");
            _listView.Columns[5].Text = LocalizationManager.T("ColCrc");
        }

        _lblStatusEngine.Text = SevenZipEngine.FindExecutable() != null
            ? LocalizationManager.T("EngineReady")
            : LocalizationManager.T("EngineMissing");
        UpdateStatusBar();
    }

    private async Task OpenArchiveDialogAsync()
    {
        using var ofd = new OpenFileDialog
        {
            Title = "Mở tệp nén",
            Filter = FormatCatalog.BuildOpenFileFilter(),
            InitialDirectory = _currentFolder
        };
        if (ofd.ShowDialog(this) == DialogResult.OK)
        {
            await OpenArchiveAsync(ofd.FileName);
        }
    }

    private async Task HandleDroppedFilesAsync(string[] files)
    {
        if (files.Length == 1 && File.Exists(files[0]) && FormatCatalog.IsArchiveExtension(Path.GetExtension(files[0])))
        {
            await OpenArchiveAsync(files[0]);
            return;
        }

        string outDir = Path.GetDirectoryName(files[0]) ?? _currentFolder;
        string baseName = files.Length == 1 ? Path.GetFileNameWithoutExtension(files[0]) : "Archive";
        using var dlg = new AddArchiveDialog(files, outDir, baseName);
        if (dlg.ShowDialog(this) == DialogResult.OK && dlg.Options != null)
        {
            var res = ProgressDialog.RunOperation(
                this,
                "Đang nén tệp (WinZ)...",
                $"Đang tạo {Path.GetFileName(dlg.Options.ArchivePath)}",
                (prog, ct) => SevenZipEngine.AddToArchiveAsync(dlg.Options, prog, ct));
            if (!res.Success)
                MessageBox.Show(this, $"Lỗi:\n{res.ErrorMessage}", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            else
                await RefreshCurrentViewAsync();
        }
    }

    private async Task OnListKeyDownAsync(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Back) NavigateUp();
        else if (e.KeyCode == Keys.F5) await RefreshCurrentViewAsync();
        else if (e.KeyCode == Keys.Delete) await CommandDeleteAsync();
        else if (e.KeyCode == Keys.F3) CommandFind();
        else if (e.Alt && e.KeyCode == Keys.A) await CommandAddAsync();
        else if (e.Alt && e.KeyCode == Keys.E) await CommandExtractAsync();
        else if (e.Alt && e.KeyCode == Keys.T) CommandTest();
        else if (e.Alt && e.KeyCode == Keys.I) CommandInfo();
    }

    private void OnListColumnClick(object? sender, ColumnClickEventArgs e)
    {
        if (_sortColumn == e.Column) _sortAsc = !_sortAsc;
        else { _sortColumn = e.Column; _sortAsc = true; }
        _listView.ListViewItemSorter = new ListItemComparer(_sortColumn, _sortAsc);
        _listView.Sort();
    }

    private void ShowAboutDialog()
    {
        string enginePath = SevenZipEngine.FindExecutable() ?? "Chưa tìm thấy";
        MessageBox.Show(
            this,
            "WinZ Archiver v1.0\n\n" +
            "• Giao diện quản lý tệp nén theo phong cách WinRAR cổ điển.\n" +
            "• Sử dụng lõi nén/giải nén mã nguồn mở 7-Zip (LGPL).\n" +
            "• Hỗ trợ đầy đủ icon riêng cho 20+ định dạng phổ biến (.zip, .rar, .7z, .tar, .gz, .bz2, .xz, .iso, .cab, .wim, .zst, .apk, .jar, ...).\n\n" +
            $"7-Zip Engine: {enginePath}",
            "Giới thiệu WinZ",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private static void OpenInExplorer(string path)
    {
        try { Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true }); } catch { }
    }

    private static void OpenWithDefaultApp(string filePath)
    {
        try { Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show($"Không thể mở tệp:\n{ex.Message}", "WinZ", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            LocalizationManager.LanguageChanged -= ApplyLocalization;
            _smallIcons.Dispose();
        }
        base.Dispose(disposing);
    }

    private sealed class ListItemComparer(int column, bool asc) : IComparer
    {
        public int Compare(object? x, object? y)
        {
            if (x is not ListViewItem lx || y is not ListViewItem ly) return 0;
            if (lx.Tag as string == "UP") return -1;
            if (ly.Tag as string == "UP") return 1;

            string sx = column < lx.SubItems.Count ? lx.SubItems[column].Text : "";
            string sy = column < ly.SubItems.Count ? ly.SubItems[column].Text : "";
            int cmp = string.Compare(sx, sy, StringComparison.OrdinalIgnoreCase);
            return asc ? cmp : -cmp;
        }
    }
}
