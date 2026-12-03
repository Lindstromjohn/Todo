// THROWAWAY SPIKE (ADR-0007).
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;

namespace EditorSpike;

public sealed class MainWindow : Window
{
    readonly Options _o;
    readonly IEditorHost _host;
    readonly TextBlock _status = new() { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0) };

    public MainWindow(Options o)
    {
        _o = o;
        Title = $"Editor spike: {(o.Editor == "cm" ? "CodeMirror 6 in NativeWebView" : "AvaloniaEdit")}";
        Width = 1400; Height = 900;
        var store = new FakeTodoStore();
        var docA = NoteGenerator.Generate(200_000, store);
        var docB = NoteGenerator.NoteB();
        _host = o.Editor == "cm" ? new CmHost(store, docA, docB) : new AeHost(store, docA, docB);

        var bench = new Button { Content = "Run typing bench (1000 keys)", Margin = new Thickness(8, 4) };
        bench.Click += async (_, _) => await RunTyping();
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Children = { bench, _status } };
        var dock = new DockPanel();
        DockPanel.SetDock(bar, Dock.Top);
        dock.Children.Add(bar);
        dock.Children.Add(_host.View);
        Content = dock;
        _status.Text = $"Note A: {docA.Length / 1024} KB, {store.Count} todos. Loading…";

        _host.Ready += async loadMs =>
        {
            var startup = Spike.MsSinceProcessStart();
            _status.Text = $"Note A: {docA.Length / 1024} KB, {store.Count} todos. Ready: startup {startup:F0} ms (load {loadMs:F0} ms)";
            Spike.WriteResult(_o, "startup", new { startupMs = startup, loadMs, workingSetMb = Spike.WorkingSetMb(), noteBytes = docA.Length, todos = store.Count });
            if (_o.Bench == "startup") Exit();
            else if (_o.Bench == "typing") { await RunTyping(); Exit(); }
            else if (_o.Bench == "selftest") { Spike.WriteResult(_o, "selftest", await _host.SelfTestAsync()); Exit(); }
        };
    }

    async Task RunTyping()
    {
        _status.Text = "Typing bench running… don't touch the keyboard";
        var r = await _host.BenchTypingAsync(1000);
        var path = Spike.WriteResult(_o, "typing", new { result = r, workingSetMb = Spike.WorkingSetMb() });
        _status.Text = $"Typing bench done: {path}";
    }

    static void Exit() =>
        (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();
}
