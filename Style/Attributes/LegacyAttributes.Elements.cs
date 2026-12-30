using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Parsing;

namespace HyperText.Style.Attributes;

// The attributes that only certain elements have.
internal static partial class LegacyAttributes
{
    // The color of a line that the attribute "noshade" makes flat
    private const uint DarkGray = 0xFF808080;

    // The upper and the lower border of a horizontal line are a part of its size.
    private const int LineBorders = 2;

    // The result is false if the attribute has the same meaning as for other elements, or none.
    private static bool AddElementAttribute(HtmlElement element, ElementAttribute attribute, DeclarationBuilder output)
    {
        var name = attribute.Name.Attribute;
        switch (element.Tag)
        {
            case HtmlTag.Table:
                return AddTableAttribute(attribute, output);
            case HtmlTag.Td:
            case HtmlTag.Th:
                return AddCellAttribute(attribute, output);
            case HtmlTag.Tr:
            case HtmlTag.Tbody:
            case HtmlTag.Thead:
            case HtmlTag.Tfoot:
                return AddTablePartAttribute(attribute, output);
            case HtmlTag.Col when name is HtmlAttribute.Width:
            case HtmlTag.Colgroup when name is HtmlAttribute.Width:
                output.AddLength(CssPropertyId.Width, attribute.Value);
                return true;
            case HtmlTag.Col:
            case HtmlTag.Colgroup:
                return AddTablePartAttribute(attribute, output);
            case HtmlTag.Caption when name is HtmlAttribute.Align:
                output.AddText(CssPropertyId.CaptionSide, attribute.Value);
                return true;
            case HtmlTag.Div when name is HtmlAttribute.Align:
            case HtmlTag.P when name is HtmlAttribute.Align:
                AddBlockAlignment(attribute.Value, output);
                return true;
            case HtmlTag.Font:
                return AddFontAttribute(attribute, output);
            case HtmlTag.Img:
                return AddImageAttribute(element, attribute, output);
            case HtmlTag.Input:
                return AddInputAttribute((InputElement)element, attribute, output);
            case HtmlTag.Body:
                return AddBodyAttribute(attribute, output);
            case HtmlTag.Hr:
                return AddLineAttribute(element, attribute, output);
            case HtmlTag.Br when name is HtmlAttribute.Clear:
                var clear = IsWord(attribute.Value, "all")
                    ? "both"
                    : attribute.Value;
                output.AddText(CssPropertyId.Clear, clear);
                return true;
            case HtmlTag.Ul when name is HtmlAttribute.Type:
            case HtmlTag.Ol when name is HtmlAttribute.Type:
            case HtmlTag.Li when name is HtmlAttribute.Type:
                output.AddMarker(FindMarker(element.Tag, attribute.Value));
                return true;
            case HtmlTag.Pre or HtmlTag.Listing or HtmlTag.Xmp when name is HtmlAttribute.Wrap:
                AddWrapping(CssValueKeyword.Wrap, output);
                return true;
            case HtmlTag.Textarea when name is HtmlAttribute.Wrap:
                AddFieldWrapping(attribute.Value, output);
                return true;
            case HtmlTag.Button when name is HtmlAttribute.Align:
            case HtmlTag.Select when name is HtmlAttribute.Align:
            case HtmlTag.Textarea when name is HtmlAttribute.Align:
                // No browser aligns the text of these controls.
                return true;
            case HtmlTag.Iframe:
                return AddFrameAttribute(attribute, output);
            case HtmlTag.Embed:
            case HtmlTag.Object:
                return AddObjectAttribute(element, attribute, output);
            case HtmlTag.Marquee:
                return AddMarqueeAttribute(attribute, output);
            case HtmlTag.Frameset when name is HtmlAttribute.Bordercolor:
                output.AddBorderColor(attribute.Value);
                return true;
            case HtmlTag.Video:
                return AddSize(element, attribute, output);
            case HtmlTag.Canvas when name is HtmlAttribute.Width or HtmlAttribute.Height:
                AddCanvasRatio(element, output);
                return true;
            default:
                return false;
        }
    }

    // These words also move blocks inside of the element, and not only its text.
    private static void AddBlockAlignment(string value, DeclarationBuilder output)
    {
        if (IsWord(value, Middle) || IsWord(value, Center))
        {
            output.Add(CssPropertyId.TextAlign, CssValueKeyword.WebkitCenter);
        }
        else if (IsWord(value, Left))
        {
            output.Add(CssPropertyId.TextAlign, CssValueKeyword.WebkitLeft);
        }
        else if (IsWord(value, Right))
        {
            output.Add(CssPropertyId.TextAlign, CssValueKeyword.WebkitRight);
        }
        else
        {
            output.AddText(CssPropertyId.TextAlign, value);
        }
    }

    private static bool AddFontAttribute(ElementAttribute attribute, DeclarationBuilder output)
    {
        switch (attribute.Name.Attribute)
        {
            case HtmlAttribute.Size:
                if (LegacyFontSizeParser.Parse(attribute.Value, out var size))
                {
                    output.Add(CssPropertyId.FontSize, GetFontSize(size));
                }

                return true;
            case HtmlAttribute.Color:
                output.AddColor(CssPropertyId.Color, attribute.Value);
                return true;
            case HtmlAttribute.Face:
                output.AddText(CssPropertyId.FontFamily, attribute.Value);
                return true;
            default:
                return false;
        }
    }

    // The size is a step from 1 to 7.
    private static CssValueKeyword GetFontSize(int size)
    {
        return size switch
        {
            1 => CssValueKeyword.XSmall,
            2 => CssValueKeyword.Small,
            3 => CssValueKeyword.Medium,
            4 => CssValueKeyword.Large,
            5 => CssValueKeyword.XLarge,
            6 => CssValueKeyword.XxLarge,
            _ => CssValueKeyword.WebkitXxxLarge,
        };
    }

    private static bool AddImageAttribute(HtmlElement element, ElementAttribute attribute, DeclarationBuilder output)
    {
        switch (attribute.Name.Attribute)
        {
            case HtmlAttribute.Border:
                AddImageBorder(attribute.Value, output);
                return true;
            case HtmlAttribute.Align:
                AddImageAlignment(attribute.Value, output);
                return true;
            case HtmlAttribute.Valign:
                output.AddText(CssPropertyId.VerticalAlign, attribute.Value);
                return true;
            default:
                return AddSize(element, attribute, output) || AddSpace(attribute, output);
        }
    }

    private static void AddImageBorder(string value, DeclarationBuilder output)
    {
        output.AddBorderWidth(CssNumericValue.Create(ReadBorderWidth(value, 0), CssUnit.Pixel));
        output.AddBorderStyle(CssValueKeyword.Solid);
    }

    // An image on the left or on the right floats. All other words place it on the line.
    private static void AddImageAlignment(string value, DeclarationBuilder output)
    {
        switch (AsciiLetters.ToLower(value))
        {
            case Left:
                output.Add(CssPropertyId.Float, CssValueKeyword.Left);
                output.Add(CssPropertyId.VerticalAlign, CssValueKeyword.Top);
                break;
            case Right:
                output.Add(CssPropertyId.Float, CssValueKeyword.Right);
                output.Add(CssPropertyId.VerticalAlign, CssValueKeyword.Top);
                break;
            case "absmiddle":
            case "abscenter":
                output.Add(CssPropertyId.VerticalAlign, CssValueKeyword.Middle);
                break;
            case "absbottom":
                output.Add(CssPropertyId.VerticalAlign, CssValueKeyword.Bottom);
                break;
            case "top":
                output.Add(CssPropertyId.VerticalAlign, CssValueKeyword.Top);
                break;
            case Middle:
            case Center:
                output.Add(CssPropertyId.VerticalAlign, CssValueKeyword.WebkitBaselineMiddle);
                break;
            case "bottom":
                output.Add(CssPropertyId.VerticalAlign, CssValueKeyword.Baseline);
                break;
            case "texttop":
                output.Add(CssPropertyId.VerticalAlign, CssValueKeyword.TextTop);
                break;
        }
    }

    private static bool AddSize(HtmlElement element, ElementAttribute attribute, DeclarationBuilder output)
    {
        switch (attribute.Name.Attribute)
        {
            case HtmlAttribute.Width:
                output.AddLength(CssPropertyId.Width, attribute.Value);
                break;
            case HtmlAttribute.Height:
                output.AddLength(CssPropertyId.Height, attribute.Value);
                break;
            default:
                return false;
        }

        output.AddAspectRatio(element.GetAttribute(HtmlAttribute.Width), element.GetAttribute(HtmlAttribute.Height));
        return true;
    }

    private static bool AddSpace(ElementAttribute attribute, DeclarationBuilder output)
    {
        switch (attribute.Name.Attribute)
        {
            case HtmlAttribute.Vspace:
                output.AddLength(CssPropertyId.MarginTop, attribute.Value);
                output.AddLength(CssPropertyId.MarginBottom, attribute.Value);
                return true;
            case HtmlAttribute.Hspace:
                output.AddLength(CssPropertyId.MarginLeft, attribute.Value);
                output.AddLength(CssPropertyId.MarginRight, attribute.Value);
                return true;
            default:
                return false;
        }
    }

    // Only a button with an image has a size and a border.
    private static bool AddInputAttribute(InputElement element, ElementAttribute attribute, DeclarationBuilder output)
    {
        var isImage = element.FieldKind is FieldKind.Image;
        switch (attribute.Name.Attribute)
        {
            case HtmlAttribute.Border when isImage:
                AddImageBorder(attribute.Value, output);
                return true;
            case HtmlAttribute.Align when isImage:
                AddImageAlignment(attribute.Value, output);
                return true;
            case HtmlAttribute.Width when isImage:
            case HtmlAttribute.Height when isImage:
                return AddSize(element, attribute, output);
            case HtmlAttribute.Align:
            case HtmlAttribute.Width:
            case HtmlAttribute.Height:
                return true;
            default:
                return AddSpace(attribute, output);
        }
    }

    private static bool AddBodyAttribute(ElementAttribute attribute, DeclarationBuilder output)
    {
        var value = attribute.Value;
        switch (attribute.Name.Attribute)
        {
            case HtmlAttribute.Background:
                output.AddBackgroundImage(value);
                return true;
            case HtmlAttribute.Bgcolor:
                output.AddColor(CssPropertyId.BackgroundColor, value);
                return true;
            case HtmlAttribute.Text:
                output.AddColor(CssPropertyId.Color, value);
                return true;
            case HtmlAttribute.Marginwidth:
            case HtmlAttribute.Leftmargin:
                output.AddNumber(CssPropertyId.MarginRight, value);
                output.AddNumber(CssPropertyId.MarginLeft, value);
                return true;
            case HtmlAttribute.Marginheight:
            case HtmlAttribute.Topmargin:
                output.AddNumber(CssPropertyId.MarginBottom, value);
                output.AddNumber(CssPropertyId.MarginTop, value);
                return true;
            default:
                return false;
        }
    }

    private static bool AddLineAttribute(HtmlElement element, ElementAttribute attribute, DeclarationBuilder output)
    {
        var value = attribute.Value;
        switch (attribute.Name.Attribute)
        {
            case HtmlAttribute.Align:
                AddLineMargin(CssPropertyId.MarginLeft, IsWord(value, Left), output);
                AddLineMargin(CssPropertyId.MarginRight, IsWord(value, Right), output);
                return true;
            case HtmlAttribute.Width:
                output.AddLength(CssPropertyId.Width, value);
                return true;
            case HtmlAttribute.Color:
                output.AddBorderStyle(CssValueKeyword.Solid);
                output.AddBorderColor(value);
                output.AddColor(CssPropertyId.BackgroundColor, value);
                return true;
            case HtmlAttribute.Noshade:
                if (!element.HasAttribute(HtmlAttribute.Color))
                {
                    var color = new CssColorValue(CssColor.CreateFromBytes(DarkGray));
                    output.AddBorderStyle(CssValueKeyword.Solid);
                    output.AddBorderColor(color);
                    output.Add(CssPropertyId.BackgroundColor, color);
                }

                return true;
            case HtmlAttribute.Size:
                var size = NumberRules.ParseInteger(value) ?? 0;
                if (size <= 1)
                {
                    output.AddPixels(CssPropertyId.BorderBottomWidth, 0);
                }
                else
                {
                    output.AddPixels(CssPropertyId.Height, size - LineBorders);
                }

                return true;
            default:
                return false;
        }
    }

    private static void AddLineMargin(CssPropertyId property, bool isZero, DeclarationBuilder output)
    {
        if (isZero)
        {
            output.AddPixels(property, 0);
        }
        else
        {
            output.Add(property, CssValueKeyword.Auto);
        }
    }

    // The name of the counter style, or null for an unknown value.
    private static string? FindMarker(HtmlTag tag, string value)
    {
        var letter = value switch
        {
            "a" => "lower-alpha",
            "A" => "upper-alpha",
            "i" => "lower-roman",
            "I" => "upper-roman",
            "1" => "decimal",
            _ => null,
        };
        var word = AsciiLetters.ToLower(value);
        var symbol = word is "disc" or "circle" or "square" or "none"
            ? word
            : null;
        return tag switch
        {
            HtmlTag.Ol => letter,
            HtmlTag.Ul => symbol,
            _ => letter ?? symbol,
        };
    }

    private static void AddWrapping(CssValueKeyword wrapping, DeclarationBuilder output)
    {
        output.Add(CssPropertyId.WhiteSpaceCollapse, CssValueKeyword.Preserve);
        output.Add(CssPropertyId.TextWrapMode, wrapping);
    }

    private static void AddFieldWrapping(string value, DeclarationBuilder output)
    {
        if (IsWord(value, "off"))
        {
            AddWrapping(CssValueKeyword.Nowrap, output);
            output.Add(CssPropertyId.OverflowWrap, CssValueKeyword.Normal);
        }
        else
        {
            AddWrapping(CssValueKeyword.Wrap, output);
            output.Add(CssPropertyId.OverflowWrap, CssValueKeyword.BreakWord);
        }
    }

    private static bool AddFrameAttribute(ElementAttribute attribute, DeclarationBuilder output)
    {
        switch (attribute.Name.Attribute)
        {
            case HtmlAttribute.Width:
                output.AddLength(CssPropertyId.Width, attribute.Value);
                return true;
            case HtmlAttribute.Height:
                output.AddLength(CssPropertyId.Height, attribute.Value);
                return true;
            case HtmlAttribute.Align:
                AddImageAlignment(attribute.Value, output);
                return true;
            case HtmlAttribute.Frameborder:
                if ((NumberRules.ParseInteger(attribute.Value) ?? 0) == 0)
                {
                    output.AddBorderWidth(CssNumericValue.Create(0, CssUnit.Pixel));
                }

                return true;
            default:
                return false;
        }
    }

    private static bool AddObjectAttribute(HtmlElement element, ElementAttribute attribute, DeclarationBuilder output)
    {
        switch (attribute.Name.Attribute)
        {
            case HtmlAttribute.Width:
                output.AddLength(CssPropertyId.Width, attribute.Value);
                return true;
            case HtmlAttribute.Height:
                output.AddLength(CssPropertyId.Height, attribute.Value);
                return true;
            case HtmlAttribute.Align:
                AddImageAlignment(attribute.Value, output);
                return true;
            case HtmlAttribute.Border when element.Tag is HtmlTag.Object:
                AddImageBorder(attribute.Value, output);
                return true;
            case HtmlAttribute.Hidden when element.Tag is HtmlTag.Embed:
                output.AddPixels(CssPropertyId.Width, 0);
                output.AddPixels(CssPropertyId.Height, 0);
                return true;
            default:
                return AddSpace(attribute, output);
        }
    }

    private static bool AddMarqueeAttribute(ElementAttribute attribute, DeclarationBuilder output)
    {
        switch (attribute.Name.Attribute)
        {
            case HtmlAttribute.Bgcolor:
                output.AddColor(CssPropertyId.BackgroundColor, attribute.Value);
                return true;
            case HtmlAttribute.Width:
                output.AddLength(CssPropertyId.Width, attribute.Value);
                return true;
            case HtmlAttribute.Height:
                output.AddLength(CssPropertyId.Height, attribute.Value);
                return true;
            default:
                return AddSpace(attribute, output);
        }
    }

    // The attributes of a canvas are the size of its image, which CSS can stretch.
    private static void AddCanvasRatio(HtmlElement element, DeclarationBuilder output)
    {
        if (NumberRules.ParseNonNegativeInteger(element.GetAttribute(HtmlAttribute.Width)) is { } width
            && NumberRules.ParseNonNegativeInteger(element.GetAttribute(HtmlAttribute.Height)) is { } height)
        {
            output.AddRatio(width, height);
        }
    }
}
