using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Snapfield.App;

/// <summary>
/// Paints the native title bar to match the Aurora header. Windows draws the
/// caption itself, so without this the dark app sits under a white bar.
/// Windows 11 takes exact colors; Windows 10 only offers its dark caption.
/// </summary>
internal static class WindowTheme
{
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE_OLD = 19; // Windows 10 1809–1909
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_BORDER_COLOR = 34;                // Windows 11+
    private const int DWMWA_CAPTION_COLOR = 35;
    private const int DWMWA_TEXT_COLOR = 36;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    /// <summary>Applies the dark caption now, or once the window gets its handle.</summary>
    public static void UseDarkCaption(Window window)
    {
        if (new WindowInteropHelper(window).Handle != IntPtr.Zero) Apply(window);
        else window.SourceInitialized += (_, _) => Apply(window);
    }

    /// <summary>True when Windows accepted the exact caption color (Windows 11).</summary>
    public static bool Apply(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return false;

        var on = 1;
        if (DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref on, sizeof(int)) != 0)
            DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE_OLD, ref on, sizeof(int));

        var caption = Rgb(0x13, 0x13, 0x1C); // header surface — caption and header read as one bar
        var text = Rgb(0x9A, 0x9E, 0xAD);
        var border = Rgb(0x26, 0x28, 0x3A);  // hairline
        var ok = DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref caption, sizeof(int)) == 0;
        DwmSetWindowAttribute(hwnd, DWMWA_TEXT_COLOR, ref text, sizeof(int));
        DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref border, sizeof(int));
        return ok;
    }

    // COLORREF is 0x00BBGGRR.
    private static int Rgb(byte r, byte g, byte b) => r | (g << 8) | (b << 16);
}
