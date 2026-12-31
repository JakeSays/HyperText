using System;
using System.Collections.Generic;
using System.Text;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Dom.Popovers;

namespace HyperText.Dom;

// The state of form fields and other elements that the markup only describes at the beginning.
public sealed partial class Document
{
    private bool _isMoving;

    /// <summary>The program that displays the document, or null.</summary>
    public DocumentHost? Host { get; set; }

    // Whether there was ever such an element. Most documents lack all of them, so their changes
    // stay fast.
    internal bool HasRadioButtons { get; set; }

    internal bool HasSelects { get; set; }

    internal bool HasDetails { get; set; }

    // The popovers and dialog boxes that are in front of the document.
    internal OpenElements OpenElements { get; } = new();

    // Finds an encoding by its label in the markup. All encodings of the web are in the project of
    // the parser.
    internal Func<string, Encoding?> EncodingFinder { get; set; } = _ => null;

    // Turns a text into a valid value for a field with the type "color". The style engine supplies
    // this function, because the parser for CSS is in another project. Until then, only colors such
    // as "#ff0000" are valid.
    internal Func<InputElement, string, string>? ColorFormatter { get; set; }

    // A node that moves inside of its tree keeps the focus, and a popover or a dialog box stays
    // open.
    internal void BeginMove()
    {
        _isMoving = true;
    }

    internal void EndMove()
    {
        _isMoving = false;
    }

    private void UpdateStateAfterInsertion(ContainerNode parent, ReadOnlySpan<Node> nodes)
    {
        if (HasRadioButtons)
        {
            RadioGroups.UpdateAfterInsertion(nodes);
        }

        if (HasSelects && SelectElement.FindAround(parent) is { } select)
        {
            select.UpdateAfterInsertion(nodes);
        }

        if (HasDetails)
        {
            CloseSurplusDetails(nodes);
        }
    }

    private void UpdateStateAfterRemoval(ContainerNode parent, ReadOnlySpan<Node> nodes)
    {
        if (!_isMoving)
        {
            ForgetRemovedFocus(nodes);
            if (OpenElements.TopLayer.Count > 0)
            {
                CloseRemovedElements();
            }
        }

        // After the end of the connection to its form, a radio button can belong to another group.
        if (HasRadioButtons && HasParserForms)
        {
            RadioGroups.UpdateAfterInsertion(nodes);
        }

        if (HasSelects && SelectElement.FindAround(parent) is { } select)
        {
            select.UpdateAfterRemoval();
        }
    }

    // Only one of the details with the same name can be open.
    private static void CloseSurplusDetails(ReadOnlySpan<Node> nodes)
    {
        var added = new List<DetailsElement>();
        foreach (var node in nodes)
        {
            foreach (var item in new NodesWithShadows(node))
            {
                if (item is DetailsElement details)
                {
                    added.Add(details);
                }
            }
        }

        foreach (var details in DetailsElement.FindSurplus(added))
        {
            details.IsOpen = false;
        }
    }

    private void CloseRemovedElements()
    {
        // Closing one element can close others, so this is a copy.
        foreach (var element in OpenElements.TopLayer.ToArray())
        {
            if (element.IsConnected)
            {
                continue;
            }

            PopoverRules.Hide(element, false, false, null);
            (element as DialogElement)?.ForgetModalState();
        }
    }
}
