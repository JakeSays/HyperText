using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.MathMl;
using HyperText.Dom.Svg;
using HyperText.Style.Cascade;

namespace HyperText.Style.Attributes;

// Translates old attributes such as "bgcolor" and "cellpadding" into declarations. The rules are in the section "Rendering" of
// the HTML Standard. Mail uses these attributes very often.
//
// The other files contain tables ("Tables"), elements that have attributes of their own ("Elements"), and the attributes of
// SVG and MathML ("Foreign").
internal static partial class LegacyAttributes
{
    private const string Middle = "middle";
    private const string Center = "center";
    private const string Left = "left";
    private const string Right = "right";

    // The result is null if none of the attributes has an effect. It depends only on the name and the attributes, so that all
    // elements with the same ones can share it.
    public static StyleBlock? CreateBlock(Element element)
    {
        var output = new DeclarationBuilder();
        foreach (var attribute in element.Attributes.Entries)
        {
            switch (element)
            {
                case HtmlElement htmlElement:
                    if (!AddElementAttribute(htmlElement, attribute, output))
                    {
                        AddCommonAttribute(htmlElement, attribute, output);
                    }

                    break;
                case SvgElement:
                    AddSvgAttribute(element, attribute, output);
                    break;
                case MathMlElement:
                    AddMathMlAttribute(element, attribute, output);
                    break;
            }
        }

        if (element is TableElement table)
        {
            AddTableBorder(table, output);
        }

        return output.ToBlock();
    }

    // The attributes that every HTML element can have
    private static void AddCommonAttribute(HtmlElement element, ElementAttribute attribute, DeclarationBuilder output)
    {
        var value = attribute.Value;
        switch (attribute.Name.Attribute)
        {
            case HtmlAttribute.Align:
                var alignment = IsWord(value, Middle)
                    ? Center
                    : value;
                output.AddText(CssPropertyId.TextAlign, alignment);
                break;
            case HtmlAttribute.Hidden:
                if (IsWord(value, "until-found"))
                {
                    output.Add(CssPropertyId.ContentVisibility, CssValueKeyword.Hidden);
                }
                else
                {
                    output.Add(CssPropertyId.Display, CssValueKeyword.None);
                }

                break;
            case HtmlAttribute.Dir:
                AddDirection(element, value, output);
                break;
            case HtmlAttribute.Lang:
                AddLanguage(value, output);
                break;
            case HtmlAttribute.Contenteditable:
                AddEditing(value, output);
                break;
            case HtmlAttribute.Draggable:
                AddDragging(value, output);
                break;
            default:
                if (attribute.Name is { LocalName: "lang", NamespaceAddress: NamespaceAddresses.Xml })
                {
                    AddLanguage(value, output);
                }

                break;
        }
    }

    // The value "auto" needs the text of the element, so the style engine adds it separately.
    private static void AddDirection(HtmlElement element, string value, DeclarationBuilder output)
    {
        if (IsWord(value, "ltr"))
        {
            output.Add(CssPropertyId.Direction, CssValueKeyword.Ltr);
        }
        else if (IsWord(value, "rtl"))
        {
            output.Add(CssPropertyId.Direction, CssValueKeyword.Rtl);
        }
        else if (IsWord(value, "auto"))
        {
            if (element.Tag is not (HtmlTag.Bdo or HtmlTag.Textarea or HtmlTag.Pre))
            {
                output.Add(CssPropertyId.UnicodeBidi, CssValueKeyword.Isolate);
            }
        }
        else if (element is BodyElement)
        {
            output.Add(CssPropertyId.Direction, CssValueKeyword.Ltr);
        }
    }

    private static void AddLanguage(string value, DeclarationBuilder output)
    {
        if (value.Length == 0)
        {
            output.Add(CssPropertyId.WebkitLocale, CssValueKeyword.Auto);
        }
        else
        {
            output.Add(CssPropertyId.WebkitLocale, new CssStringValue(value));
        }
    }

    private static void AddEditing(string value, DeclarationBuilder output)
    {
        var isEditable = value.Length == 0 || IsWord(value, "true");
        var isPlainText = IsWord(value, "plaintext-only");
        if (isEditable || isPlainText)
        {
            var userModify = isEditable
                ? CssValueKeyword.ReadWrite
                : CssValueKeyword.ReadWritePlaintextOnly;
            output.Add(CssPropertyId.WebkitUserModify, userModify);
            output.Add(CssPropertyId.OverflowWrap, CssValueKeyword.BreakWord);
            output.Add(CssPropertyId.LineBreak, CssValueKeyword.AfterWhiteSpace);
        }
        else if (IsWord(value, "false"))
        {
            output.Add(CssPropertyId.WebkitUserModify, CssValueKeyword.ReadOnly);
        }
    }

    private static void AddDragging(string value, DeclarationBuilder output)
    {
        if (IsWord(value, "true"))
        {
            output.Add(CssPropertyId.WebkitUserDrag, CssValueKeyword.Element);
            output.Add(CssPropertyId.UserSelect, CssValueKeyword.None);
        }
        else if (IsWord(value, "false"))
        {
            output.Add(CssPropertyId.WebkitUserDrag, CssValueKeyword.None);
        }
    }

    private static bool IsWord(string value, string word)
    {
        return AsciiLetters.AreEqualIgnoringCase(value, word);
    }
}
