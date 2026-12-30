using System.Text;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Math;

// A side of another element, or its size: "anchor(--menu bottom, 10px)" or "anchor-size(width)".
internal sealed class CssMathAnchor : CssMathNode
{
    public bool IsSize { get; }

    // The name of the other element, or null for the default anchor.
    public string? Name { get; }

    // A keyword or a percentage. Only a size can lack it, and then the property tells which one it is.
    public CssValue? Side { get; }

    // The value if the other element does not exist.
    public CssValue? Fallback { get; }

    public override CssUnit Unit => CssUnit.Unknown;

    public override bool IsFunction => true;

    public override bool IsIndependent => false;

    public CssMathAnchor(bool isSize, string? name, CssValue? side, CssValue? fallback)
        : base(GetCategory(fallback))
    {
        IsSize = isSize;
        Name = name;
        Side = side;
        Fallback = fallback;
    }

    public override double? FindKnownNumber()
    {
        return null;
    }

    public override CssMathNode Compute(CssValueContext context)
    {
        if (context.FindAnchorLength(this) is { } length)
        {
            return CssMathNumber.Create(length, CssUnit.Pixel);
        }

        if (Fallback is null)
        {
            context.RejectAnchor();
        }

        return Fallback?.Compute(context) switch
        {
            CssNumericValue number => CssMathNumber.Create(number.Number, number.Unit),
            CssMathValue calculation => calculation.Node,
            _ => CssMathNumber.Create(0, CssUnit.Pixel),
        };
    }

    public override double Evaluate(CssMathInputs inputs)
    {
        return CssMathFunctions.NotANumber;
    }

    public override void AppendTo(StringBuilder output)
    {
        var function = IsSize
            ? "anchor-size("
            : "anchor(";
        output.Append(function);
        var separator = "";
        if (Name is not null)
        {
            CssTextFormat.AppendIdentifier(output, Name);
            separator = " ";
        }

        if (Side is not null)
        {
            output.Append(separator);
            Side.AppendTo(output);
            separator = " ";
        }

        if (Fallback is not null)
        {
            if (separator.Length > 0)
            {
                output.Append(", ");
            }

            Fallback.AppendTo(output);
        }

        output.Append(')');
    }

    private static CssMathCategory GetCategory(CssValue? fallback)
    {
        return IsLength(fallback)
            ? CssMathCategory.Length
            : CssMathCategory.LengthPercentage;
    }

    private static bool IsLength(CssValue? fallback)
    {
        return fallback switch
        {
            null => true,
            CssNumericValue number => CssUnits.IsLength(number.Unit),
            CssMathValue calculation => calculation.Category is CssMathCategory.Length,
            _ => false,
        };
    }
}
