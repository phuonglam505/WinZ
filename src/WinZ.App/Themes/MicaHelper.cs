using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace WinZ.App.Themes;

public static class MicaHelper
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
    private const int DWMSBT_MAINWINDOW = 2; // Mica

    public static void TryEnableMica(Window window)
    {
        window.SourceInitialized += (_, _) =>
        {
            try
            {
                if (Environment.OSVersion.Version.Build >= 22621)
                {
                    IntPtr hwnd = new WindowInteropHelper(window).Handle;
                    int backdrop = DWMSBT_MAINWINDOW;
                    _ = DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));
                }
            }
            catch { }
        };
    }
}
