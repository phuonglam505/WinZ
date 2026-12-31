using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using Microsoft.Win32;

namespace WinZ.Setup;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        bool isUninstall = args.Any(a => a.Equals("--uninstall", StringComparison.OrdinalIgnoreCase));
        if (isUninstall)
            Application.Run(new UninstallForm());
        else
            Application.Run(new SetupForm());
    }
}

internal static class SetupStrings
{
    public static readonly (string Code, string Label)[] Languages =
    [
        ("en",    "English (Default)"),
        ("vi",    "Tiếng Việt (Vietnamese)"),
        ("zh-CN", "中文 (简体) — Simplified Chinese"),
        ("zh-TW", "中文 (繁體) — Traditional Chinese"),
        ("ja",    "日本語 — Japanese"),
        ("ko",    "한국어 — Korean"),
        ("fr",    "Français — French"),
        ("de",    "Deutsch — German"),
        ("es",    "Español — Spanish"),
        ("pt",    "Português — Portuguese"),
        ("ru",    "Русский — Russian"),
        ("it",    "Italiano — Italian"),
        ("th",    "ภาษาไทย — Thai"),
        ("id",    "Bahasa Indonesia — Indonesian"),
        ("ar",    "العربية — Arabic"),
        ("hi",    "हिन्दी — Hindi"),
    ];

    public static string T(string lang, string key)
    {
        bool vi = lang.Equals("vi", StringComparison.OrdinalIgnoreCase);
        return key switch
        {
            "InstallTitle"   => vi ? "Cài đặt WinZ v2.1.0" : "WinZ v2.1.0 Setup",
            "InstallSub"     => vi ? "Lõi mã nguồn mở 7-Zip • 60 Biểu tượng • Menu chuột phải 0ms • 16 Ngôn ngữ" : "Open-source 7-Zip Core • 60 Format Icons • 0ms Context Menu • 16 Languages",
            "LangLabel"      => vi ? "Ngôn ngữ cài đặt & ứng dụng:" : "Setup & App Language:",
            "DirLabel"       => vi ? "Thư mục cài đặt:" : "Destination folder:",
            "Browse"         => vi ? "Duyệt..." : "Browse...",
            "OptionsGroup"   => vi ? "Tùy chọn tích hợp Windows" : "Windows Integration Options",
            "ChkIcons"       => vi ? "Đặt lại 60 biểu tượng & liên kết tệp nén (.zip, .rar, .7z, .iso, .wim...)" : "Reset 60 archive & disk image icons (.zip, .rar, .7z, .iso, .wim...)",
            "ChkWin10"       => vi ? "Thêm trình đơn chuột phải hợp nhất 'WinZ ►' (Giải nén & Nén)" : "Add unified 'WinZ ►' right-click context menu (Extract & Compress)",
            "ChkWin11"       => vi ? "Windows 11: Hiển thị trực tiếp trình đơn đầy đủ ngay khi nhấp phải" : "Windows 11: Show full classic context menu directly on right-click",
            "ChkShortcuts"   => vi ? "Tạo lối tắt trên Màn hình chính và Trình đơn Bắt đầu" : "Create Desktop and Start Menu shortcuts",
            "ChkLaunch"      => vi ? "Mở WinZ ngay sau khi cài đặt hoàn tất" : "Launch WinZ after installation completes",
            "StatusReady"    => vi ? "Sẵn sàng cài đặt WinZ v2.1.0." : "Ready to install WinZ v2.1.0.",
            "StatusExtract"  => vi ? "Đang giải nén chương trình, lõi 7-Zip và 60 biểu tượng..." : "Extracting WinZ application, 7-Zip engine and 60 icons...",
            "StatusReg"      => vi ? "Đang đăng ký trình đơn chuột phải và đặt lại biểu tượng..." : "Registering context menu and resetting archive icons...",
            "StatusShortcut" => vi ? "Đang tạo lối tắt và đăng ký trình gỡ cài đặt..." : "Creating shortcuts and registering uninstaller...",
            "StatusDone"     => vi ? "Cài đặt WinZ hoàn tất!" : "WinZ installation completed!",
            "BtnInstall"     => vi ? "Cài đặt ngay" : "Install",
            "BtnCancel"      => vi ? "Hủy bỏ" : "Cancel",
            "MsgInstallOk"   => vi ? "Cài đặt WinZ v2.1.0 thành công!\n\n• 60 biểu tượng tệp nén & ảnh đĩa đã được cập nhật.\n• Trình đơn chuột phải WinZ đã sẵn sàng." : "WinZ v2.1.0 has been installed successfully!\n\n• 60 archive & disk image icons have been registered.\n• Unified WinZ right-click context menu is ready.",

            // Uninstall strings
            "UninstTitle"    => vi ? "Gỡ cài đặt WinZ v2.1.0" : "Uninstall WinZ v2.1.0",
            "UninstSub"      => vi ? "Gỡ bỏ hoàn toàn WinZ, liên kết tệp nén và trình đơn chuột phải" : "Completely remove WinZ, file associations, and context menus",
            "UninstConfirm"  => vi ? "Nhấn 'Gỡ cài đặt' để xóa sạch WinZ khỏi máy tính và khôi phục biểu tượng mặc định của Windows." : "Click 'Uninstall' to cleanly remove WinZ from your PC and restore default Windows archive icons.",
            "ChkKeepCfg"     => vi ? "Xóa luôn tệp cấu hình người dùng (%APPDATA%\\WinZ)" : "Also remove user settings (%APPDATA%\\WinZ)",
            "BtnUninstall"   => vi ? "Gỡ cài đặt" : "Uninstall",
            "UninstReady"    => vi ? "Sẵn sàng gỡ cài đặt WinZ." : "Ready to uninstall WinZ.",
            "UninstRunning"  => vi ? "Đang gỡ liên kết định dạng, lối tắt và tệp chương trình..." : "Removing file associations, shortcuts, and program files...",
            "UninstDone"     => vi ? "Đã gỡ cài đặt WinZ hoàn toàn khỏi máy tính!" : "WinZ has been completely uninstalled!",
            _ => key
        };
    }
}

internal sealed class SetupForm : Form
{
    private readonly Label _lblSub;
    private readonly Label _lblLang;
    private readonly ComboBox _cmbLang;
    private readonly Label _lblDir;
    private readonly TextBox _txtInstallDir;
    private readonly Button _btnBrowse;
    private readonly GroupBox _grpOpt;
    private readonly CheckBox _chkResetIcons;
    private readonly CheckBox _chkWin10Menu;
    private readonly CheckBox _chkWin11Direct;
    private readonly CheckBox _chkShortcuts;
    private readonly CheckBox _chkLaunchAfter;
    private readonly ProgressBar _progress;
    private readonly Label _lblStatus;
    private readonly Button _btnInstall;
    private readonly Button _btnCancel;

    private string CurrentLang => SetupStrings.Languages[Math.Clamp(_cmbLang.SelectedIndex, 0, SetupStrings.Languages.Length - 1)].Code;

    public SetupForm()
    {
        Size = new Size(570, 475);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9f);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        var banner = new Panel { Dock = DockStyle.Top, Height = 76, BackColor = Color.FromArgb(24, 58, 118) };
        var lblTitle = new Label { Text = "WinZ v2.1.0", ForeColor = Color.White, Font = new Font("Segoe UI", 16f, FontStyle.Bold), Location = new Point(20, 12), AutoSize = true };
        _lblSub = new Label { ForeColor = Color.FromArgb(212, 228, 255), Font = new Font("Segoe UI", 9f), Location = new Point(22, 46), AutoSize = true };
        banner.Controls.AddRange([lblTitle, _lblSub]);

        _lblLang = new Label { Location = new Point(20, 94), AutoSize = true };
        _cmbLang = new ComboBox { Location = new Point(215, 90), Size = new Size(319, 24), DropDownStyle = ComboBoxStyle.DropDownList };
        foreach (var (_, label) in SetupStrings.Languages) _cmbLang.Items.Add(label);
        _cmbLang.SelectedIndex = 0; // Default: English!
        _cmbLang.SelectedIndexChanged += (_, _) => ApplyLanguage();

        _lblDir = new Label { Location = new Point(20, 130), AutoSize = true };
        _txtInstallDir = new TextBox
        {
            Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "WinZ"),
            Location = new Point(20, 152), Size = new Size(428, 24)
        };
        _btnBrowse = new Button { Location = new Point(454, 151), Size = new Size(80, 26) };
        _btnBrowse.Click += (_, _) =>
        {
            using var fbd = new FolderBrowserDialog { SelectedPath = _txtInstallDir.Text };
            if (fbd.ShowDialog(this) == DialogResult.OK) _txtInstallDir.Text = fbd.SelectedPath;
        };

        _grpOpt = new GroupBox { Location = new Point(20, 188), Size = new Size(514, 156) };
        _chkResetIcons = new CheckBox { Location = new Point(14, 24), Size = new Size(490, 22), Checked = true };
        _chkWin10Menu = new CheckBox { Location = new Point(14, 50), Size = new Size(490, 22), Checked = true };
        _chkWin11Direct = new CheckBox { Location = new Point(14, 76), Size = new Size(490, 22), Checked = false };
        _chkShortcuts = new CheckBox { Location = new Point(14, 102), Size = new Size(490, 22), Checked = true };
        _chkLaunchAfter = new CheckBox { Location = new Point(14, 128), Size = new Size(490, 22), Checked = true };
        _grpOpt.Controls.AddRange([_chkResetIcons, _chkWin10Menu, _chkWin11Direct, _chkShortcuts, _chkLaunchAfter]);

        _lblStatus = new Label { Location = new Point(20, 354), Size = new Size(514, 20) };
        _progress = new ProgressBar { Location = new Point(20, 376), Size = new Size(514, 18), Minimum = 0, Maximum = 100 };

        _btnInstall = new Button { Location = new Point(304, 402), Size = new Size(134, 30), Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
        _btnInstall.Click += async (_, _) => await RunInstallAsync();

        _btnCancel = new Button { Location = new Point(446, 402), Size = new Size(88, 30), DialogResult = DialogResult.Cancel };
        _btnCancel.Click += (_, _) => Close();

        Controls.AddRange([banner, _lblLang, _cmbLang, _lblDir, _txtInstallDir, _btnBrowse, _grpOpt, _lblStatus, _progress, _btnInstall, _btnCancel]);
        ApplyLanguage();
    }

    private void ApplyLanguage()
    {
        string l = CurrentLang;
        Text = SetupStrings.T(l, "InstallTitle");
        _lblSub.Text = SetupStrings.T(l, "InstallSub");
        _lblLang.Text = SetupStrings.T(l, "LangLabel");
        _lblDir.Text = SetupStrings.T(l, "DirLabel");
        _btnBrowse.Text = SetupStrings.T(l, "Browse");
        _grpOpt.Text = SetupStrings.T(l, "OptionsGroup");
        _chkResetIcons.Text = SetupStrings.T(l, "ChkIcons");
        _chkWin10Menu.Text = SetupStrings.T(l, "ChkWin10");
        _chkWin11Direct.Text = SetupStrings.T(l, "ChkWin11");
        _chkShortcuts.Text = SetupStrings.T(l, "ChkShortcuts");
        _chkLaunchAfter.Text = SetupStrings.T(l, "ChkLaunch");
        _lblStatus.Text = SetupStrings.T(l, "StatusReady");
        _btnInstall.Text = SetupStrings.T(l, "BtnInstall");
        _btnCancel.Text = SetupStrings.T(l, "BtnCancel");
    }

    private async Task RunInstallAsync()
    {
        string installDir = _txtInstallDir.Text.Trim();
        if (string.IsNullOrWhiteSpace(installDir)) return;

        string lang = CurrentLang;
        _btnInstall.Enabled = false;
        _btnCancel.Enabled = false;
        _cmbLang.Enabled = false;

        try
        {
            // Close running WinZ instances before upgrading
            foreach (var p in Process.GetProcessesByName("WinZ")) { try { p.Kill(); p.WaitForExit(2000); } catch { } }

            _lblStatus.Text = SetupStrings.T(lang, "StatusExtract");
            _progress.Value = 25;

            await Task.Run(() =>
            {
                Directory.CreateDirectory(installDir);
                using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("WinZ.Setup.WinZPayload.zip")
                    ?? throw new InvalidOperationException("Missing embedded WinZPayload.zip.");
                using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
                archive.ExtractToDirectory(installDir, overwriteFiles: true);

                // Copy this setup executable as Uninstall-WinZ.exe for graphical English/Multi-lang uninstallation!
                string selfExe = Environment.ProcessPath ?? Application.ExecutablePath;
                if (File.Exists(selfExe))
                {
                    string uninstExe = Path.Combine(installDir, "Uninstall-WinZ.exe");
                    if (!string.Equals(Path.GetFullPath(selfExe), Path.GetFullPath(uninstExe), StringComparison.OrdinalIgnoreCase))
                        File.Copy(selfExe, uninstExe, overwrite: true);
                }
            });

            _progress.Value = 62;
            string exePath = Path.Combine(installDir, "WinZ.exe");
            string iconPath = Path.Combine(installDir, "Icons", "WinZ.ico");
            string uninstExePath = Path.Combine(installDir, "Uninstall-WinZ.exe");

            if (_chkResetIcons.Checked || _chkWin10Menu.Checked)
            {
                _lblStatus.Text = SetupStrings.T(lang, "StatusReg");
                var args = new List<string> { "--register-icons", "--silent", $"--lang={lang}" };
                if (!_chkWin10Menu.Checked) args.Add("--no-context-menu");
                args.Add(_chkWin11Direct.Checked ? "--win11-classic" : "--win11-modern");

                var psi = new ProcessStartInfo(exePath) { UseShellExecute = false };
                foreach (string a in args) psi.ArgumentList.Add(a);
                using var proc = Process.Start(psi);
                if (proc != null) await proc.WaitForExitAsync();
            }

            _progress.Value = 84;
            _lblStatus.Text = SetupStrings.T(lang, "StatusShortcut");
            if (_chkShortcuts.Checked)
                await Task.Run(() => CreateShortcuts(installDir, exePath, iconPath, uninstExePath));

            RegisterUninstaller(installDir, iconPath, uninstExePath);
            _progress.Value = 100;
            _lblStatus.Text = SetupStrings.T(lang, "StatusDone");

            MessageBox.Show(this, SetupStrings.T(lang, "MsgInstallOk"), "WinZ Setup", MessageBoxButtons.OK, MessageBoxIcon.Information);

            if (_chkLaunchAfter.Checked && File.Exists(exePath))
                Process.Start(new ProcessStartInfo(exePath) { UseShellExecute = true });

            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Installation error:\n{ex.Message}", "WinZ Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _btnInstall.Enabled = true;
            _btnCancel.Enabled = true;
            _cmbLang.Enabled = true;
        }
    }

    private static void CreateShortcuts(string installDir, string exePath, string iconPath, string uninstExePath)
    {
        string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "WinZ.lnk");
        string startDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "WinZ");
        Directory.CreateDirectory(startDir);
        string startLnk = Path.Combine(startDir, "WinZ.lnk");
        string uninstLnk = Path.Combine(startDir, "Uninstall WinZ.lnk");

        string psScript =
            "$ws = New-Object -ComObject WScript.Shell; " +
            $"$s1 = $ws.CreateShortcut('{Esc(desktopLnk)}'); $s1.TargetPath = '{Esc(exePath)}'; $s1.WorkingDirectory = '{Esc(installDir)}'; $s1.IconLocation = '{Esc(iconPath)},0'; $s1.Save(); " +
            $"$s2 = $ws.CreateShortcut('{Esc(startLnk)}'); $s2.TargetPath = '{Esc(exePath)}'; $s2.WorkingDirectory = '{Esc(installDir)}'; $s2.IconLocation = '{Esc(iconPath)},0'; $s2.Save(); " +
            $"$s3 = $ws.CreateShortcut('{Esc(uninstLnk)}'); $s3.TargetPath = '{Esc(uninstExePath)}'; $s3.Arguments = '--uninstall'; $s3.WorkingDirectory = '{Esc(installDir)}'; $s3.IconLocation = '{Esc(iconPath)},0'; $s3.Save();";

        var psi = new ProcessStartInfo("powershell.exe") { UseShellExecute = false, CreateNoWindow = true };
        psi.ArgumentList.Add("-NoProfile");
        psi.ArgumentList.Add("-Command");
        psi.ArgumentList.Add(psScript);
        using var p = Process.Start(psi);
        p?.WaitForExit(10000);
    }

    private static string Esc(string s) => s.Replace("'", "''");

    private static void RegisterUninstaller(string installDir, string iconPath, string uninstExePath)
    {
        using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\WinZ");
        key.SetValue("DisplayName", "WinZ");
        key.SetValue("DisplayVersion", "2.1.0");
        key.SetValue("Publisher", "WinZ Open Source (phuonglam505)");
        key.SetValue("DisplayIcon", iconPath);
        key.SetValue("InstallLocation", installDir);
        key.SetValue("UninstallString", $"\"{uninstExePath}\" --uninstall");
        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
    }
}

internal sealed class UninstallForm : Form
{
    private readonly Label _lblSub;
    private readonly Label _lblLang;
    private readonly ComboBox _cmbLang;
    private readonly Label _lblConfirm;
    private readonly CheckBox _chkDeleteSettings;
    private readonly Label _lblStatus;
    private readonly ProgressBar _progress;
    private readonly Button _btnUninstall;
    private readonly Button _btnCancel;

    private string CurrentLang => SetupStrings.Languages[Math.Clamp(_cmbLang.SelectedIndex, 0, SetupStrings.Languages.Length - 1)].Code;

    public UninstallForm()
    {
        Size = new Size(520, 320);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9f);
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        var banner = new Panel { Dock = DockStyle.Top, Height = 70, BackColor = Color.FromArgb(148, 36, 46) };
        var lblTitle = new Label { Text = "WinZ v2.1.0", ForeColor = Color.White, Font = new Font("Segoe UI", 15f, FontStyle.Bold), Location = new Point(20, 10), AutoSize = true };
        _lblSub = new Label { ForeColor = Color.FromArgb(255, 224, 226), Font = new Font("Segoe UI", 9f), Location = new Point(22, 42), AutoSize = true };
        banner.Controls.AddRange([lblTitle, _lblSub]);

        _lblLang = new Label { Location = new Point(20, 86), AutoSize = true };
        _cmbLang = new ComboBox { Location = new Point(195, 82), Size = new Size(290, 24), DropDownStyle = ComboBoxStyle.DropDownList };
        foreach (var (_, label) in SetupStrings.Languages) _cmbLang.Items.Add(label);
        _cmbLang.SelectedIndex = 0; // Default: English!
        _cmbLang.SelectedIndexChanged += (_, _) => ApplyLanguage();

        _lblConfirm = new Label { Location = new Point(20, 118), Size = new Size(465, 38) };
        _chkDeleteSettings = new CheckBox { Location = new Point(20, 162), Size = new Size(465, 24), Checked = false };

        _lblStatus = new Label { Location = new Point(20, 196), Size = new Size(465, 20) };
        _progress = new ProgressBar { Location = new Point(20, 218), Size = new Size(465, 16), Minimum = 0, Maximum = 100 };

        _btnUninstall = new Button { Location = new Point(268, 244), Size = new Size(124, 30), Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
        _btnUninstall.Click += async (_, _) => await RunUninstallAsync();

        _btnCancel = new Button { Location = new Point(398, 244), Size = new Size(88, 30), DialogResult = DialogResult.Cancel };
        _btnCancel.Click += (_, _) => Close();

        Controls.AddRange([banner, _lblLang, _cmbLang, _lblConfirm, _chkDeleteSettings, _lblStatus, _progress, _btnUninstall, _btnCancel]);
        ApplyLanguage();
    }

    private void ApplyLanguage()
    {
        string l = CurrentLang;
        Text = SetupStrings.T(l, "UninstTitle");
        _lblSub.Text = SetupStrings.T(l, "UninstSub");
        _lblLang.Text = SetupStrings.T(l, "LangLabel");
        _lblConfirm.Text = SetupStrings.T(l, "UninstConfirm");
        _chkDeleteSettings.Text = SetupStrings.T(l, "ChkKeepCfg");
        _lblStatus.Text = SetupStrings.T(l, "UninstReady");
        _btnUninstall.Text = SetupStrings.T(l, "BtnUninstall");
        _btnCancel.Text = SetupStrings.T(l, "BtnCancel");
    }

    private async Task RunUninstallAsync()
    {
        string lang = CurrentLang;
        _btnUninstall.Enabled = false;
        _btnCancel.Enabled = false;
        _cmbLang.Enabled = false;
        _lblStatus.Text = SetupStrings.T(lang, "UninstRunning");
        _progress.Value = 25;

        string installDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "WinZ");
        using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\WinZ"))
        {
            if (key?.GetValue("InstallLocation") is string loc && !string.IsNullOrWhiteSpace(loc))
                installDir = loc;
        }

        await Task.Run(() =>
        {
            foreach (var p in Process.GetProcessesByName("WinZ")) { try { p.Kill(); p.WaitForExit(2000); } catch { } }

            string exePath = Path.Combine(installDir, "WinZ.exe");
            if (File.Exists(exePath))
            {
                using var proc = Process.Start(new ProcessStartInfo(exePath, "--unregister-icons") { UseShellExecute = false });
                proc?.WaitForExit(8000);
            }

            try
            {
                string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "WinZ.lnk");
                if (File.Exists(desktopLnk)) File.Delete(desktopLnk);
                string startDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "WinZ");
                if (Directory.Exists(startDir)) Directory.Delete(startDir, recursive: true);
            }
            catch { }

            try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\WinZ", false); } catch { }

            if (_chkDeleteSettings.Checked)
            {
                string cfgDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WinZ");
                try { if (Directory.Exists(cfgDir)) Directory.Delete(cfgDir, recursive: true); } catch { }
            }
        });

        _progress.Value = 100;
        _lblStatus.Text = SetupStrings.T(lang, "UninstDone");
        MessageBox.Show(this, SetupStrings.T(lang, "UninstDone"), "WinZ Uninstall", MessageBoxButtons.OK, MessageBoxIcon.Information);

        // Schedule self-cleanup of install folder after this process exits
        if (Directory.Exists(installDir))
        {
            Process.Start(new ProcessStartInfo("cmd.exe", $"/c timeout /t 2 /nobreak >nul & rmdir /s /q \"{installDir}\"")
            {
                WindowStyle = ProcessWindowStyle.Hidden,
                CreateNoWindow = true
            });
        }

        Close();
    }
}
