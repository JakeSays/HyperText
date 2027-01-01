using System;

namespace HyperText.Utilities.Formatting;

// Puts each rule and each declaration of a style sheet on a line of its own.
internal static class StyleSheetFormatter
{
    public static void Add(string styleSheet, IndentedText text)
    {
        var depth = text.Depth;
        text.StartLine();
        foreach (var part in StyleSheetReader.Read(styleSheet))
        {
            Add(part, depth, text);
        }

        text.StartLine();

        // A brace can be missing.
        text.Depth = depth;
    }

    private static void Add(StylePart part, int minimumDepth, IndentedText text)
    {
        switch (part.Kind)
        {
            case StylePartKind.WhiteSpace:
                text.AddSpace();
                break;
            case StylePartKind.Comment:
            case StylePartKind.Frame:
                text.AddLines(part.Text);
                break;
            case StylePartKind.PropertyEnd:
                text.Add(part.Text);
                text.AddSpace();
                break;
            case StylePartKind.BlockStart:
                text.AddSpace();
                text.Add(part.Text);
                text.Depth++;
                text.StartLine();
                break;
            case StylePartKind.BlockEnd:
                text.StartLine();
                text.Depth = int.Max(minimumDepth, text.Depth - 1);
                text.Add(part.Text);
                text.StartLine();
                break;
            case StylePartKind.StatementEnd:
                text.Add(part.Text);
                text.StartLine();
                break;
            case StylePartKind.AtKeyword:
            case StylePartKind.Selector:
            case StylePartKind.Property:
            case StylePartKind.Value:
            case StylePartKind.String:
            case StylePartKind.Number:
                text.Add(part.Text);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(part), part.Kind, "The kind is not defined.");
        }
    }
}
