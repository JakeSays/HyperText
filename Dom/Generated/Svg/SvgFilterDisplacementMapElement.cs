// CodeGenerator produced this file from filter-effects.idl and ElementClasses.txt. Change them and
// run the tool again.

namespace HyperText.Dom.Svg;

/// <summary>
/// A step of a filter that moves the pixels of an image by the colors of another one.
/// </summary>
public sealed partial class SvgFilterDisplacementMapElement : SvgFilterPrimitiveElement
{
    /// <summary>The <c>in</c> attribute, or an empty string.</summary>
    public string Input1
    {
        get => GetText("in");
        set => SetText("in", value);
    }

    /// <summary>The <c>in2</c> attribute, or an empty string.</summary>
    public string Input2
    {
        get => GetText("in2");
        set => SetText("in2", value);
    }

    /// <summary>
    /// The number in the <c>scale</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public double Scale
    {
        get => GetNumber("scale", 0);
        set => SetNumber("scale", value);
    }

    /// <summary>
    /// The keyword in the <c>xChannelSelector</c> attribute. If this is missing or not valid, the
    /// value is <c>A</c>.
    /// </summary>
    public SvgColorChannel HorizontalChannel
    {
        get => GetKeyword("xChannelSelector", SvgKeywords.ColorChannel, SvgColorChannel.Alpha);
        set => SetKeyword("xChannelSelector", SvgKeywords.ColorChannel, value);
    }

    /// <summary>
    /// The keyword in the <c>yChannelSelector</c> attribute. If this is missing or not valid, the
    /// value is <c>A</c>.
    /// </summary>
    public SvgColorChannel VerticalChannel
    {
        get => GetKeyword("yChannelSelector", SvgKeywords.ColorChannel, SvgColorChannel.Alpha);
        set => SetKeyword("yChannelSelector", SvgKeywords.ColorChannel, value);
    }

    internal SvgFilterDisplacementMapElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
