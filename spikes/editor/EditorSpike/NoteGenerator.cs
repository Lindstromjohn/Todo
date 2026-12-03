// THROWAWAY SPIKE (ADR-0007). Deterministic ~200 KB meeting-notes generator.
using System.Text;

namespace EditorSpike;

public static class NoteGenerator
{
    const string Alphabet = "0123456789abcdefghjkmnpqrstvwxyz";
    static readonly string[] Words = ("delivery schedule supplier contract budget review release customer feedback " +
        "roadmap quarter migration database backlog estimate risk owner deadline invoice meeting agenda " +
        "decision follow up prototype design team hiring onboarding security audit license vendor").Split(' ');

    public static string NewAnchor(Random r) => new(Enumerable.Range(0, 10).Select(_ => Alphabet[r.Next(32)]).ToArray());

    static string Sentence(Random r, int min, int max)
    {
        var n = r.Next(min, max);
        var w = Enumerable.Range(0, n).Select(_ => Words[r.Next(Words.Length)]).ToArray();
        w[0] = char.ToUpperInvariant(w[0][0]) + w[0][1..];
        if (n > 6 && r.Next(4) == 0) w[3] = $"**{w[3]}**";
        if (n > 8 && r.Next(5) == 0) w[6] = $"_{w[6]}_";
        if (n > 10 && r.Next(6) == 0) w[9] = $"`{w[9]}`";
        return string.Join(' ', w) + ".";
    }

    /// <summary>Generates note A (~targetBytes) and registers its todos in the store.</summary>
    public static string Generate(int targetBytes, FakeTodoStore store, int seed = 42)
    {
        var r = new Random(seed);
        var sb = new StringBuilder("# Project meeting notes\n\n");
        var meeting = 1;
        while (sb.Length < targetBytes)
        {
            sb.Append($"## Meeting {meeting++}\n\n");
            for (var p = 0; p < 4; p++)
            {
                sb.Append(Sentence(r, 12, 30)).Append(' ').Append(Sentence(r, 10, 25)).Append("\n\n");
                if (r.Next(3) == 0) sb.Append("### Details\n\n");
                for (var i = 0; i < r.Next(2, 5); i++) sb.Append("- ").Append(Sentence(r, 4, 10)).Append('\n');
                if (r.Next(2) == 0)
                {
                    var title = Sentence(r, 4, 9).TrimEnd('.');
                    var a = NewAnchor(r);
                    store.Seed(a, title, done: r.Next(8) == 0, renamed: r.Next(15) == 0);
                    sb.Append($"- %todo {title} ^{a}\n");
                }
                sb.Append('\n');
            }
        }
        return sb.ToString();
    }

    public static string NoteB() =>
        "# Note B (paste target)\n\nPaste a `%todo` line from note A here to test cross-note anchors.\n\n- \n";
}

public sealed class TodoState
{
    public required string Title { get; set; }
    public required string LineTitle { get; init; }
    public bool Done { get; set; }
    public bool Missing { get; set; }
}

public sealed class FakeTodoStore
{
    readonly Dictionary<string, TodoState> _todos = new();
    public event Action? Changed;
    public int Count => _todos.Count;

    public void Seed(string anchor, string title, bool done, bool renamed) =>
        _todos[anchor] = new TodoState { Title = renamed ? title + " (renamed)" : title, LineTitle = title, Done = done };

    public void Create(string anchor, string title)
    {
        _todos[anchor] = new TodoState { Title = title, LineTitle = title };
        Changed?.Invoke();
    }

    public void Toggle(string anchor)
    {
        if (_todos.TryGetValue(anchor, out var t)) { t.Done = !t.Done; Changed?.Invoke(); }
    }

    public TodoState? Get(string anchor) => _todos.GetValueOrDefault(anchor);
}
