using System;
using System.Collections.Immutable;
using Avalonia.Input;
using HyperText.Controls.Fields;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using InputElement = HyperText.Dom.Elements.InputElement;

namespace HyperText.Controls.Viewer;

// The suggestions of the element "datalist" for a text field
public sealed partial class HtmlViewer
{
    private const char AddressSeparator = ',';

    // A field can contain several mail addresses, and a suggestion only replaces the last one.
    private static int FindSuggestionStart(InputElement input)
    {
        return input is { FieldKind: FieldKind.MailAddress, IsMultiple: true }
            ? input.VisibleText.LastIndexOf(AddressSeparator) + 1
            : 0;
    }

    // As in Chrome, a suggestion fits if its value or its label contains the text of the field.
    private static ImmutableArray<ListChoice> FindSuggestions(InputElement input)
    {
        var choices = ImmutableArray.CreateBuilder<ListChoice>();
        if (input.DataList is not { } list)
        {
            return [];
        }

        var text = input.VisibleText[FindSuggestionStart(input)..].Trim();
        foreach (var element in list.Options)
        {
            if (element is not OptionElement { IsActuallyDisabled: false } option
                || option.Value.Length == 0
                || FieldRules.Sanitize(input.FieldKind, option.Value) != option.Value)
            {
                continue;
            }

            if (option.Value.Contains(text, StringComparison.CurrentCultureIgnoreCase) || option.Label.Contains(text, StringComparison.CurrentCultureIgnoreCase))
            {
                choices.Add(ListChoice.CreateSuggestion(option));
            }
        }

        return choices.DrainToImmutable();
    }

    private void OpenSuggestions(InputElement input)
    {
        CloseList();
        if (_fieldEditor is { IsEditable: true })
        {
            ShowList(input, FindSuggestions(input), null, false, option => ChooseSuggestion(input, option));
        }
    }

    // The user has changed the text, so other suggestions fit.
    private void UpdateSuggestions()
    {
        if (_fieldEditor?.Field is InputElement { DataList: not null } input)
        {
            OpenSuggestions(input);
        }
    }

    private void ChooseSuggestion(InputElement input, OptionElement option)
    {
        CloseList();
        var text = input.VisibleText[..FindSuggestionStart(input)] + option.Value;
        UseText(editor =>
        {
            var isDone = editor.ReplaceText(text);
            editor.Complete();
            return isDone;
        });
    }

    // While suggestions are visible, some keys belong to them. All others still change the text.
    private bool ProcessSuggestionKey(ListPopup popup, KeyEventArgs e)
    {
        if (e.KeyModifiers is not KeyModifiers.None)
        {
            return false;
        }

        switch (e.Key)
        {
            case Key.Up or Key.Down or Key.PageUp or Key.PageDown:
                return popup.Move(e.Key);
            case Key.Escape:
                CloseList();
                return true;
            case Key.Enter when popup.Current is { } option && _fieldEditor?.Field is InputElement input:
                ChooseSuggestion(input, option);
                return true;
            case Key.Enter or Key.Tab:
                CloseList();
                return false;
            default:
                return false;
        }
    }
}
