using HyperText.Css;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Style.Cascade;

namespace HyperText.Style.Attributes;

// The attributes of tables. Some of them have an effect on all cells.
internal static partial class LegacyAttributes
{
    private const int MaximumPadding = ushort.MaxValue;

    // What the attributes of a table mean for the cells inside. The result depends only on these
    // attributes.
    public static StyleBlock? CreateCellBlock(TableElement table)
    {
        var output = new DeclarationBuilder();
        switch (GetRules(table))
        {
            case "all":
                AddCellBorder(CssValueKeyword.Solid, output);
                break;
            case "cols":
                AddLine(CssPropertyId.BorderLeftWidth, CssPropertyId.BorderLeftStyle, output);
                AddLine(CssPropertyId.BorderRightWidth, CssPropertyId.BorderRightStyle, output);
                output.AddBorderColor(CssKeywordValue.Create(CssValueKeyword.Inherit));
                break;
            case "rows":
                AddLine(CssPropertyId.BorderTopWidth, CssPropertyId.BorderTopStyle, output);
                AddLine(CssPropertyId.BorderBottomWidth, CssPropertyId.BorderBottomStyle, output);
                output.AddBorderColor(CssKeywordValue.Create(CssValueKeyword.Inherit));
                break;
            case null when GetBorderWidth(table) > 0:
                var cellBorder = HasBorderColor(table)
                    ? CssValueKeyword.Solid
                    : CssValueKeyword.Inset;
                AddCellBorder(cellBorder, output);
                break;
        }

        var padding = GetCellPadding(table);
        if (padding > 0)
        {
            output.AddPixels(CssPropertyId.PaddingTop, padding);
            output.AddPixels(CssPropertyId.PaddingRight, padding);
            output.AddPixels(CssPropertyId.PaddingBottom, padding);
            output.AddPixels(CssPropertyId.PaddingLeft, padding);
        }

        return output.ToBlock();
    }

    // The attribute "rules=groups" draws lines around groups of rows and columns.
    public static StyleBlock? CreateGroupBlock(TableElement table, bool isColumnGroup)
    {
        if (GetRules(table) is not "groups")
        {
            return null;
        }

        var output = new DeclarationBuilder();
        if (isColumnGroup)
        {
            AddLine(CssPropertyId.BorderLeftWidth, CssPropertyId.BorderLeftStyle, output);
            AddLine(CssPropertyId.BorderRightWidth, CssPropertyId.BorderRightStyle, output);
        }
        else
        {
            AddLine(CssPropertyId.BorderTopWidth, CssPropertyId.BorderTopStyle, output);
            AddLine(CssPropertyId.BorderBottomWidth, CssPropertyId.BorderBottomStyle, output);
        }

        return output.ToBlock();
    }

    private static bool AddTableAttribute(ElementAttribute attribute, DeclarationBuilder output)
    {
        var value = attribute.Value;
        switch (attribute.Name.Attribute)
        {
            case HtmlAttribute.Width:
                output.AddLength(CssPropertyId.Width, value, allowsZero: false);
                return true;
            case HtmlAttribute.Height:
                output.AddLength(CssPropertyId.Height, value);
                return true;
            case HtmlAttribute.Border:
                output.AddBorderWidth(CssNumericValue.Create(ReadBorderWidth(value, 1), CssUnit.Pixel));
                return true;
            case HtmlAttribute.Bordercolor:
                output.AddBorderColor(value);
                return true;
            case HtmlAttribute.Bgcolor:
                output.AddColor(CssPropertyId.BackgroundColor, value);
                return true;
            case HtmlAttribute.Background:
                output.AddBackgroundImage(value);
                return true;
            case HtmlAttribute.Valign:
                output.AddText(CssPropertyId.VerticalAlign, value);
                return true;
            case HtmlAttribute.Cellspacing:
                output.AddLength(CssPropertyId.WebkitBorderHorizontalSpacing, value, allowsPercentage: false);
                output.AddLength(CssPropertyId.WebkitBorderVerticalSpacing, value, allowsPercentage: false);
                return true;
            case HtmlAttribute.Align when IsWord(value, Center):
                output.Add(CssPropertyId.MarginInlineStart, CssValueKeyword.Auto);
                output.Add(CssPropertyId.MarginInlineEnd, CssValueKeyword.Auto);
                return true;
            case HtmlAttribute.Align:
                output.AddText(CssPropertyId.Float, value);
                return true;
            case HtmlAttribute.Rules:
                if (ReadRules(value) is not null)
                {
                    output.Add(CssPropertyId.BorderCollapse, CssValueKeyword.Collapse);
                }

                return true;
            case HtmlAttribute.Frame:
                AddFrame(value, output);
                return true;
            default:
                return false;
        }
    }

    // The attributes that rows, cells, columns and their groups have in common
    private static bool AddTablePartAttribute(ElementAttribute attribute, DeclarationBuilder output)
    {
        var value = attribute.Value;
        switch (attribute.Name.Attribute)
        {
            case HtmlAttribute.Bgcolor:
                output.AddColor(CssPropertyId.BackgroundColor, value);
                return true;
            case HtmlAttribute.Background:
                output.AddBackgroundImage(value);
                return true;
            case HtmlAttribute.Valign:
                output.AddText(CssPropertyId.VerticalAlign, value);
                return true;
            case HtmlAttribute.Align when IsWord(value, "absmiddle"):
                output.Add(CssPropertyId.TextAlign, CssValueKeyword.Center);
                return true;
            case HtmlAttribute.Align:
                AddBlockAlignment(value, output);
                return true;
            case HtmlAttribute.Height:
                output.AddLength(CssPropertyId.Height, value);
                return true;
            default:
                return false;
        }
    }

    private static bool AddCellAttribute(ElementAttribute attribute, DeclarationBuilder output)
    {
        var value = attribute.Value;
        switch (attribute.Name.Attribute)
        {
            case HtmlAttribute.Nowrap:
                output.Add(CssPropertyId.WhiteSpaceCollapse, CssValueKeyword.Collapse);
                output.Add(CssPropertyId.TextWrapMode, CssValueKeyword.Nowrap);
                return true;
            case HtmlAttribute.Width:
                output.AddLength(CssPropertyId.Width, value, allowsZero: false);
                return true;
            case HtmlAttribute.Height:
                output.AddLength(CssPropertyId.Height, value, allowsZero: false);
                return true;
            default:
                return AddTablePartAttribute(attribute, output);
        }
    }

    // This depends on several attributes, so it comes after all of them.
    private static void AddTableBorder(TableElement table, DeclarationBuilder output)
    {
        if (table.GetAttribute(HtmlAttribute.Frame) is { } frame && ReadFrame(frame) is not null)
        {
            return;
        }

        if (GetBorderWidth(table) > 0)
        {
            var tableBorder = HasBorderColor(table)
                ? CssValueKeyword.Solid
                : CssValueKeyword.Outset;
            output.AddBorderStyle(tableBorder);
        }
        else if (GetRules(table) is not null)
        {
            // A hidden border wins against the lines of the cells.
            output.AddBorderStyle(CssValueKeyword.Hidden);
        }
    }

    private static void AddFrame(string value, DeclarationBuilder output)
    {
        if (ReadFrame(value) is not { } sides)
        {
            return;
        }

        output.AddBorderWidth(CssKeywordValue.Create(CssValueKeyword.Thin));
        AddSide(CssPropertyId.BorderTopStyle, 't');
        AddSide(CssPropertyId.BorderBottomStyle, 'b');
        AddSide(CssPropertyId.BorderLeftStyle, 'l');
        AddSide(CssPropertyId.BorderRightStyle, 'r');

        void AddSide(CssPropertyId property, char side)
        {
            var sideStyle = sides.Contains(side)
                ? CssValueKeyword.Solid
                : CssValueKeyword.Hidden;
            output.Add(property, sideStyle);
        }
    }

    // The first letters of the sides with a line. The result is null for an unknown word.
    private static string? ReadFrame(string value)
    {
        return AsciiLetters.ToLower(value) switch
        {
            "void" => "",
            "above" => "t",
            "below" => "b",
            "hsides" => "tb",
            "vsides" => "lr",
            "lhs" => "l",
            "rhs" => "r",
            "box" or "border" => "tblr",
            _ => null,
        };
    }

    private static bool HasBorderColor(TableElement table)
    {
        return table.GetAttribute(HtmlAttribute.Bordercolor) is { Length: > 0 };
    }

    private static string? GetRules(TableElement table)
    {
        return table.GetAttribute(HtmlAttribute.Rules) is { } value
            ? ReadRules(value)
            : null;
    }

    private static string? ReadRules(string value)
    {
        var word = AsciiLetters.ToLower(value);
        return word is "none" or "groups" or "rows" or "cols" or "all"
            ? word
            : null;
    }

    private static long GetBorderWidth(TableElement table)
    {
        return table.GetAttribute(HtmlAttribute.Border) is { } value
            ? ReadBorderWidth(value, 1)
            : 0;
    }

    // For a table, an attribute that does not contain a number still means a line.
    private static long ReadBorderWidth(string value, long defaultWidth)
    {
        return NumberRules.ParseNonNegativeInteger(value) ?? defaultWidth;
    }

    private static long GetCellPadding(TableElement table)
    {
        return table.GetAttribute(HtmlAttribute.Cellpadding) is { Length: > 0 } value
            ? long.Clamp(NumberRules.ParseInteger(value) ?? 0, 0, MaximumPadding)
            : 1;
    }

    private static void AddCellBorder(CssValueKeyword style, DeclarationBuilder output)
    {
        output.AddBorderWidth(CssNumericValue.Create(1, CssUnit.Pixel));
        output.AddBorderStyle(style);
        output.AddBorderColor(CssKeywordValue.Create(CssValueKeyword.Inherit));
    }

    private static void AddLine(CssPropertyId width, CssPropertyId style, DeclarationBuilder output)
    {
        output.Add(width, CssValueKeyword.Thin);
        output.Add(style, CssValueKeyword.Solid);
    }
}
