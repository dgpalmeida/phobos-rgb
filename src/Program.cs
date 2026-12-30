using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace Phobos;

public class App : Application
{
    static EventWaitHandle? show;
    RegisteredWaitHandle? listener;

    [STAThread]
    public static void Main(string[] args)
    {
        using var signal = new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\PhobosRGB.Show");
        using var instance = new Mutex(true,@"Local\PhobosRGB.Desktop",out bool first);
        if (!first) { signal.Set(); return; }
        show = signal;
        AppBuilder.Configure<App>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);
    }

    public override void Initialize()
    {
        RequestedThemeVariant = ThemeVariant.Dark;
        var theme = new FluentTheme();
        theme.Palettes[ThemeVariant.Dark] = new ColorPaletteResources {
            Accent = Avalonia.Media.Color.Parse("#FF7448")
        };
        Styles.Add(theme);
    }
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = new Studio();
            desktop.MainWindow = window;
            if (OperatingSystem.IsWindows())
            {
                window.AttachTray(desktop.Args?.Contains("--tray") == true);
                if (show != null) listener = ThreadPool.RegisterWaitForSingleObject(show,
                    (_,_) => Dispatcher.UIThread.Post(window.RestoreWindow), null, Timeout.Infinite, false);
                desktop.Exit += (_,_) => listener?.Unregister(null);
            }
        }
        base.OnFrameworkInitializationCompleted();
    }
}
