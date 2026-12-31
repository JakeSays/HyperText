using HyperText.Css.Syntax;

namespace HyperText.Css.ObjectModel;

// A block with nothing but white space in it. The first content gets the usual format.
internal static class BlankBlock
{
    private const string UsualIndentation = "    ";
    private const string Tab = "\t";

    // The content is on a line of its own if the braces are on different lines.
    public static RuleInsertion CreateInsertion(string text, CssSourceRange block)
    {
        return TextScanner.HasLineBreak(text[block.Start..block.End])
            ? new RuleInsertion(block, CreateLineStart(text, block), $"\n{TextScanner.GetIndentation(text, block.End)}")
            : new RuleInsertion(block, " ", " ");
    }

    // The line break and the indentation for a line in the block. The closing brace has the
    // indentation of the rule.
    public static string CreateLineStart(string text, CssSourceRange block)
    {
        var indentation = TextScanner.GetIndentation(text, block.End);
        var step = indentation.StartsWith('\t')
            ? Tab
            : UsualIndentation;
        return $"\n{indentation}{step}";
    }
}
