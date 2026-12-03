// THROWAWAY SPIKE (ADR-0007). AvaloniaEdit host: hidden anchors as inline chips,
// Markdown styling, %todo commit on leaving the line, paired undo, typing bench.
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.Document;
using AvaloniaEdit.Highlighting;
using AvaloniaEdit.Rendering;

namespace EditorSpike;

public sealed class AeHost : IEditorHost
{
    readonly FakeTodoStore _store;
    readonly TextEditor _a, _b;
    readonly Stopwatch _load = Stopwatch.StartNew();
    readonly RefScanner _scanner = new();
    readonly Dictionary<TextEditor, CommitBehavior> _commits = new();
    readonly Dictionary<TextEditor, HashSet<int>> _refs = new();
    public Control View { get; }
    public event Action<double>? Ready;

    public AeHost(FakeTodoStore store, string docA, string docB)
    {
        _store = store;
        _a = Make(docA);
        _b = Make(docB);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("3*,2*") };
        Grid.SetColumn(_b, 1);
        grid.Children.Add(_a);
        grid.Children.Add(_b);
        View = grid;
        store.Changed += () => { _a.TextArea.TextView.Redraw(); _b.TextArea.TextView.Redraw(); };
        _a.AttachedToVisualTree += async (_, _) =>
        {
            var tl = TopLevel.GetTopLevel(_a)!;
            await Spike.NextFrame(tl);
            _a.TextArea.Focus();
            Ready?.Invoke(_load.Elapsed.TotalMilliseconds);
        };
    }

    TextEditor Make(string text)
    {
        var ed = new TextEditor
        {
            Document = new TextDocument(text),
            WordWrap = true,
            ShowLineNumbers = false,
            FontFamily = new FontFamily(".AppleSystemUIFont, Segoe UI, Ubuntu, sans-serif"),
            FontSize = 14,
            Padding = new Thickness(12),
        };
        ed.SyntaxHighlighting = HighlightingManager.Instance.GetDefinition("MarkDownWithFontSize")
                                ?? HighlightingManager.Instance.GetDefinition("MarkDown");
        var refs = new HashSet<int>();
        ed.TextArea.TextView.ElementGenerators.Add(new AnchorGenerator(_store, refs));
        ed.TextArea.TextView.LineTransformers.Add(new DimAndPendingColorizer());
        _commits[ed] = new CommitBehavior(ed, _store);
        _scanner.Add(ed, refs);
        _refs[ed] = refs;
        return ed;
    }

    public async Task<object> SelfTestAsync()
    {
        var res = new List<object>();
        void Check(string name, bool ok, string info = "") => res.Add(new { name, ok, info });
        static DocumentLine? LineWith(TextEditor ed, string needle) =>
            ed.Document.Lines.FirstOrDefault(l => ed.Document.GetText(l).Contains(needle));
        async Task Settle(int ms = 30) { await Task.Delay(ms); }
        var a = _a; var b = _b; var ca = _commits[a];
        const string newLine = "\n- %todo selftest call supplier";

        a.Document.Insert(a.Document.TextLength, newLine);
        a.CaretOffset = a.Document.TextLength; await Settle();
        a.CaretOffset = 0; await Settle();
        var l = LineWith(a, "%todo selftest");
        var m = l is null ? null : Spike.AnchorRe().Match(a.Document.GetText(l));
        Check("commit appends anchor on leaving line", m?.Success == true, l is null ? "" : a.Document.GetText(l));
        var anchor = m?.Groups[1].Value ?? "";

        Check("undo handled as a pair", ca.Undo()); await Settle();
        Check("undo removes anchor and edit together", LineWith(a, "%todo selftest") is null);
        Check("redo handled as a pair", ca.Redo()); await Settle();
        l = LineWith(a, "%todo selftest");
        Check("redo restores line with same anchor", l is not null && a.Document.GetText(l).EndsWith("^" + anchor));

        ca.Undo(); await Settle();
        a.Document.Insert(a.Document.TextLength, newLine);
        a.CaretOffset = a.Document.TextLength; await Settle();
        a.CaretOffset = 0; await Settle();
        l = LineWith(a, "%todo selftest");
        Check("re-commit after undo reuses anchor", l is not null && a.Document.GetText(l).EndsWith("^" + anchor),
            l is null ? "" : a.Document.GetText(l));

        var text = a.Document.GetText(l!);
        b.Document.Insert(b.Document.TextLength, "\n" + text); _scanner.ScanNow();
        var lb = LineWith(b, "%todo selftest");
        var refsB = _refs[b];
        Check("copy into B shows as reference", lb is not null && refsB.Contains(lb.Offset));

        var la = LineWith(a, "%todo selftest")!;
        a.Document.Remove(la.Offset - 1, la.Length + 1); _scanner.ScanNow();
        lb = LineWith(b, "%todo selftest");
        Check("after cut from A, B is primary (not ref)", lb is not null && !refsB.Contains(lb.Offset));

        // caret cannot stop inside the hidden anchor: move right from just before the chip
        var lineEnd = lb!.EndOffset; b.CaretOffset = lineEnd - Spike.AnchorLen;
        b.TextArea.Focus(); await Settle();
        b.TextArea.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Right, Source = b.TextArea });
        await Settle();
        Check("caret skips hidden anchor (one step right jumps to line end)", b.CaretOffset == lineEnd, $"caret={b.CaretOffset}, lineEnd={lineEnd}");
        return new { results = res };
    }

    public async Task<object> BenchTypingAsync(int n)
    {
        var ed = _a;
        var doc = ed.Document;
        var ln = doc.LineCount / 2;
        while (ln < doc.LineCount && !Spike.ParagraphRe().IsMatch(doc.GetText(doc.GetLineByNumber(ln)))) ln++;
        ed.CaretOffset = doc.GetLineByNumber(ln).EndOffset;
        ed.ScrollToLine(ln);
        ed.TextArea.Focus();
        var tl = TopLevel.GetTopLevel(ed)!;
        await Spike.NextFrame(tl); await Spike.NextFrame(tl);
        var sync = new List<double>(n);
        var frame = new List<double>(n);
        for (var i = 0; i < n; i++)
        {
            var sw = Stopwatch.StartNew();
            ed.TextArea.PerformTextInput(i % 6 == 5 ? " " : "x");
            ed.UpdateLayout();
            var t1 = sw.Elapsed.TotalMilliseconds;
            await Spike.NextFrame(tl);
            sync.Add(t1);
            frame.Add(sw.Elapsed.TotalMilliseconds);
        }
        return new { sync = Spike.Stats(sync), frame = Spike.Stats(frame), renderScaling = tl.RenderScaling };
    }
}

sealed class AnchorGenerator(FakeTodoStore store, HashSet<int> refs) : VisualLineElementGenerator
{
    public override int GetFirstInterestedOffset(int startOffset)
    {
        var doc = CurrentContext.Document;
        var end = CurrentContext.VisualLine.LastDocumentLine.EndOffset;
        for (var line = doc.GetLineByOffset(startOffset); line != null && line.Offset <= end; line = line.NextLine)
        {
            if (line.Length < Spike.AnchorLen) continue;
            var start = line.EndOffset - Spike.AnchorLen;
            if (start >= startOffset && Spike.AnchorRe().IsMatch(doc.GetText(start, Spike.AnchorLen))) return start;
        }
        return -1;
    }

    public override VisualLineElement? ConstructElement(int offset)
    {
        var doc = CurrentContext.Document;
        var m = Spike.AnchorRe().Match(doc.GetText(offset, Spike.AnchorLen));
        if (!m.Success) return null;
        var anchor = m.Groups[1].Value;
        var st = store.Get(anchor);
        var isRef = refs.Contains(doc.GetLineByOffset(offset).Offset);
        var text = st is null ? "todo deleted" : st.Done ? "☑ done" : "☐ open";
        if (st is not null && st.Title != st.LineTitle) text += " · title differs";
        if (isRef) text += " · ref";
        var chip = new Border
        {
            Background = new SolidColorBrush(st?.Done == true ? Color.Parse("#e8f5e9") : Color.Parse("#e3f2fd")),
            BorderBrush = isRef ? Brushes.Gray : null,
            BorderThickness = new Thickness(isRef ? 1 : 0),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(6, 0),
            Margin = new Thickness(6, 0, 0, 0),
            Cursor = new Cursor(StandardCursorType.Hand),
            Child = new TextBlock { Text = text, FontSize = 12 },
        };
        ToolTip.SetTip(chip, "^" + anchor);
        chip.PointerPressed += (_, e) => { store.Toggle(anchor); e.Handled = true; };
        return new InlineObjectElement(Spike.AnchorLen, chip);
    }
}

sealed class DimAndPendingColorizer : DocumentColorizingTransformer
{
    static readonly IBrush Dim = new SolidColorBrush(Color.Parse("#a0a0a0"));
    static readonly IBrush Pending = new SolidColorBrush(Color.Parse("#fff8e1"));
    static readonly System.Text.RegularExpressions.Regex Markers = new(@"^#{1,6} |\*\*|`|(?<![\w])_|_(?![\w])");

    protected override void ColorizeLine(DocumentLine line)
    {
        var text = CurrentContext.Document.GetText(line);
        foreach (System.Text.RegularExpressions.Match m in Markers.Matches(text))
            ChangeLinePart(line.Offset + m.Index, line.Offset + m.Index + m.Length,
                el => el.TextRunProperties.SetForegroundBrush(Dim));
        if (line.Length > 0 && Spike.TodoRe().IsMatch(text) && !Spike.AnchorRe().IsMatch(text))
            ChangeLinePart(line.Offset, line.EndOffset, el => el.BackgroundBrush = Pending);
    }
}

/// <summary>Commit %todo when the caret leaves the line; Cmd/Ctrl+Z undoes anchor + edit together.</summary>
sealed class CommitBehavior
{
    readonly TextEditor _ed;
    readonly FakeTodoStore _store;
    DocumentLine? _last;
    int _internal;
    bool _undoArmed, _redoArmed;
    (string anchor, int lineNo)? _lastCommit, _lastUndone;

    public CommitBehavior(TextEditor ed, FakeTodoStore store)
    {
        _ed = ed; _store = store;
        ed.TextArea.Caret.PositionChanged += (_, _) => OnCaret();
        ed.Document.Changed += (_, _) => { if (_internal == 0) { _undoArmed = false; _redoArmed = false; } };
        ed.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
    }

    void OnCaret()
    {
        var cur = _ed.Document.GetLineByOffset(_ed.CaretOffset);
        var prev = _last;
        _last = cur;
        if (_internal > 0 || prev is null || prev.IsDeleted || prev == cur) return;
        var text = _ed.Document.GetText(prev);
        if (!Spike.TodoRe().IsMatch(text) || Spike.AnchorRe().IsMatch(text)) return;
        Dispatcher.UIThread.Post(() => Commit(prev));
    }

    void Commit(DocumentLine line)
    {
        if (line.IsDeleted) return;
        var text = _ed.Document.GetText(line);
        if (!Spike.TodoRe().IsMatch(text) || Spike.AnchorRe().IsMatch(text)) return;
        string anchor;
        var relink = false;
        if (_lastUndone is { } u && u.lineNo == line.LineNumber) { anchor = u.anchor; relink = true; }
        else anchor = NoteGenerator.NewAnchor(Random.Shared);
        _lastUndone = null;
        _internal++;
        _ed.Document.Insert(line.EndOffset, " ^" + anchor);
        _internal--;
        _undoArmed = true; _redoArmed = false;
        _lastCommit = (anchor, line.LineNumber);
        if (!relink) _store.Create(anchor, Spike.TodoPrefixRe().Replace(text, ""));
    }

    void OnKeyDown(object? sender, KeyEventArgs e)
    {
        var mod = e.KeyModifiers.HasFlag(KeyModifiers.Meta) || e.KeyModifiers.HasFlag(KeyModifiers.Control);
        if (!mod || e.Key != Key.Z && e.Key != Key.Y) return;
        var isRedo = e.Key == Key.Y || e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        if (!isRedo) e.Handled = Undo(); else e.Handled = Redo();
    }

    public bool Undo()
    {
        if (!_undoArmed) return false;
        _internal++; _ed.Undo(); _ed.Undo(); _internal--;
        _lastUndone = _lastCommit;
        _undoArmed = false; _redoArmed = true;
        return true;
    }

    public bool Redo()
    {
        if (!_redoArmed) return false;
        _internal++; _ed.Redo(); _ed.Redo(); _internal--;
        _redoArmed = false; _undoArmed = true; _lastUndone = null;
        return true;
    }
}

/// <summary>Debounced full scan: marks duplicate anchor occurrences (2nd+) as references.</summary>
sealed class RefScanner
{
    readonly DispatcherTimer _t = new() { Interval = TimeSpan.FromMilliseconds(150) };
    readonly List<(TextEditor ed, HashSet<int> refs)> _eds = new();
    public RefScanner() => _t.Tick += (_, _) => { _t.Stop(); ScanNow(); };

    public void Add(TextEditor ed, HashSet<int> refs)
    {
        _eds.Add((ed, refs));
        ed.Document.Changed += (_, _) => { _t.Stop(); _t.Start(); };
    }

    /// <summary>Stand-in for the server's AnchorOccurrence table: first occurrence (A before B) is primary.</summary>
    public void ScanNow()
    {
        var seen = new HashSet<string>();
        foreach (var (ed, refs) in _eds)
        {
            refs.Clear();
            foreach (var line in ed.Document.Lines)
            {
                if (line.Length < Spike.AnchorLen) continue;
                var m = Spike.AnchorRe().Match(ed.Document.GetText(line.EndOffset - Spike.AnchorLen, Spike.AnchorLen));
                if (m.Success && !seen.Add(m.Groups[1].Value)) refs.Add(line.Offset);
            }
            ed.TextArea.TextView.Redraw();
        }
    }
}
