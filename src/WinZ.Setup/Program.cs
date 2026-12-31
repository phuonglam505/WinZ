using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using Microsoft.Win32;

namespace WinZ.Setup;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new SetupForm());
    }
}

internal sealed class SetupForm : Form
{
    private readonly ComboBox _cmbLang;
    private readonly TextBox _txtInstallDir;
    private readonly CheckBox _chkResetIcons;
    private readonly CheckBox _chkWin10Menu;
    private readonly CheckBox _chkWin11Direct;
    private readonly CheckBox _chkShortcuts;
    private readonly CheckBox _chkLaunchAfter;
    private readonly ProgressBar _progress;
    private readonly Label _lblStatus;
    private readonly Button _btnInstall;
    private readonly Button _btnCancel;

    private static readonly (string Code, string Label)[] Languages =
    [
        ("vi",    "Tiếng Việt (Vietnamese)"),
        ("en",    "English"),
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

    public SetupForm()
    {
        Text = "Cài đặt WinZ Archiver v1.0.0";
        Size = new Size(560, 470);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9f);

        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        // Top Banner
        var banner = new Panel
        {
            Dock = DockStyle.Top,
            Height = 76,
            BackColor = Color.FromArgb(24, 58, 118)
        };
        var lblTitle = new Label
        {
            Text = "WinZ Archiver v1.0.0",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 16f, FontStyle.Bold),
            Location = new Point(20, 12),
            AutoSize = true
        };
        var lblSub = new Label
        {
            Text = "Lõi mã nguồn mở 7-Zip • Giao diện WinRAR • 22 Icon định dạng • 16 Ngôn ngữ",
            ForeColor = Color.FromArgb(212, 228, 255),
            Font = new Font("Segoe UI", 9f),
            Location = new Point(22, 46),
            AutoSize = true
        };
        banner.Controls.AddRange([lblTitle, lblSub]);

        // Language
        var lblLang = new Label { Text = "Ngôn ngữ giao diện (Language):", Location = new Point(20, 94), AutoSize = true };
        _cmbLang = new ComboBox
        {
            Location = new Point(210, 90),
            Size = new Size(314, 24),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        foreach (var (_, label) in Languages) _cmbLang.Items.Add(label);
        _cmbLang.SelectedIndex = 0;

        // Install Dir
        var lblDir = new Label { Text = "Thư mục cài đặt:", Location = new Point(20, 130), AutoSize = true };
        _txtInstallDir = new TextBox
        {
            Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "WinZ"),
            Location = new Point(20, 152),
            Size = new Size(422, 24)
        };
        var btnBrowse = new Button { Text = "Duyệt...", Location = new Point(448, 151), Size = new Size(76, 26) };
        btnBrowse.Click += (_, _) =>
        {
            using var fbd = new FolderBrowserDialog { SelectedPath = _txtInstallDir.Text };
            if (fbd.ShowDialog(this) == DialogResult.OK) _txtInstallDir.Text = fbd.SelectedPath;
        };

        // Options Group
        var grpOpt = new GroupBox
        {
            Text = "Tùy chọn tích hợp Windows",
            Location = new Point(20, 188),
            Size = new Size(504, 156)
        };

        _chkResetIcons = new CheckBox
        {
            Text = "Đặt lại Icon & liên kết toàn bộ định dạng nén (.zip, .rar, .7z, .tar, .iso, .gz...)",
            Location = new Point(14, 24),
            Size = new Size(480, 22),
            Checked = true
        };
        _chkWin10Menu = new CheckBox
        {
            Text = "Tích hợp menu chuột phải truyền thống Windows 10 (gộp gọn WinZ ►)",
            Location = new Point(14, 50),
            Size = new Size(480, 22),
            Checked = true
        };
        _chkWin11Direct = new CheckBox
        {
            Text = "Windows 11: Bật menu chuột phải đầy đủ trực tiếp (không cần 'Show more options')",
            Location = new Point(14, 76),
            Size = new Size(480, 22),
            Checked = false
        };
        _chkShortcuts = new CheckBox
        {
            Text = "Tạo biểu tượng trên Desktop và Start Menu",
            Location = new Point(14, 102),
            Size = new Size(480, 22),
            Checked = true
        };
        _chkLaunchAfter = new CheckBox
        {
            Text = "Mở WinZ ngay sau khi cài đặt hoàn tất",
            Location = new Point(14, 128),
            Size = new Size(480, 22),
            Checked = true
        };
        grpOpt.Controls.AddRange([_chkResetIcons, _chkWin10Menu, _chkWin11Direct, _chkShortcuts, _chkLaunchAfter]);

        // Progress & Status
        _lblStatus = new Label { Text = "Sẵn sàng cài đặt WinZ.", Location = new Point(20, 354), Size = new Size(504, 20) };
        _progress = new ProgressBar { Location = new Point(20, 376), Size = new Size(504, 18), Minimum = 0, Maximum = 100 };

        // Buttons
        _btnInstall = new Button
        {
            Text = "Cài đặt ngay (Install)",
            Location = new Point(290, 400),
            Size = new Size(140, 30),
            Font = new Font("Segoe UI", 9f, FontStyle.Bold)
        };
        _btnInstall.Click += async (_, _) => await RunInstallAsync();

        _btnCancel = new Button
        {
            Text = "Hủy bỏ",
            Location = new Point(438, 400),
            Size = new Size(86, 30),
            DialogResult = DialogResult.Cancel
        };
        _btnCancel.Click += (_, _) => Close();

        Controls.AddRange([banner, lblLang, _cmbLang, lblDir, _txtInstallDir, btnBrowse, grpOpt, _lblStatus, _progress, _btnInstall, _btnCancel]);
    }

    private async Task RunInstallAsync()
    {
        string installDir = _txtInstallDir.Text.Trim();
        if (string.IsNullOrWhiteSpace(installDir)) return;

        _btnInstall.Enabled = false;
        _btnCancel.Enabled = false;

        try
        {
            string langCode = Languages[Math.Clamp(_cmbLang.SelectedIndex, 0, Languages.Length - 1)].Code;
            bool resetIcons = _chkResetIcons.Checked;
            bool win10Menu = _chkWin10Menu.Checked;
            bool win11Direct = _chkWin11Direct.Checked;
            bool shortcuts = _chkShortcuts.Checked;

            _lblStatus.Text = "Đang giải nén tệp chương trình, lõi 7-Zip và 22 bộ Icon...";
            _progress.Value = 20;

            await Task.Run(() =>
            {
                Directory.CreateDirectory(installDir);
                using var stream = Assembly.GetExecutingAssembly()
                    .GetManifestResourceStream("WinZ.Setup.WinZPayload.zip")
                    ?? throw new InvalidOperationException("Không tìm thấy gói dữ liệu WinZPayload.zip bên trong bộ cài.");

                using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
                archive.ExtractToDirectory(installDir, overwriteFiles: true);
            });

            _progress.Value = 60;
            string exePath = Path.Combine(installDir, "WinZ.exe");
            string iconPath = Path.Combine(installDir, "Icons", "WinZ.ico");
            string uninstallBat = Path.Combine(installDir, "Uninstall-WinZ.bat");

            if (resetIcons || win10Menu)
            {
                _lblStatus.Text = "Đang đăng ký liên kết tệp nén, menu chuột phải và đặt lại Icon...";
                var args = new List<string> { "--register-icons", "--silent", $"--lang={langCode}" };
                if (!win10Menu) args.Add("--no-context-menu");
                args.Add(win11Direct ? "--win11-classic" : "--win11-modern");

                var psi = new ProcessStartInfo(exePath) { UseShellExecute = false };
                foreach (string a in args) psi.ArgumentList.Add(a);
                using var proc = Process.Start(psi);
                if (proc != null) await proc.WaitForExitAsync();
            }

            _progress.Value = 82;

            if (shortcuts)
            {
                _lblStatus.Text = "Đang tạo shortcut Desktop & Start Menu...";
                await Task.Run(() => CreateShortcuts(installDir, exePath, iconPath, uninstallBat));
            }

            _lblStatus.Text = "Đang đăng ký WinZ trong Windows Apps & Features...";
            RegisterUninstaller(installDir, iconPath, uninstallBat);
            _progress.Value = 100;
            _lblStatus.Text = "Cài đặt WinZ hoàn tất!";

            MessageBox.Show(
                this,
                "Cài đặt WinZ Archiver thành công!\n\n" +
                "• Các icon tệp nén đã được đặt lại trong Windows Explorer.\n" +
                "• Menu chuột phải WinZ đã sẵn sàng sử dụng.",
                "WinZ Setup",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            if (_chkLaunchAfter.Checked && File.Exists(exePath))
            {
                Process.Start(new ProcessStartInfo(exePath) { UseShellExecute = true });
            }

            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Lỗi cài đặt:\n{ex.Message}", "WinZ Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _btnInstall.Enabled = true;
            _btnCancel.Enabled = true;
        }
    }

    private static void CreateShortcuts(string installDir, string exePath, string iconPath, string uninstallBat)
    {
        string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "WinZ.lnk");
        string startDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "WinZ");
        Directory.CreateDirectory(startDir);
        string startLnk = Path.Combine(startDir, "WinZ.lnk");
        string uninstLnk = Path.Combine(startDir, "Uninstall WinZ.lnk");

        string psScript =
            "$ws = New-Object -ComObject WScript.Shell; " +
            $"$s1 = $ws.CreateShortcut('{EscapePs(desktopLnk)}'); $s1.TargetPath = '{EscapePs(exePath)}'; $s1.WorkingDirectory = '{EscapePs(installDir)}'; $s1.IconLocation = '{EscapePs(iconPath)},0'; $s1.Save(); " +
            $"$s2 = $ws.CreateShortcut('{EscapePs(startLnk)}'); $s2.TargetPath = '{EscapePs(exePath)}'; $s2.WorkingDirectory = '{EscapePs(installDir)}'; $s2.IconLocation = '{EscapePs(iconPath)},0'; $s2.Save(); " +
            $"$s3 = $ws.CreateShortcut('{EscapePs(uninstLnk)}'); $s3.TargetPath = '{EscapePs(uninstallBat)}'; $s3.WorkingDirectory = '{EscapePs(installDir)}'; $s3.IconLocation = '{EscapePs(iconPath)},0'; $s3.Save();";

        var psi = new ProcessStartInfo("powershell.exe")
        {
            UseShellExecute = false,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add("-NoProfile");
        psi.ArgumentList.Add("-Command");
        psi.ArgumentList.Add(psScript);
        using var p = Process.Start(psi);
        p?.WaitForExit(10000);
    }

    private static string EscapePs(string s) => s.Replace("'", "''");

    private static void RegisterUninstaller(string installDir, string iconPath, string uninstallBat)
    {
        using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\WinZ");
        key.SetValue("DisplayName", "WinZ Archiver");
        key.SetValue("DisplayVersion", "1.0.0");
        key.SetValue("Publisher", "WinZ Open Source (phuonglam505)");
        key.SetValue("DisplayIcon", iconPath);
        key.SetValue("InstallLocation", installDir);
        key.SetValue("UninstallString", $"\"{uninstallBat}\"");
        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
    }
}
