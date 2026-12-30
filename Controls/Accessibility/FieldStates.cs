using System;
using System.Globalization;
using System.Linq;
using Avalonia.Automation;
using Avalonia.Automation.Provider;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;

namespace HyperText.Controls.Accessibility;

// The state of form fields and of elements that look like them.
internal static class FieldStates
{
    private const string TrueText = "true";
    private const double DefaultMaximum = 100;

    public static ToggleState FindToggleState(Element element)
    {
        if (element is InputElement { FieldKind: FieldKind.CheckBox or FieldKind.RadioButton } input)
        {
            if (input.IsIndeterminate)
            {
                return ToggleState.Indeterminate;
            }

            return input.IsChecked
                ? ToggleState.On
                : ToggleState.Off;
        }

        return element.AriaChecked?.ToLowerInvariant() switch
        {
            TrueText => ToggleState.On,
            "mixed" => ToggleState.Indeterminate,
            _ => ToggleState.Off,
        };
    }

    public static bool IsSelected(Element element)
    {
        return element switch
        {
            OptionElement option => option.IsSelected,
            InputElement input => input.IsChecked,
            _ => IsTrue(element, HtmlAttribute.AriaSelected) || IsTrue(element, HtmlAttribute.AriaChecked),
        };
    }

    // The state of the element around a summary, or null if nothing can expand
    public static ExpandCollapseState? FindExpandState(Element element)
    {
        var details = element is HtmlElement { IsDetailsSummary: true }
            ? element.Parent as DetailsElement
            : element as DetailsElement;
        if (details is not null)
        {
            return details.IsOpen
                ? ExpandCollapseState.Expanded
                : ExpandCollapseState.Collapsed;
        }

        if (!element.HasAttribute(HtmlAttribute.AriaExpanded))
        {
            return null;
        }

        return IsTrue(element, HtmlAttribute.AriaExpanded)
            ? ExpandCollapseState.Expanded
            : ExpandCollapseState.Collapsed;
    }

    // The text in a field, or null if the element does not have a value.
    public static string? FindValue(Element? element)
    {
        const char PasswordCharacter = '\u2022';
        return element switch
        {
            null => null,
            InputElement { FieldKind: FieldKind.Password } input => new string(PasswordCharacter, input.Value.Length),
            TextFieldElement field => field.Value,
            SelectElement select => string.Join(", ", select.SelectedOptions.Cast<OptionElement>().Select(static option => option.Label)),
            MeterElement or ProgressElement when element.HasAttribute(HtmlAttribute.Value) => FindNumber(element).ToString(CultureInfo.CurrentCulture),
            _ => element.AriaValueText ?? element.AriaValueNow,
        };
    }

    public static double FindNumber(Element element)
    {
        return element switch
        {
            MeterElement meter => meter.Value,
            ProgressElement progress => progress.Value,
            InputElement input => ParseNumber(input.Value) ?? 0,
            _ => ParseNumber(element.AriaValueNow) ?? 0,
        };
    }

    public static double FindMinimum(Element element)
    {
        return element switch
        {
            MeterElement meter => meter.Minimum,
            ProgressElement => 0,
            InputElement => ParseNumber(element.GetAttribute(HtmlAttribute.Min)) ?? 0,
            _ => ParseNumber(element.AriaValueMinimum) ?? 0,
        };
    }

    public static double FindMaximum(Element element)
    {
        return element switch
        {
            MeterElement meter => meter.Maximum,
            ProgressElement progress => progress.Maximum,
            InputElement => ParseNumber(element.GetAttribute(HtmlAttribute.Max)) ?? DefaultMaximum,
            _ => ParseNumber(element.AriaValueMaximum) ?? DefaultMaximum,
        };
    }

    private static bool IsTrue(Element element, HtmlAttribute attribute)
    {
        return string.Equals(element.GetAttribute(attribute), TrueText, StringComparison.OrdinalIgnoreCase);
    }

    private static double? ParseNumber(string? text)
    {
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number)
            ? number
            : null;
    }
}
