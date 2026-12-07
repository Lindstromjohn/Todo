using Avalonia;

namespace TodoApp.Desktop;

internal static class Program
{
    // Avalonia needs a single-threaded apartment on Windows for clipboard, drag and drop and dialogs.
    [STAThread]
    public static void Main(string[] args)
    {
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Kept separate from Main because Avalonia's design-time tools call it by name.
    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();
    }
}
