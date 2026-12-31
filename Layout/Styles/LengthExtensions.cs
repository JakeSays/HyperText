using HyperText.Css;
using HyperText.Css.Math;
using HyperText.Layout.Geometry;
using HyperText.Style.Values;

namespace HyperText.Layout.Styles;

// What the layout needs to know about a size in a style. A size with "calc-size()" behaves like the
// word that it starts with.
internal static class LengthExtensions
{
    private const float FullPercentage = 100;

    extension(StyleLength length)
    {
        public bool HasAuto => length.FindSizeKeyword() is CssValueKeyword.Auto;

        public bool HasStretch => length.FindSizeKeyword() is CssValueKeyword.Stretch;

        public bool HasFitContent => length.FindSizeKeyword() is CssValueKeyword.FitContent;

        // Whether the size depends on the content of the box.
        public bool HasContent => length.FindSizeKeyword() is
            CssValueKeyword.MinContent or
            CssValueKeyword.MaxContent or
            CssValueKeyword.FitContent or
            CssValueKeyword.Content;

        public bool HasPercentageOrStretch => length.HasPercentage || length.HasStretch;

        public bool IsPixels => length.Kind is StyleLengthKind.Pixels;

        public bool IsZeroPixels => length.IsPixels && length.Number == 0;

        // Whether the size does not have any effect on a line. This is also the case for "margin:
        // auto".
        public bool IsWithoutEffect => length.Kind is StyleLengthKind.Keyword || (length.Calculation is null && length.Number == 0 && length.Percentage == 0);

        // Whether the size is a calculation that starts with a word.
        public bool IsSizeCalculation => length.Calculation?.Node is CssMathOperation { Operator: CssMathOperator.CalculatedSize };

        // The word of the size, or null for a length.
        public CssValueKeyword? FindSizeKeyword()
        {
            if (length.IsKeyword)
            {
                return length.Keyword;
            }

            return length.Calculation?.Node is { } node
                ? FindSizeKeyword(node)
                : null;
        }

        // The size in pixels, or zero for a word.
        public LayoutUnit ToLayoutUnit(LayoutUnit percentageBase)
        {
            return LayoutUnit.FromPixels(length.ToSingle(percentageBase.ToSingle()));
        }

        // The size for a calculation with "calc-size()". The second argument is the result for the
        // word that it starts with.
        public LayoutUnit ToLayoutUnit(LayoutUnit percentageBase, LayoutUnit contentSize)
        {
            var calculation = length.Calculation!;
            var pixels = Evaluate(calculation.Node, percentageBase.ToSingle(), contentSize.ToSingle());
            return LayoutUnit.FromPixels((float)calculation.Limit(pixels));
        }

        // The order of the operations is that of Chromium, because it changes the last digit.
        public float ToSingle(float percentageBase)
        {
            return length.Kind is StyleLengthKind.Percentage
                ? percentageBase * length.Percentage / FullPercentage
                : length.Resolve(percentageBase);
        }
    }

    // The first argument of "calc-size()" can be another "calc-size()".
    private static double Evaluate(CssMathNode node, float percentageBase, float contentSize)
    {
        switch (node)
        {
            case CssMathOperation { Operator: CssMathOperator.CalculatedSize } operation:
                var size = Evaluate(operation.Operands[0], percentageBase, contentSize);
                return operation.Operands[1].Evaluate(new CssMathInputs(percentageBase, size));
            case CssMathKeyword { Kind: CssMathKeywordKind.Size }:
                return contentSize;
            default:
                return node.Evaluate(new CssMathInputs(percentageBase));
        }
    }

    private static CssValueKeyword? FindSizeKeyword(CssMathNode node)
    {
        return node switch
        {
            CssMathOperation { Operator: CssMathOperator.CalculatedSize } operation => FindSizeKeyword(operation.Operands[0]),
            CssMathKeyword { Kind: CssMathKeywordKind.Size } keyword => keyword.Keyword,
            _ => null,
        };
    }
}
