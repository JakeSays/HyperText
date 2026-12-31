// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

using System.Collections.Immutable;

namespace HyperText.Dom.Svg;

/// <summary>The base of the elements of SVG that can be visible or contain visible ones.</summary>
public abstract partial class SvgGraphicsElement : SvgElement
{
    /// <summary>
    /// The transformations in the <c>transform</c> attribute. If this is missing or not valid, the
    /// list is empty.
    /// </summary>
    public ImmutableArray<SvgTransform> Transforms
    {
        get => GetTransforms("transform");
        set => SetText("transform", SvgValues.Join(value));
    }

    /// <summary>The words in the <c>requiredExtensions</c> attribute.</summary>
    public ImmutableArray<string> RequiredExtensions
    {
        get => GetWords("requiredExtensions", ' ');
        set => SetText("requiredExtensions", SvgValues.Join(value, " "));
    }

    /// <summary>The words in the <c>systemLanguage</c> attribute.</summary>
    public ImmutableArray<string> SystemLanguages
    {
        get => GetWords("systemLanguage", ',');
        set => SetText("systemLanguage", SvgValues.Join(value, ", "));
    }

    private protected SvgGraphicsElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
