using System;
using Avalonia.Threading;
using HyperText.Dom.Elements;
using HyperText.Editing.Carets;
using HyperText.Layout.Boxes;
using HyperText.Layout.Forms;
using HyperText.Layout.Geometry;
using HyperText.Painting.Pages;
using InputElement = HyperText.Dom.Elements.InputElement;

namespace HyperText.Controls.Viewer;

// The small buttons in text fields: the arrows beside a number, the cross that clears a search
// field, and the triangle that opens suggestions
public sealed partial class HtmlViewer
{
    // While the user presses an arrow, the number goes on after the first delay. The times are
    // those of scroll bars.
    private static readonly TimeSpan FirstStepDelay = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan StepInterval = TimeSpan.FromMilliseconds(50);

    private readonly DispatcherTimer _stepTimer = new();

    // The name of the button that the user presses, or null
    private string? _pressedButton;

    // The direction of the pressed arrow
    private int _stepDirection;

    // The name of the part of a field at a place, or null
    private static string? FindPartName(PageHit hit)
    {
        var node = hit.Node;
        while (node is LayoutText or { PseudoElement: not null })
        {
            if (node is LayoutContainer { PartName: { } name })
            {
                return name;
            }

            node = node.Parent;
        }

        return null;
    }

    private static LayoutContainer? FindPart(LayoutNode? node, string name)
    {
        if (node is not LayoutContainer container)
        {
            return null;
        }

        if (container.PartName == name)
        {
            return container;
        }

        foreach (var child in container.Children)
        {
            if (FindPart(child, name) is { } part)
            {
                return part;
            }
        }

        return null;
    }

    // The place of a part on the page, or null if the field lacks it
    private PhysicalRect? FindPartArea(HtmlElement field, string name)
    {
        return CurrentPage is { } page && FindPart(page.Text.FindBox(field), name) is LayoutBlock part && CaretFinder.FindBox(page.Root, part) is { } box
            ? new PhysicalRect(box.Offset, box.Fragment.Size)
            : null;
    }

    // The result is false if the user has pressed the text or another part of the field.
    private bool PressFieldButton(HtmlElement field, PageHit hit)
    {
        switch (FindPartName(hit))
        {
            case PartNames.SpinButton:
                _pressedButton = PartNames.SpinButton;
                _stepDirection = IsAtIncrease(hit)
                    ? 1
                    : -1;
                Step();
                _stepTimer.Interval = FirstStepDelay;
                _stepTimer.Start();
                return true;
            case PartNames.SearchCancelButton:
                _pressedButton = PartNames.SearchCancelButton;
                return true;
            case PartNames.PickerIndicator when field is InputElement { DataList: not null } input && _fieldEditor is not null:
                _pressedButton = PartNames.PickerIndicator;
                OpenSuggestions(input);
                return true;
            default:
                return false;
        }
    }

    private void ReleaseFieldButton(PageHit? hit)
    {
        var button = _pressedButton;
        EndFieldButton();
        if (button is PartNames.SearchCancelButton && hit is { } place && FindPartName(place) == button)
        {
            UseText(static editor => editor.ReplaceText(""));
        }
    }

    private void EndFieldButton()
    {
        _pressedButton = null;
        _stepTimer.Stop();
    }

    private void RepeatStep()
    {
        _stepTimer.Interval = StepInterval;
        Step();
    }

    private void Step()
    {
        var direction = _stepDirection;
        UseText(editor => editor.Step(direction));
    }
}
