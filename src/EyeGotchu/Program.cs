using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace EyeGotchu;

public class App : Application
{
    public override void Initialize() { RequestedThemeVariant = ThemeVariant.Dark; Styles.Add(new FluentTheme()); }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // --fast: a minute lasts one second, with its own data, for trying it out.
            var fast = desktop.Args?.Contains("--fast") == true;
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), fast ? "EyeGotchu-fast" : "EyeGotchu");
            if (!fast) Autostart.MoveIn();
            Storage.MoveIn(folder.Replace("EyeGotchu", "LookAway"), folder);
            desktop.MainWindow = new WidgetWindow(new Storage(folder), TimeProvider.System, fast ? 1 : 60);
        }
        base.OnFrameworkInitializationCompleted();
    }
}

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        // One widget is enough. The name is from when it was called Look away, so an old one counts too.
        using var one = new Mutex(true, "itsybit-lookaway" + (args.Contains("--fast") ? "-fast" : ""), out var first);
        if (first) AppBuilder.Configure<App>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);
    }
}
