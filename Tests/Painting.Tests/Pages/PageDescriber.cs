using System.Text;
using HyperText.Layout.Fragments;

namespace HyperText.Painting.Tests.Pages;

// Lists the places and sizes of all boxes and lines on a page, so that a test can compare two
// pages.
internal static class PageDescriber
{
    public static string Describe(BoxFragment page)
    {
        var text = new StringBuilder();
        AddBox(text, page, 0);
        return text.ToString();
    }

    // The first places that are different, with a few lines before them, or null if the pages are
    // equal
    public static string? FindDifference(BoxFragment expectedPage, BoxFragment actualPage)
    {
        const int ContextCount = 6;
        var expected = Describe(expectedPage).Split('\n');
        var actual = Describe(actualPage).Split('\n');
        var index = 0;
        while (index < expected.Length && index < actual.Length && expected[index] == actual[index])
        {
            index++;
        }

        if (index == expected.Length && index == actual.Length)
        {
            return null;
        }

        var start = int.Max(0, index - ContextCount);
        var expectedLines = string.Join('\n', expected[start..int.Min(expected.Length, index + ContextCount)]);
        var actualLines = string.Join('\n', actual[start..int.Min(actual.Length, index + ContextCount)]);
        return $"expected:\n{expectedLines}\nactual:\n{actualLines}";
    }

    private static void AddBox(StringBuilder text, BoxFragment box, int depth)
    {
        foreach (var item in box.Lines)
        {
            text.Append(' ', depth).Append(item.Kind).Append(' ').Append(item.Rect.Offset).Append(' ').Append(item.Rect.Size).Append('\n');
            if (item.Box is not null)
            {
                AddBox(text, item.Box, depth + 1);
            }
        }

        foreach (var child in box.Children)
        {
            var name = child.Fragment.Node.Source?.NodeName;
            text.Append(' ', depth).Append(name).Append(' ').Append(child.Offset).Append(' ').Append(child.Fragment.Size).Append('\n');
            AddBox(text, child.Fragment, depth + 1);
        }
    }
}
