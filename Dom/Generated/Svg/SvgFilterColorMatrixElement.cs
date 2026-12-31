// CodeGenerator produced this file from filter-effects.idl and ElementClasses.txt. Change them and
// run the tool again.

using System.Collections.Immutable;

namespace HyperText.Dom.Svg;

/// <summary>A step of a filter that calculates new colors with a matrix.</summary>
public sealed partial class SvgFilterColorMatrixElement : SvgFilterPrimitiveElement
{
    /// <summary>The <c>in</c> attribute, or an empty string.</summary>
    public string Input1
    {
        get => GetText("in");
        set => SetText("in", value);
    }

    /// <summary>
    /// The keyword in the <c>type</c> attribute. If this is missing or not valid, the value is
    /// <c>matrix</c>.
    /// </summary>
    public SvgColorMatrixKind Type
    {
        get => GetKeyword("type", SvgKeywords.ColorMatrixKind, SvgColorMatrixKind.Matrix);
        set => SetKeyword("type", SvgKeywords.ColorMatrixKind, value);
    }

    /// <summary>
    /// The numbers in the <c>values</c> attribute. If this is missing or not valid, the list is
    /// empty.
    /// </summary>
    public ImmutableArray<double> Values
    {
        get => GetNumbers("values");
        set => SetText("values", SvgValues.Join(value));
    }

    internal SvgFilterColorMatrixElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
