// CodeGenerator produced this file from filter-effects.idl and ElementClasses.txt. Change them and
// run the tool again.

namespace HyperText.Dom.Svg;

/// <summary>A step of a filter that creates a random pattern, such as clouds.</summary>
public sealed partial class SvgFilterTurbulenceElement : SvgFilterPrimitiveElement
{
    /// <summary>
    /// The first number in the <c>baseFrequency</c> attribute. If this is missing or not valid, the
    /// value is <c>0</c>.
    /// </summary>
    public double BaseFrequencyX
    {
        get => GetFirstNumber("baseFrequency", 0);
        set => SetFirstNumber("baseFrequency", value, 0);
    }

    /// <summary>
    /// The second number in the <c>baseFrequency</c> attribute. If this is missing or not valid,
    /// the value is <c>0</c>.
    /// </summary>
    public double BaseFrequencyY
    {
        get => GetSecondNumber("baseFrequency", 0);
        set => SetSecondNumber("baseFrequency", value, 0);
    }

    /// <summary>
    /// The number in the <c>numOctaves</c> attribute. If this is missing or not valid, the value is
    /// <c>1</c>.
    /// </summary>
    public int OctaveCount
    {
        get => GetInteger("numOctaves", 1);
        set => SetInteger("numOctaves", value);
    }

    /// <summary>
    /// The number in the <c>seed</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public double Seed
    {
        get => GetNumber("seed", 0);
        set => SetNumber("seed", value);
    }

    /// <summary>
    /// The keyword in the <c>stitchTiles</c> attribute. If this is missing or not valid, the value
    /// is <c>noStitch</c>.
    /// </summary>
    public SvgStitching Stitching
    {
        get => GetKeyword("stitchTiles", SvgKeywords.Stitching, SvgStitching.NoStitch);
        set => SetKeyword("stitchTiles", SvgKeywords.Stitching, value);
    }

    /// <summary>
    /// The keyword in the <c>type</c> attribute. If this is missing or not valid, the value is
    /// <c>turbulence</c>.
    /// </summary>
    public SvgTurbulenceKind Type
    {
        get => GetKeyword("type", SvgKeywords.TurbulenceKind, SvgTurbulenceKind.Turbulence);
        set => SetKeyword("type", SvgKeywords.TurbulenceKind, value);
    }

    internal SvgFilterTurbulenceElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
