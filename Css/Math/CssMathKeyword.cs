using System;
using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Math;

// A keyword in a calculation. Its value is not known before the layout, or before the other color
// is known.
internal sealed class CssMathKeyword : CssMathNode
{
    public CssValueKeyword Keyword { get; }

    public CssMathKeywordKind Kind { get; }

    public override CssUnit Unit => Kind is CssMathKeywordKind.ColorChannel
        ? CssUnit.Number
        : CssUnit.Unknown;

    public CssMathKeyword(CssValueKeyword keyword, CssMathKeywordKind kind)
        : base(GetCategory(kind))
    {
        Keyword = keyword;
        Kind = kind;
    }

    public override double? FindKnownNumber()
    {
        return null;
    }

    public override double Evaluate(CssMathInputs inputs)
    {
        return Kind switch
        {
            CssMathKeywordKind.Size => inputs.ContentSize,
            CssMathKeywordKind.ColorChannel => inputs.Channels?.Find(Keyword)?.FindKnownNumber() ?? 0,
            CssMathKeywordKind.NoLimit => CssMathFunctions.NotANumber,
            _ => throw new InvalidOperationException("The kind is not defined."),
        };
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append(CssValueKeywords.GetText(Keyword));
    }

    private static CssMathCategory GetCategory(CssMathKeywordKind kind)
    {
        return kind switch
        {
            CssMathKeywordKind.Size => CssMathCategory.LengthPercentage,
            CssMathKeywordKind.ColorChannel => CssMathCategory.Number,
            CssMathKeywordKind.NoLimit => CssMathCategory.Identifier,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind is not defined."),
        };
    }
}
