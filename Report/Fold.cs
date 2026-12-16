using System.Text.RegularExpressions;

namespace Auspex;

/// <summary>
/// How a long text is shown short (project/plans/reading-tries.md, "The rule"): every cut says how much it left out, so
/// nothing reads as the whole of something it is part of. Used by `auspex read`.
/// </summary>
static partial class Fold
{
    [GeneratedRegex(@"<<-?\s*(['""]?)(\w+)\1")]
    private static partial Regex Heredoc();

    /// <summary>
    /// A shell command with each heredoc's body as its line and byte count, the commands around it kept: what follows the
    /// last heredoc is where an agent that writes its files this way lints, deploys and runs. A line over the width is cut, with the count.
    /// </summary>
    public static string Command(string command, int width = 400)
    {
        var (lines, shown) = (command.Split('\n'), new List<string>());
        for (var i = 0; i < lines.Length; i++)
        {
            shown.Add(Line(lines[i], width));
            if (Heredoc().Match(lines[i]) is not { Success: true } opened) continue;
            var end = Array.FindIndex(lines, i + 1, l => l.Trim() == opened.Groups[2].Value);
            if (end < 0) end = lines.Length;
            var body = lines[(i + 1)..end];
            shown.Add($"    <<heredoc {opened.Groups[2].Value}: {Count(body.Length, "line")}, {body.Sum(l => l.Length + 1):N0} bytes>>");
            i = end;
        }
        return string.Join("\n", shown);
    }

    /// <summary>The first lines and the last of a text, with how many were cut between and how to see them; whole when it fits.</summary>
    public static string HeadTail(string text, int head, int tail, string whole, int width = 300)
    {
        var lines = text.TrimEnd().Split('\n');
        if (lines.Length <= head + tail + 1) return string.Join("\n", lines.Select(l => Line(l, width)));
        return string.Join("\n", lines[..head].Select(l => Line(l, width)).Append($"…[{Count(lines.Length - head - tail, "line")} cut: {whole}]…").Concat(lines[^tail..].Select(l => Line(l, width))));
    }

    /// <summary>A text cut at a number of characters, with how many were left out.</summary>
    public static string Chars(string text, int most, string whole) =>
        text.Length <= most ? text : $"{text[..most]}…[+{text.Length - most:N0} characters: {whole}]";

    /// <summary>"1 try", "3 tries".</summary>
    public static string Tries(int n) => $"{n:N0} {(n == 1 ? "try" : "tries")}";

    static string Line(string line, int width) => line.Length <= width ? line : $"{line[..width]}…[+{line.Length - width:N0} characters]";

    public static string Count(int n, string one) => $"{n:N0} {one}{(n == 1 ? "" : "s")}";
}
