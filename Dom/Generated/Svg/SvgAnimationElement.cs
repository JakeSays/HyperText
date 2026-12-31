// CodeGenerator produced this file from svg-animations.idl and ElementClasses.txt. Change them and
// run the tool again.

using System.Collections.Immutable;

namespace HyperText.Dom.Svg;

/// <summary>The base of the animations of SVG.</summary>
public abstract partial class SvgAnimationElement : SvgElement
{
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

    private protected SvgAnimationElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
