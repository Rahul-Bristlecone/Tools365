using DiffPlex.DiffBuilder;
using DiffPlex.DiffBuilder.Model;

namespace Tools365.Utility;

internal sealed record TextComparison(int Added, int Removed, string Report)
{
    public static TextComparison Compare(string original, string revised, bool ignoreCase, bool ignoreWhitespace)
    {
        var diff = InlineDiffBuilder.Diff(original.ReplaceLineEndings("\n"), revised.ReplaceLineEndings("\n"),
            ignoreWhitespace, ignoreCase);
        int added = 0, removed = 0;
        var lines = new List<string>();
        foreach (var line in diff.Lines)
        {
            string prefix = "  ";
            if (line.Type == ChangeType.Inserted)
            {
                added++;
                prefix = "+ ";
            }
            else if (line.Type == ChangeType.Deleted)
            {
                removed++;
                prefix = "- ";
            }
            lines.Add(prefix + line.Text);
        }
        return new(added, removed, string.Join(Environment.NewLine, lines));
    }
}
