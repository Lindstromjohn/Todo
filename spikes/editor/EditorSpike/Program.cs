// THROWAWAY SPIKE (ADR-0007). Not production code.
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Themes.Fluent;

namespace EditorSpike;

public sealed record Options(string Editor, string Bench, string OutDir)
{
    public static Options Parse(string[] args)
    {
        string Get(string name, string def)
        {
            var i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : def;
        }
        return new Options(Get("--editor", "ae"), Get("--bench", "none"),
            Get("--out", Path.Combine(AppContext.BaseDirectory, "results")));
    }
}

public static class Program
{
    public static Options Opts { get; private set; } = Options.Parse([]);

    [STAThread]
    public static void Main(string[] args)
    {
        Opts = Options.Parse(args);
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();
}

public sealed class App : Application
{
    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        Styles.Add(new StyleInclude(new Uri("avares://EditorSpike/"))
        {
            Source = new Uri("avares://AvaloniaEdit/Themes/Fluent/AvaloniaEdit.xaml"),
        });
        RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Light;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = Program.Opts.Editor == "wb" ? new WorkbenchWindow() : new MainWindow(Program.Opts);
        base.OnFrameworkInitializationCompleted();
    }
}
