using System.Text;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Math;

// Which uses of "random()" have the same result: those with the same name, and possibly only within
// one element.
internal sealed class CssRandomKey
{
    // The number from 0 to 1 if the author fixed the result.
    public CssValue? FixedNumber { get; }

    public string? Name { get; }

    public bool IsElementScoped { get; }

    // A name that the parser created, usually from the property and the position in the value.
    public string? GeneratedName { get; }

    public CssRandomKey(CssValue fixedNumber)
    {
        FixedNumber = fixedNumber;
    }

    public CssRandomKey(string? name, bool isElementScoped, string? generatedName)
    {
        Name = name;
        IsElementScoped = isElementScoped;
        GeneratedName = generatedName;
    }

    public void AppendTo(StringBuilder output)
    {
        if (FixedNumber is not null)
        {
            output.Append("fixed ");
            FixedNumber.AppendTo(output);
            return;
        }

        var start = output.Length;
        if (Name is not null)
        {
            CssTextFormat.AppendIdentifier(output, Name);
        }

        if (IsElementScoped)
        {
            AppendSpace(output, start);
            output.Append("element-scoped");
        }

        if (GeneratedName is not null)
        {
            AppendSpace(output, start);
            CssTextFormat.AppendIdentifier(output, GeneratedName);
        }
    }

    private static void AppendSpace(StringBuilder output, int start)
    {
        if (output.Length > start)
        {
            output.Append(' ');
        }
    }
}
