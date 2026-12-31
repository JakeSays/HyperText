using System;
using HyperText.Css;
using HyperText.Css.Selectors;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Style.Selectors;
using HyperText.Style.Values;

namespace HyperText.Style;

// Decides whether the theme draws a control, or only the style sheets do.
internal static class ControlTheme
{
    // The appearance for "appearance: auto". It is "None" for all elements that are not controls.
    public static ControlAppearance FindUsual(Element element)
    {
        return element switch
        {
            ButtonElement => ControlAppearance.Button,
            MeterElement => ControlAppearance.Meter,
            ProgressElement => ControlAppearance.ProgressBar,
            TextAreaElement => ControlAppearance.TextArea,
            SelectElement select => select.IsMultiple || select.Size > 1
                ? ControlAppearance.ListBox
                : ControlAppearance.MenuList,
            InputElement input => FindUsual(input.FieldKind),
            _ => ControlAppearance.None,
        };
    }

    // The appearance after the property and the other styles of the document. A document that
    // defines the border or the background of a button also expects that the theme does not draw
    // another one.
    public static ControlAppearance FindActual(StyleBuilder builder, Element element)
    {
        var appearance = FindRequested(builder.Rare.Appearance, element);
        var isStyled = appearance switch
        {
            ControlAppearance.Button or
            ControlAppearance.PushButton or
            ControlAppearance.ColorButton or
            ControlAppearance.ProgressBar or
            ControlAppearance.Meter => builder.HasAuthorBox,
            ControlAppearance.MenuList or
            ControlAppearance.SearchField or
            ControlAppearance.TextArea or
            ControlAppearance.TextField => builder.HasAuthorBox || builder.Effect.BoxShadow is not CssKeywordValue { Keyword: CssValueKeyword.None },
            _ => false,
        };
        if (!isStyled)
        {
            return appearance;
        }

        return appearance is ControlAppearance.MenuList
            ? ControlAppearance.MenuListButton
            : ControlAppearance.None;
    }

    // The same for a part of a form field, whose style sheet contains "appearance: auto".
    public static ControlAppearance FindPart(StyleBuilder builder, CssPseudoElement part, string name, Element element)
    {
        if (part is CssPseudoElement.FileSelectorButton)
        {
            return builder.HasAuthorBox
                ? ControlAppearance.None
                : ControlAppearance.PushButton;
        }

        if (ScrollControl.IsButton(part))
        {
            return builder.HasAuthorBox
                ? ControlAppearance.None
                : ControlAppearance.Button;
        }

        return name switch
        {
            "-webkit-slider-thumb" => ControlAppearance.SliderThumb,
            "-webkit-search-cancel-button" => ControlAppearance.SearchCancelButton,
            "-webkit-inner-spin-button" => ControlAppearance.SpinButton,
            "-webkit-calendar-picker-indicator" => element is InputElement { FieldKind: FieldKind.Time }
                ? ControlAppearance.ClockButton
                : ControlAppearance.CalendarButton,
            _ => ControlAppearance.None,
        };
    }

    private static ControlAppearance FindRequested(CssValueKeyword appearance, Element element)
    {
        var usual = FindUsual(element);
        switch (appearance)
        {
            case CssValueKeyword.None:
            case CssValueKeyword.BaseSelect when element is SelectElement:
                return ControlAppearance.None;
            case CssValueKeyword.Button when usual is ControlAppearance.PushButton or ControlAppearance.ColorButton:
                return ControlAppearance.Button;
            case CssValueKeyword.MenulistButton when usual is ControlAppearance.MenuList:
                return ControlAppearance.MenuListButton;
            case CssValueKeyword.Textfield when usual is ControlAppearance.SearchField:
                return ControlAppearance.TextField;
            default:
                // All other words have the same meaning as "auto".
                return usual;
        }
    }

    private static ControlAppearance FindUsual(FieldKind kind)
    {
        switch (kind)
        {
            case FieldKind.Hidden:
            case FieldKind.Image:
            case FieldKind.File:
                return ControlAppearance.None;
            case FieldKind.Submit:
            case FieldKind.Reset:
            case FieldKind.Button:
                return ControlAppearance.PushButton;
            case FieldKind.Color:
                return ControlAppearance.ColorButton;
            case FieldKind.CheckBox:
                return ControlAppearance.CheckBox;
            case FieldKind.RadioButton:
                return ControlAppearance.RadioButton;
            case FieldKind.Range:
                return ControlAppearance.Slider;
            case FieldKind.Search:
                return ControlAppearance.SearchField;
            case FieldKind.Text:
            case FieldKind.Telephone:
            case FieldKind.Uri:
            case FieldKind.MailAddress:
            case FieldKind.Password:
            case FieldKind.Number:
            case FieldKind.Date:
            case FieldKind.Month:
            case FieldKind.Week:
            case FieldKind.Time:
            case FieldKind.LocalDateTime:
                return ControlAppearance.TextField;
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "The type of the field is not defined.");
        }
    }
}
