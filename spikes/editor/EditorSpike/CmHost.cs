// THROWAWAY SPIKE (ADR-0007). CodeMirror 6 in Avalonia NativeWebView, with a JSON message bridge.
using System.Diagnostics;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Threading;

namespace EditorSpike;

public sealed class CmHost : IEditorHost
{
    readonly FakeTodoStore _store;
    readonly string _docA, _docB;
    readonly NativeWebView _web = new();
    readonly Stopwatch _load = Stopwatch.StartNew();
    TaskCompletionSource<object>? _bench;
    public Control View => _web;
    public event Action<double>? Ready;

    public CmHost(FakeTodoStore store, string docA, string docB)
    {
        _store = store; _docA = docA; _docB = docB;
        _web.WebMessageReceived += (_, e) => { var body = e.Body ?? "{}"; Dispatcher.UIThread.Post(() => _ = OnMessage(body)); };
        _web.AttachedToVisualTree += (_, _) =>
            _web.Navigate(new Uri(Path.Combine(AppContext.BaseDirectory, "web", "dist", "index.html")));
    }

    async Task OnMessage(string body)
    {
        using var j = JsonDocument.Parse(body);
        var root = j.RootElement;
        switch (root.GetProperty("type").GetString())
        {
            case "loaded":
                await _web.InvokeScript($"spike.load({JsonSerializer.Serialize(_docA)},{JsonSerializer.Serialize(_docB)})");
                break;
            case "ready":
                Ready?.Invoke(_load.Elapsed.TotalMilliseconds);
                break;
            case "anchors":
                var anchors = root.GetProperty("anchors").EnumerateArray().Select(a => a.GetString()!).Distinct();
                await Push(root.GetProperty("seq").GetInt32(), anchors);
                break;
            case "toggle":
                var t = root.GetProperty("anchor").GetString()!;
                _store.Toggle(t);
                await Push(0, [t]);
                break;
            case "create":
                var c = root.GetProperty("anchor").GetString()!;
                _store.Create(c, root.GetProperty("title").GetString()!);
                await Push(0, [c]);
                break;
            case "relink":
                await Push(0, [root.GetProperty("anchor").GetString()!]);
                break;
            case "ping":
                await _web.InvokeScript($"spike.pong({root.GetProperty("id").GetInt32()})");
                break;
            case "bench":
                _bench?.TrySetResult(JsonSerializer.Deserialize<object>(body)!);
                break;
        }
    }

    Task Push(int seq, IEnumerable<string> anchors)
    {
        var statuses = anchors.ToDictionary(a => a, a =>
        {
            var st = _store.Get(a);
            return st is null
                ? (object)new { missing = true }
                : new { done = st.Done, titleDiffers = st.Title != st.LineTitle };
        });
        return _web.InvokeScript($"spike.applyStatuses({seq},{JsonSerializer.Serialize(statuses)})");
    }

    public Task<object> SelfTestAsync()
    {
        _bench = new TaskCompletionSource<object>();
        _ = _web.InvokeScript("spike.selfTest()");
        return _bench.Task;
    }

    public Task<object> BenchTypingAsync(int n)
    {
        _bench = new TaskCompletionSource<object>();
        _ = _web.InvokeScript($"spike.benchTyping({n})");
        return _bench.Task;
    }
}
