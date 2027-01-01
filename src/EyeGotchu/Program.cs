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
            desktop.MainWindow = new WidgetWindow(new Storage(Program.Folder(desktop.Args ?? [])), TimeProvider.System, Program.Fast(desktop.Args ?? []) ? 1 : 60);
        }
        base.OnFrameworkInitializationCompleted();
    }
}

static class Program
{
    /// <summary>--fast: a minute lasts one second, with its own data, for trying it out.</summary>
    public static bool Fast(string[] args) => args.Contains("--fast");
    public static string Folder(string[] args) => Path.Combine(Data, Fast(args) ? "EyeGotchu-fast" : "EyeGotchu");
    static string Data => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

    [STAThread]
    static void Main(string[] args)
    {
        if (!Fast(args)) { Autostart.MoveIn(); Storage.MoveIn(Path.Combine(Data, "LookAway"), Folder(args)); }
        // One widget is enough.
        using var one = OneWindow.Open(Folder(args));
        if (one is not null) AppBuilder.Configure<App>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);
    }
}
