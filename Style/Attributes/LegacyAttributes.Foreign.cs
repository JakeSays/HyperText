using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using Std.Html.Css;
using Std.Html.Css.Properties;
using Std.Html.Css.Shapes;
using Std.Html.Css.Syntax;
using Std.Html.Css.Values;
using Std.Html.Dom;
using Std.Html.Dom.Svg;

namespace Std.Html.Style.Attributes;

// The attributes of SVG and MathML that are the same as properties of CSS.
internal static partial class LegacyAttributes
{
    // Numbers that lack a unit are valid in these attributes.
    public static readonly CssParserContext SvgContext = new(true, false, CssParserOptions.Default, null, CssValueMode.SvgAttribute);

    private static readonly FrozenSet<string> SvgProperties = new HashSet<string>
    {
        "alignment-baseline",
        "baseline-shift",
        "buffered-rendering",
        "clip",
        "clip-path",
        "clip-rule",
        "color",
        "color-interpolation",
        "color-interpolation-filters",
        "color-rendering",
        "cursor",
        "direction",
        "display",
        "dominant-baseline",
        "fill",
        "fill-opacity",
        "fill-rule",
        "filter",
        "flood-color",
        "flood-opacity",
        "font-family",
        "font-size",
        "font-stretch",
        "font-style",
        "font-variant",
        "font-weight",
        "image-rendering",
        "letter-spacing",
        "lighting-color",
        "marker-end",
        "marker-mid",
        "marker-start",
        "mask",
        "mask-type",
        "opacity",
        "overflow",
        "paint-order",
        "pointer-events",
        "shape-rendering",
        "stop-color",
        "stop-opacity",
        "stroke",
        "stroke-dasharray",
        "stroke-dashoffset",
        "stroke-linecap",
        "stroke-linejoin",
        "stroke-miterlimit",
        "stroke-opacity",
        "stroke-width",
        "text-anchor",
        "text-decoration",
        "text-overflow",
        "text-rendering",
        "transform-origin",
        "unicode-bidi",
        "vector-effect",
        "visibility",
        "word-spacing",
        "writing-mode",
    }.ToFrozenSet(StringComparer.Ordinal);

    private static void AddSvgAttribute(Element element, ElementAttribute attribute, DeclarationBuilder output)
    {
        var name = attribute.Name;
        if (name is { LocalName: "lang", NamespaceAddress: null or NamespaceAddresses.Xml })
        {
            AddLanguage(attribute.Value, output);
        }
        else if (name.NamespaceAddress is null && SvgProperties.Contains(name.LocalName) && CssDeclarationParser.FindProperty(name.LocalName) is { } property)
        {
            output.AddText(property, attribute.Value, SvgContext);
        }
        else if (name.NamespaceAddress is null && FindSvgGeometry(element, name.LocalName) is { } geometry)
        {
            AddSvgLength(element, geometry, attribute.Value, output);
        }
        else if (name.NamespaceAddress is null && IsTransform(element, name.LocalName) && SvgTransforms.CreateValue(attribute.Value) is { } transform)
        {
            output.Add(CssPropertyId.Transform, transform);
        }
        else if (name is { LocalName: "space", NamespaceAddress: NamespaceAddresses.Xml } && element is SvgTextContentElement)
        {
            var collapse = attribute.Value is "preserve"
                ? CssValueKeyword.Preserve
                : CssValueKeyword.Collapse;
            output.Add(CssPropertyId.WhiteSpaceCollapse, collapse);
            output.Add(CssPropertyId.TextWrapMode, CssValueKeyword.Nowrap);
        }
        else if (name is { LocalName: "d", NamespaceAddress: null } && element is SvgPathElement)
        {
            // If the text contains an error, the commands before it are still visible.
            var segments = SvgPathSegment.ParseList(attribute.Value);
            output.Add(CssPropertyId.D, segments.IsEmpty ? CssKeywordValue.Create(CssValueKeyword.None) : new CssPathValue(segments));
        }
    }

    // Gradients and patterns have another name for the same thing.
    private static bool IsTransform(Element element, string name)
    {
        return name switch
        {
            "transform" => element is SvgGraphicsElement,
            "gradientTransform" => element is SvgGradientElement,
            "patternTransform" => element is SvgPatternElement,
            _ => false,
        };
    }

    // If the text is not a length, or has a sign that the property does not allow, the element has its usual size instead.
    private static void AddSvgLength(Element element, CssPropertyId property, string text, DeclarationBuilder output)
    {
        var declarations = new DeclarationBuilder();
        declarations.AddText(property, text, SvgContext);
        if (declarations.ToBlock()?.Declarations is [{ Value: not CssKeywordValue } declaration])
        {
            output.Add(property, declaration.Value);
            return;
        }

        const double FullPercentage = 100;
        const double MaskMargin = 10;
        var percentage = (element, property) switch
        {
            (SvgRootElement, CssPropertyId.Width or CssPropertyId.Height) => FullPercentage,
            (SvgMaskElement, CssPropertyId.Width or CssPropertyId.Height) => FullPercentage + (2 * MaskMargin),
            (SvgMaskElement, CssPropertyId.X or CssPropertyId.Y) => -MaskMargin,
            _ => 0,
        };
        output.Add(property, CssNumericValue.Create(percentage, CssUnit.Percentage));
    }

    // The attributes for sizes and places only have an effect on elements with a shape. The size of an image inside of another one
    // does not count as a property.
    private static CssPropertyId? FindSvgGeometry(Element element, string name)
    {
        var tag = element.Name.LocalName;
        var hasSize = HasPosition(tag) && element is not SvgRootElement { Parent: SvgElement and not SvgForeignObjectElement };
        return name switch
        {
            "x" when HasPosition(tag) => CssPropertyId.X,
            "y" when HasPosition(tag) => CssPropertyId.Y,
            "width" when hasSize => CssPropertyId.Width,
            "height" when hasSize => CssPropertyId.Height,
            "cx" when tag is "circle" or "ellipse" => CssPropertyId.Cx,
            "cy" when tag is "circle" or "ellipse" => CssPropertyId.Cy,
            "r" when tag is "circle" => CssPropertyId.R,
            "rx" when tag is "rect" or "ellipse" => CssPropertyId.Rx,
            "ry" when tag is "rect" or "ellipse" => CssPropertyId.Ry,
            _ => null,
        };
    }

    private static bool HasPosition(string tag)
    {
        return tag is "svg" or "rect" or "image" or "foreignObject" or "use" or "mask";
    }

    private static void AddMathMlAttribute(Element element, ElementAttribute attribute, DeclarationBuilder output)
    {
        var value = attribute.Value;
        switch (attribute.Name.LocalName)
        {
            case "dir" when IsWord(value, "ltr"):
                output.Add(CssPropertyId.Direction, CssValueKeyword.Ltr);
                break;
            case "dir" when IsWord(value, "rtl"):
                output.Add(CssPropertyId.Direction, CssValueKeyword.Rtl);
                break;
            case "mathsize":
                output.AddText(CssPropertyId.FontSize, value, CssParserContext.Default);
                break;
            case "mathcolor":
                output.AddText(CssPropertyId.Color, value, CssParserContext.Default);
                break;
            case "mathbackground":
                output.AddText(CssPropertyId.BackgroundColor, value, CssParserContext.Default);
                break;
            case "displaystyle" when IsWord(value, "true"):
                output.Add(CssPropertyId.MathStyle, CssValueKeyword.Normal);
                break;
            case "displaystyle" when IsWord(value, "false"):
                output.Add(CssPropertyId.MathStyle, CssValueKeyword.Compact);
                break;
            case "scriptlevel":
                output.AddText(CssPropertyId.MathDepth, ConvertScriptLevel(AsciiWhiteSpace.Trim(value)), CssParserContext.Default);
                break;
            case "mathvariant" when element.Name.LocalName is "mi" && IsWord(value, "normal"):
                output.Add(CssPropertyId.TextTransform, CssValueKeyword.None);
                break;
        }
    }

    // A level with a sign is relative to that of the parent.
    private static string ConvertScriptLevel(string value)
    {
        return value is ['+' or '-', ..]
            ? $"add({value})"
            : value;
    }
}
