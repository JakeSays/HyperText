using System.Text;
using HyperText.Ui.Avalonia.Html;
using HyperText.Ui.Common.Accessibility;

namespace HyperText.Ui.Avalonia.Tests.Accessibility;

// Describes the elements for a screen reader as a text, for example "List[ListItem:a ListItem:b]".
internal static class TreeDescription
{
    public static string Create(HtmlControl control)
    {
        var tree = control.Controller.CreateAccessibleTree()!;
        var output = new StringBuilder();
        AddChildren(output, tree, tree.Root);
        return output.ToString();
    }

    private static void AddChildren(StringBuilder output, AccessibleTree tree, AccessibleElement parent)
    {
        var separator = "";
        foreach (var child in parent.Children)
        {
            output.Append(separator);
            separator = " ";
            Add(output, tree, child);
        }
    }

    private static void Add(StringBuilder output, AccessibleTree tree, AccessibleElement item)
    {
        output.Append(item.Role);
        if (item.Level > 0)
        {
            output.Append(item.Level);
        }

        if (item.Landmark is not null)
        {
            output.Append('/').Append(item.Landmark);
        }

        var name = AccessibleNames.FindName(tree, item);
        if (name.Length > 0)
        {
            output.Append(':').Append(name);
        }

        if (AccessibleNames.FindDescription(tree, item) is { Length: > 0 } description)
        {
            output.Append('(').Append(description).Append(')');
        }

        if (item.Children.Count > 0)
        {
            output.Append('[');
            AddChildren(output, tree, item);
            output.Append(']');
        }
    }
}
