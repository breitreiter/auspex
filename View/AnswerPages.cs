using System.Text;
using P = Auspex;
using static Auspex.View.Pages;
using static Auspex.View.ExamPage;

namespace Auspex.View;

/// <summary>
/// The page at the address `auspex compare` puts in its answer, so a claim an agent makes can be opened and checked;
/// and how an address with a query is written. Coverage has no page: the exam's page says which configurations have
/// tries. Every number is auspex's (Measured.cs).
/// </summary>
static class AnswerPages
{
    /// <summary>A path with a query, as an href: the path's segments and each value escaped.</summary>
    internal static string Q(string path, params (string Key, string? Value)[] query) =>
        U(path) + (query.Where(q => q.Value is { Length: > 0 }).ToList() is { Count: > 0 } given ? "?" + E(string.Join("&", given.Select(q => $"{q.Key}={Uri.EscapeDataString(q.Value!)}"))) : "");


    /// <summary>One comparison, at the address auspex's answer gave: the numbers as they stood then, and as they are now when tries have been added since.</summary>
    public static string Compare(string root, Exam e, Func<string, string?> query)
    {
        var (exam, problem) = Measured.Load(root, e.Id);
        var (answer, why) = exam is null ? (null, problem) : Measured.Compare(root, exam, query);
        if (answer is null)
            return Close(Open($"comparison · {e.Id}", [("exams", "/"), (e.Id, e.Path), ("comparison", null)])
                .Append($"<header><span class=\"kind\">comparison</span><h1 class=\"title\">{E(e.Id)}</h1></header><div class=\"said\"><b>Auspex did not answer this.</b></div><pre class=\"mono small soft\">{E(why ?? "")}</pre>"));

        return ComparePage.Render(root, e, exam!, answer, query);
    }
}
