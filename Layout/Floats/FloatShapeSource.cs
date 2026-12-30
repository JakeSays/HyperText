using System;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Shapes;
using HyperText.Css.Values;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Style;

namespace HyperText.Layout.Floats;

// Everything that the shape of a floating box depends on
internal sealed class FloatShapeSource : IEquatable<FloatShapeSource>
{
    public LayoutBox Box { get; }

    // The style can change, but the box stays.
    public ComputedStyle Style { get; }

    // The direction of the lines around the box, always from left to right
    public CssWritingDirection Direction { get; }

    // The size of the box with its borders
    public PhysicalSize Size { get; }

    public PhysicalStrut Margins { get; }

    public PhysicalStrut Borders { get; }

    public PhysicalStrut Padding { get; }

    // The base of percentages in the property "shape-margin"
    public LayoutUnit PercentageBase { get; }

    // The box that the shape relates to: "margin-box", "border-box", "padding-box" or "content-box"
    public CssValueKeyword ReferenceBox => FindReferenceBox(Style.Rare.ShapeOutside);

    public PhysicalSize ReferenceSize
    {
        get
        {
            var insets = Insets;
            var width = Size.Width - insets.HorizontalSum;
            var height = Size.Height - insets.VerticalSum;
            return new PhysicalSize(width.ClampNegativeToZero(), height.ClampNegativeToZero());
        }
    }

    // The distance of the reference box from the outside of the border
    public PhysicalStrut Insets
    {
        get
        {
            switch (ReferenceBox)
            {
                case CssValueKeyword.MarginBox:
                    return new PhysicalStrut(-Margins.Top, -Margins.Right, -Margins.Bottom, -Margins.Left);
                case CssValueKeyword.BorderBox:
                    return default;
                case CssValueKeyword.PaddingBox:
                    return Borders;
                case CssValueKeyword.ContentBox:
                    return Borders + Padding;
                default:
                    throw new InvalidOperationException("The property \"shape-outside\" does not support this box.");
            }
        }
    }

    public FloatShapeSource(
        LayoutBox box,
        CssWritingDirection direction,
        PhysicalSize size,
        PhysicalStrut margins,
        PhysicalStrut borders,
        PhysicalStrut padding,
        LayoutUnit percentageBase)
    {
        Box = box;
        Style = box.Style;
        Direction = new CssWritingDirection(direction.WritingMode, false);
        Size = size;
        Margins = margins;
        Borders = borders;
        Padding = padding;
        PercentageBase = percentageBase;
    }

    public bool Equals(FloatShapeSource? other)
    {
        return other is not null
            && Box == other.Box
            && Style == other.Style
            && Direction == other.Direction
            && Size == other.Size
            && Margins == other.Margins
            && Borders == other.Borders
            && Padding == other.Padding
            && PercentageBase == other.PercentageBase;
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as FloatShapeSource);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Box, Style, Size, Margins);
    }

    private static CssValueKeyword FindReferenceBox(CssValue shape)
    {
        switch (shape)
        {
            case CssKeywordValue box:
                return box.Keyword;
            case CssListValue { Values: [_, CssKeywordValue box] }:
                return box.Keyword;
            case CssInsetValue:
            case CssEllipseValue:
            case CssPolygonValue:
            case CssPathValue:
            case CssShapeValue:
                return CssValueKeyword.MarginBox;
            default:
                // All other values are images.
                return CssValueKeyword.ContentBox;
        }
    }
}
