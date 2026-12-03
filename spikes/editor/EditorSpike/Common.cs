// THROWAWAY SPIKE (ADR-0007). Shared bits: host interface, stats, results, frame helper.
using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Threading;

namespace EditorSpike;

public interface IEditorHost
{
    Control View { get; }
    /// <summary>Raised once the note is loaded and the first frame has been drawn. Arg: load time in ms.</summary>
    event Action<double>? Ready;
    Task<object> BenchTypingAsync(int n);
    Task<object> SelfTestAsync();
}

public static partial class Spike
{
    [GeneratedRegex(@" \^([0-9a-z]{10})$")] public static partial Regex AnchorRe();
    [GeneratedRegex(@"^\s*(?:[-*+]\s+)?%todo\s+\S")] public static partial Regex TodoRe();
    [GeneratedRegex(@"^\s*(?:[-*+]\s+)?%todo\s+")] public static partial Regex TodoPrefixRe();
    [GeneratedRegex(@"^[A-Za-z].{40,}$")] public static partial Regex ParagraphRe();
    public const int AnchorLen = 12;

    public static object Stats(IReadOnlyList<double> xs)
    {
        var s = xs.OrderBy(x => x).ToArray();
        double Q(double p) => s[Math.Min(s.Length - 1, (int)Math.Floor(p * s.Length))];
        return new { n = s.Length, median = Q(0.5), p95 = Q(0.95), max = s[^1], mean = s.Average() };
    }

    public static Task NextFrame(TopLevel tl)
    {
        var tcs = new TaskCompletionSource();
        tl.RequestAnimationFrame(_ => Dispatcher.UIThread.Post(() => tcs.TrySetResult(), DispatcherPriority.Background));
        return tcs.Task;
    }

    public static double MsSinceProcessStart() =>
        (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds;

    public static double WorkingSetMb() => Process.GetCurrentProcess().WorkingSet64 / 1024.0 / 1024.0;

    public static string WriteResult(Options o, string kind, object data)
    {
        Directory.CreateDirectory(o.OutDir);
        var json = JsonSerializer.Serialize(new { editor = o.Editor, kind, at = DateTime.Now, data },
            new JsonSerializerOptions { WriteIndented = true });
        var path = Path.Combine(o.OutDir, $"{o.Editor}-{kind}-{DateTime.Now:yyyyMMdd-HHmmss-fff}.json");
        File.WriteAllText(path, json);
        Console.WriteLine($"RESULT {path}\n{json}");
        return path;
    }
}
