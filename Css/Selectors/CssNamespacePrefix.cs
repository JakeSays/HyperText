using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Selectors;

// The prefixes of type and attribute selectors.
internal static class CssNamespacePrefix
{
    // The prefix for every namespace, including none.
    public const string Any = "*";

    public static void AppendTo(StringBuilder output, string? prefix)
    {
        if (prefix is null)
        {
            return;
        }

        if (prefix is Any)
        {
            output.Append(Any);
        }
        else
        {
            CssTextFormat.AppendIdentifier(output, prefix);
        }

        output.Append('|');
    }
}
