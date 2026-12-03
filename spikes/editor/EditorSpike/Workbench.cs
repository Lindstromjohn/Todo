// THROWAWAY SPIKE (ADR-0007), extension: CodeMirror inside an Avalonia "workbench".
// Tests: panes with tabs (one NativeWebView per pane), Avalonia overlay above the web view (airspace),
// app shortcuts while the editor has focus (native menu / Avalonia key / web bridge), drag from list into editor,
// and an embedded todo list block ("%todos" line).
using System.Diagnostics;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace EditorSpike;

public sealed class WorkbenchWindow : Window
{
    readonly FakeTodoStore _store = new();
    readonly Dictionary<string, string> _notes = new();
    readonly List<WbPane> _panes = new();
    readonly Grid _paneGrid = new();
    readonly StackPanel _log = new() { Spacing = 2 };
    readonly Dictionary<string, DateTime> _lastAction = new();
    internal WbPane? Active;

    public WorkbenchWindow()
    {
        Title = "Editor spike: CodeMirror workbench";
        Width = 1500; Height = 950;
        _notes["meeting-notes"] = NoteGenerator.Generate(200_000, _store);
        _notes["standup"] = NoteGenerator.Generate(40_000, _store, seed: 7);
        _notes["planning"] = "# Planning\n\nThe line below renders a live list of this note's todos:\n\n%todos\n\n" +
                             "- %todo draft the budget\n- %todo book the venue\n\nToggle a todo in the list or on its chip.\n";
        _notes["scratch"] = NoteGenerator.NoteB();

        // left: note list (double-click opens in active pane; drag inserts a [[link]])
        var list = new StackPanel { Margin = new Thickness(8), Spacing = 4 };
        list.Children.Add(new TextBlock { Text = "Notes (double-click to open, drag into editor)", FontWeight = FontWeight.SemiBold });
        foreach (var id in _notes.Keys) list.Children.Add(NoteItem(id));

        // toolbar
        var addPane = new Button { Content = "Add pane" };
        addPane.Click += (_, _) => AddPane();
        var overlay = new Button { Content = "Show overlay over editor" };
        overlay.Click += (_, _) => Active?.Toast("Avalonia overlay: can you see this ON TOP of the text?");
        var mem = new Button { Content = "Measure memory" };
        mem.Click += (_, _) => Log($"Memory: app {Spike.WorkingSetMb():F0} MB, WebKit content processes {WebContentMb():F0} MB ({_panes.Count} pane(s))");
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(8, 4), Children = { addPane, overlay, mem } };

        var logBox = new ScrollViewer { Height = 150, Content = _log, Margin = new Thickness(8) };
        var root = new DockPanel();
        DockPanel.SetDock(bar, Dock.Top); root.Children.Add(bar);
        DockPanel.SetDock(logBox, Dock.Bottom); root.Children.Add(logBox);
        var left = new Border { Width = 260, BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(0, 0, 1, 0), Child = list };
        DockPanel.SetDock(left, Dock.Left); root.Children.Add(left);
        root.Children.Add(_paneGrid);
        Content = root;

        // shortcuts, path 1: native menu (macOS menu bar)
        var menu = new NativeMenu();
        foreach (var (name, gesture) in new[] { ("close-tab", "Meta+W"), ("next-tab", "Ctrl+Tab"), ("quick-open", "Meta+P") })
        {
            var item = new NativeMenuItem { Header = name, Gesture = KeyGesture.Parse(gesture) };
            item.Click += (_, _) => Shortcut(name, "native-menu");
            menu.Items.Add(item);
        }
        var top = new NativeMenu(); top.Items.Add(new NativeMenuItem { Header = "Workbench", Menu = menu });
        NativeMenu.SetMenu(this, top);
        // path 2: Avalonia key events at window level
        AddHandler(KeyDownEvent, (_, e) =>
        {
            var name = e.Key == Key.W && e.KeyModifiers == KeyModifiers.Meta ? "close-tab"
                : e.Key == Key.Tab && e.KeyModifiers.HasFlag(KeyModifiers.Control) ? "next-tab"
                : e.Key == Key.P && e.KeyModifiers == KeyModifiers.Meta ? "quick-open" : null;
            if (name != null) Shortcut(name, "avalonia-key");
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
        // path 3: the web bridge (WbPane forwards "shortcut" messages)

        var p = AddPane();
        p.WhenReady(() => { p.Open("meeting-notes"); p.Open("planning"); });
        Log("Try: Cmd+W, Ctrl+Tab, Cmd+P with the cursor IN the editor, then with focus on the note list. Each arrival is logged with its path.");
    }

    Control NoteItem(string id)
    {
        var b = new Border { Padding = new Thickness(6, 3), Background = Brushes.Transparent, Child = new TextBlock { Text = id } };
        PointerPressedEventArgs? pressed = null;
        b.PointerPressed += (_, e) => { pressed = e; if (e.ClickCount == 2) Active?.Open(id); };
        b.PointerReleased += (_, _) => pressed = null;
        b.PointerMoved += async (_, e) =>
        {
            if (pressed is null || !e.GetCurrentPoint(b).Properties.IsLeftButtonPressed) return;
            var p0 = pressed.GetPosition(b); var p1 = e.GetPosition(b);
            if (Math.Abs(p1.X - p0.X) + Math.Abs(p1.Y - p0.Y) < 6) return;
            var args = pressed; pressed = null;
            var dt = new DataTransfer(); dt.Add(DataTransferItem.CreateText($"[[{id}]]"));
            var result = await DragDrop.DoDragDropAsync(args, dt, DragDropEffects.Copy);
            Log($"Drag of '{id}' finished: {result}");
        };
        return b;
    }

    WbPane AddPane()
    {
        var before = WebContentMb();
        var sw = Stopwatch.StartNew();
        var pane = new WbPane(this, _store, _notes, _panes.Count + 1);
        _paneGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        Grid.SetColumn(pane, _panes.Count);
        _paneGrid.Children.Add(pane);
        _panes.Add(pane);
        Active = pane;
        pane.WhenReady(() => Dispatcher.UIThread.Post(async () =>
        {
            await Task.Delay(1500); // let WebKit settle before sampling memory
            Log($"Pane {pane.Number} ready in {sw.ElapsedMilliseconds - 1500} ms; WebKit content memory {before:F0} → {WebContentMb():F0} MB");
        }));
        return pane;
    }

    internal void Shortcut(string name, string path)
    {
        Log($"{name} arrived via {path}");
        if (_lastAction.TryGetValue(name, out var t) && (DateTime.Now - t).TotalMilliseconds < 200) return; // de-dupe paths
        _lastAction[name] = DateTime.Now;
        switch (name)
        {
            case "close-tab": Active?.CloseCurrent(); break;
            case "next-tab": Active?.NextTab(); break;
            case "quick-open": Active?.Toast("Quick open (stub) — opened by Cmd+P"); break;
        }
    }

    internal void Log(string s)
    {
        Console.WriteLine($"LOG {DateTime.Now:HH:mm:ss.fff}  {s}");
        Dispatcher.UIThread.Post(() =>
            _log.Children.Insert(0, new TextBlock { Text = $"{DateTime.Now:HH:mm:ss.fff}  {s}", FontSize = 12 }));
    }

    static double WebContentMb()
    {
        var psi = new ProcessStartInfo("ps", "-axo rss=,comm=") { RedirectStandardOutput = true };
        using var p = Process.Start(psi)!;
        var kb = p.StandardOutput.ReadToEnd().Split('\n')
            .Where(l => l.Contains("WebContent"))
            .Sum(l => double.TryParse(l.Trim().Split(' ', 2)[0], out var v) ? v : 0);
        p.WaitForExit();
        return kb / 1024;
    }
}

internal sealed class WbPane : DockPanel
{
    readonly WorkbenchWindow _w;
    readonly FakeTodoStore _store;
    readonly Dictionary<string, string> _notes;
    readonly NativeWebView _web = new();
    readonly StackPanel _tabs = new() { Orientation = Orientation.Horizontal, Spacing = 2, Margin = new Thickness(4) };
    readonly Border _toast;
    readonly List<string> _open = new();
    readonly List<Action> _onReady = new();
    readonly HashSet<string> _sent = new();
    string? _current;
    bool _ready;
    public int Number { get; }

    public WbPane(WorkbenchWindow w, FakeTodoStore store, Dictionary<string, string> notes, int number)
    {
        _w = w; _store = store; _notes = notes; Number = number;
        _toast = new Border
        {
            IsVisible = false, Background = new SolidColorBrush(Color.Parse("#E0212121")), CornerRadius = new CornerRadius(8),
            Padding = new Thickness(14, 10), Margin = new Thickness(24), HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Child = new TextBlock { Foreground = Brushes.White, FontSize = 14 },
        };
        var body = new Grid { Children = { _web, _toast } }; // toast is drawn after (= above) the web view
        var head = new Border { Background = new SolidColorBrush(Color.Parse("#f3f3f3")), Child = _tabs };
        SetDock(head, Dock.Top);
        Children.Add(head);
        Children.Add(body);
        _web.WebMessageReceived += (_, e) => { var body2 = e.Body ?? "{}"; Dispatcher.UIThread.Post(() => _ = OnMessage(body2)); };
        _web.AttachedToVisualTree += (_, _) =>
            _web.Navigate(new Uri(Path.Combine(AppContext.BaseDirectory, "web", "dist", "index.html")));
        // Experiment (Linux): accept drops at the Avalonia level, because on X11 an Avalonia drag never
        // reaches the embedded WebKitGTK view. The text is handed to the editor over the bridge.
        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DragOverEvent, (_, e) => { e.DragEffects = DragDropEffects.Copy; e.Handled = true; });
        AddHandler(DragDrop.DropEvent, (_, e) => { e.Handled = true; OnAvaloniaDrop(e.DataTransfer.TryGetText()); });
    }

    void OnAvaloniaDrop(string? text)
    {
        var m = System.Text.RegularExpressions.Regex.Match((text ?? "").Trim(), @"^\[\[(.+)\]\]$");
        _w.Log($"Avalonia drop on pane {Number}: '{text}' (editor open: {_current is not null})");
        if (!m.Success) return;
        if (_current is null) { if (_notes.ContainsKey(m.Groups[1].Value)) Open(m.Groups[1].Value); }
        else _ = _web.InvokeScript($"spike.wbInsert({J(text!.Trim())})");
    }

    public void WhenReady(Action a) { if (_ready) a(); else _onReady.Add(a); }

    public void Open(string id)
    {
        _w.Active = this;
        if (!_open.Contains(id)) _open.Add(id);
        if (_sent.Add(id)) _ = _web.InvokeScript($"spike.wbOpen({J(id)},{J(_notes[id])})");
        else _ = _web.InvokeScript($"spike.wbShow({J(id)})");
        _current = id;
        RenderTabs();
    }

    public void CloseCurrent()
    {
        if (_current is null) return;
        var i = _open.IndexOf(_current);
        _ = SaveAndClose(_current);
        _open.Remove(_current);
        _current = _open.Count == 0 ? null : _open[Math.Min(i, _open.Count - 1)];
        if (_current != null) _ = _web.InvokeScript($"spike.wbShow({J(_current)})");
        RenderTabs();
    }

    async Task SaveAndClose(string id)
    {
        var text = await _web.InvokeScript($"spike.wbText({J(id)})");
        if (!string.IsNullOrEmpty(text) && text != "null")
        {
            try { _notes[id] = JsonSerializer.Deserialize<string>(text) ?? _notes[id]; } catch (JsonException) { /* engine may return raw string */ }
        }
        await _web.InvokeScript($"spike.wbClose({J(id)})");
        _sent.Remove(id);
    }

    public void NextTab()
    {
        if (_open.Count < 2 || _current is null) return;
        _current = _open[(_open.IndexOf(_current) + 1) % _open.Count];
        _ = _web.InvokeScript($"spike.wbShow({J(_current)})");
        RenderTabs();
    }

    public void Toast(string text)
    {
        ((TextBlock)_toast.Child!).Text = text;
        _toast.IsVisible = true;
        DispatcherTimer.RunOnce(() => _toast.IsVisible = false, TimeSpan.FromSeconds(3));
    }

    void RenderTabs()
    {
        _tabs.Children.Clear();
        foreach (var id in _open)
        {
            var t = new ToggleButton { Content = id, IsChecked = id == _current, Padding = new Thickness(10, 2) };
            t.Click += (_, _) => Open(id);
            _tabs.Children.Add(t);
        }
        _tabs.Children.Add(new TextBlock { Text = $"  pane {Number}", Foreground = Brushes.Gray, VerticalAlignment = VerticalAlignment.Center });
    }

    async Task OnMessage(string body)
    {
        using var j = JsonDocument.Parse(body);
        var r = j.RootElement;
        switch (r.GetProperty("type").GetString())
        {
            case "loaded":
                var res = await _web.InvokeScript("spike.wbInit(), 'ok'");
                Console.WriteLine($"wbInit -> {res}");
                break;
            case "ready":
                _ready = true;
                foreach (var a in _onReady) a();
                _onReady.Clear();
                break;
            case "anchors": await Push(r.GetProperty("seq").GetInt32(), r.GetProperty("anchors").EnumerateArray().Select(a => a.GetString()!).Distinct()); break;
            case "toggle": var t = r.GetProperty("anchor").GetString()!; _store.Toggle(t); await Push(0, [t]); break;
            case "create": var c = r.GetProperty("anchor").GetString()!; _store.Create(c, r.GetProperty("title").GetString()!); await Push(0, [c]); break;
            case "relink": await Push(0, [r.GetProperty("anchor").GetString()!]); break;
            case "focus": if (_w.Active != this) { _w.Active = this; _w.Log($"Active pane: {Number} (via bridge focus)"); } break;
            case "drop-open": var d = r.GetProperty("id").GetString()!; _w.Log($"Drop on empty pane {Number}: opening {d}"); if (_notes.ContainsKey(d)) Open(d); break;
            case "shortcut": _w.Active = this; _w.Shortcut(r.GetProperty("name").GetString()!, "web-bridge"); break;
        }
    }

    Task Push(int seq, IEnumerable<string> anchors)
    {
        var statuses = anchors.ToDictionary(a => a, a =>
        {
            var st = _store.Get(a);
            return st is null ? (object)new { missing = true } : new { done = st.Done, titleDiffers = st.Title != st.LineTitle };
        });
        return _web.InvokeScript($"spike.applyStatuses({seq},{JsonSerializer.Serialize(statuses)})");
    }

    static string J(string s) => JsonSerializer.Serialize(s);
}
