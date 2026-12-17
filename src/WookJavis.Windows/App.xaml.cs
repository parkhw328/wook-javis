using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace WookJavis.Windows;

public partial class App : Application
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);

    internal static void StyleCaption(Window window)
    {
        if (SystemParameters.HighContrast || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) return;
        // Retain native Windows 11 caption controls, with the app's background.
        var handle = new WindowInteropHelper(window).Handle;
        int dark = 1;
        var color = ((SolidColorBrush)window.Background).Color;
        int caption = color.R | color.G << 8 | color.B << 16;
        DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int));
        DwmSetWindowAttribute(handle, 35, ref caption, sizeof(int));
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        // Native agent launches use the same local-only session as the optional Node helper.
        if (e.Args is ["--request", _])
            foreach (var name in new[] { "OPENAI_API_KEY", "ANTHROPIC_API_KEY", "WOOK_API_KEY" })
                Environment.SetEnvironmentVariable(name, null);
        base.OnStartup(e);
    }
}
