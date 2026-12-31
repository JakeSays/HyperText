// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

using System.Collections.Immutable;

namespace HyperText.Dom.CustomElements;

public partial class ElementInternals
{
    /// <summary>The <c>role</c> attribute, or null if it is missing.</summary>
    public string? Role
    {
        get => GetAttribute(HtmlAttribute.Role);
        set => SetOptionalAttribute(HtmlAttribute.Role, value);
    }

    /// <summary>
    /// The element that the <c>aria-activedescendant</c> attribute refers to, or null.
    /// </summary>
    public Element? AriaActiveDescendantElement
    {
        get => GetReference(HtmlAttribute.AriaActivedescendant);
        set => SetReference(HtmlAttribute.AriaActivedescendant, value);
    }

    /// <summary>The <c>aria-atomic</c> attribute, or null if it is missing.</summary>
    public string? AriaAtomic
    {
        get => GetAttribute(HtmlAttribute.AriaAtomic);
        set => SetOptionalAttribute(HtmlAttribute.AriaAtomic, value);
    }

    /// <summary>The <c>aria-autocomplete</c> attribute, or null if it is missing.</summary>
    public string? AriaAutoComplete
    {
        get => GetAttribute(HtmlAttribute.AriaAutocomplete);
        set => SetOptionalAttribute(HtmlAttribute.AriaAutocomplete, value);
    }

    /// <summary>The <c>aria-braillelabel</c> attribute, or null if it is missing.</summary>
    public string? AriaBrailleLabel
    {
        get => GetAttribute(HtmlAttribute.AriaBraillelabel);
        set => SetOptionalAttribute(HtmlAttribute.AriaBraillelabel, value);
    }

    /// <summary>
    /// The <c>aria-brailleroledescription</c> attribute, or null if it is missing.
    /// </summary>
    public string? AriaBrailleRoleDescription
    {
        get => GetAttribute(HtmlAttribute.AriaBrailleroledescription);
        set => SetOptionalAttribute(HtmlAttribute.AriaBrailleroledescription, value);
    }

    /// <summary>The <c>aria-busy</c> attribute, or null if it is missing.</summary>
    public string? AriaBusy
    {
        get => GetAttribute(HtmlAttribute.AriaBusy);
        set => SetOptionalAttribute(HtmlAttribute.AriaBusy, value);
    }

    /// <summary>The <c>aria-checked</c> attribute, or null if it is missing.</summary>
    public string? AriaChecked
    {
        get => GetAttribute(HtmlAttribute.AriaChecked);
        set => SetOptionalAttribute(HtmlAttribute.AriaChecked, value);
    }

    /// <summary>The <c>aria-colcount</c> attribute, or null if it is missing.</summary>
    public string? AriaColumnCount
    {
        get => GetAttribute(HtmlAttribute.AriaColcount);
        set => SetOptionalAttribute(HtmlAttribute.AriaColcount, value);
    }

    /// <summary>The <c>aria-colindex</c> attribute, or null if it is missing.</summary>
    public string? AriaColumnIndex
    {
        get => GetAttribute(HtmlAttribute.AriaColindex);
        set => SetOptionalAttribute(HtmlAttribute.AriaColindex, value);
    }

    /// <summary>The <c>aria-colindextext</c> attribute, or null if it is missing.</summary>
    public string? AriaColumnIndexText
    {
        get => GetAttribute(HtmlAttribute.AriaColindextext);
        set => SetOptionalAttribute(HtmlAttribute.AriaColindextext, value);
    }

    /// <summary>The <c>aria-colspan</c> attribute, or null if it is missing.</summary>
    public string? AriaColumnSpan
    {
        get => GetAttribute(HtmlAttribute.AriaColspan);
        set => SetOptionalAttribute(HtmlAttribute.AriaColspan, value);
    }

    /// <summary>
    /// The elements that the <c>aria-controls</c> attribute refers to, or null if it is missing.
    /// </summary>
    public ImmutableArray<Element>? AriaControlsElements
    {
        get => GetReferences(HtmlAttribute.AriaControls);
        set => SetReferences(HtmlAttribute.AriaControls, value);
    }

    /// <summary>The <c>aria-current</c> attribute, or null if it is missing.</summary>
    public string? AriaCurrent
    {
        get => GetAttribute(HtmlAttribute.AriaCurrent);
        set => SetOptionalAttribute(HtmlAttribute.AriaCurrent, value);
    }

    /// <summary>
    /// The elements that the <c>aria-describedby</c> attribute refers to, or null if it is missing.
    /// </summary>
    public ImmutableArray<Element>? AriaDescribedByElements
    {
        get => GetReferences(HtmlAttribute.AriaDescribedby);
        set => SetReferences(HtmlAttribute.AriaDescribedby, value);
    }

    /// <summary>The <c>aria-description</c> attribute, or null if it is missing.</summary>
    public string? AriaDescription
    {
        get => GetAttribute(HtmlAttribute.AriaDescription);
        set => SetOptionalAttribute(HtmlAttribute.AriaDescription, value);
    }

    /// <summary>
    /// The elements that the <c>aria-details</c> attribute refers to, or null if it is missing.
    /// </summary>
    public ImmutableArray<Element>? AriaDetailsElements
    {
        get => GetReferences(HtmlAttribute.AriaDetails);
        set => SetReferences(HtmlAttribute.AriaDetails, value);
    }

    /// <summary>The <c>aria-disabled</c> attribute, or null if it is missing.</summary>
    public string? AriaDisabled
    {
        get => GetAttribute(HtmlAttribute.AriaDisabled);
        set => SetOptionalAttribute(HtmlAttribute.AriaDisabled, value);
    }

    /// <summary>
    /// The elements that the <c>aria-errormessage</c> attribute refers to, or null if it is
    /// missing.
    /// </summary>
    public ImmutableArray<Element>? AriaErrorMessageElements
    {
        get => GetReferences(HtmlAttribute.AriaErrormessage);
        set => SetReferences(HtmlAttribute.AriaErrormessage, value);
    }

    /// <summary>The <c>aria-expanded</c> attribute, or null if it is missing.</summary>
    public string? AriaExpanded
    {
        get => GetAttribute(HtmlAttribute.AriaExpanded);
        set => SetOptionalAttribute(HtmlAttribute.AriaExpanded, value);
    }

    /// <summary>
    /// The elements that the <c>aria-flowto</c> attribute refers to, or null if it is missing.
    /// </summary>
    public ImmutableArray<Element>? AriaFlowToElements
    {
        get => GetReferences(HtmlAttribute.AriaFlowto);
        set => SetReferences(HtmlAttribute.AriaFlowto, value);
    }

    /// <summary>The <c>aria-haspopup</c> attribute, or null if it is missing.</summary>
    public string? AriaHasPopup
    {
        get => GetAttribute(HtmlAttribute.AriaHaspopup);
        set => SetOptionalAttribute(HtmlAttribute.AriaHaspopup, value);
    }

    /// <summary>The <c>aria-hidden</c> attribute, or null if it is missing.</summary>
    public string? AriaHidden
    {
        get => GetAttribute(HtmlAttribute.AriaHidden);
        set => SetOptionalAttribute(HtmlAttribute.AriaHidden, value);
    }

    /// <summary>The <c>aria-invalid</c> attribute, or null if it is missing.</summary>
    public string? AriaInvalid
    {
        get => GetAttribute(HtmlAttribute.AriaInvalid);
        set => SetOptionalAttribute(HtmlAttribute.AriaInvalid, value);
    }

    /// <summary>The <c>aria-keyshortcuts</c> attribute, or null if it is missing.</summary>
    public string? AriaKeyShortcuts
    {
        get => GetAttribute(HtmlAttribute.AriaKeyshortcuts);
        set => SetOptionalAttribute(HtmlAttribute.AriaKeyshortcuts, value);
    }

    /// <summary>The <c>aria-label</c> attribute, or null if it is missing.</summary>
    public string? AriaLabel
    {
        get => GetAttribute(HtmlAttribute.AriaLabel);
        set => SetOptionalAttribute(HtmlAttribute.AriaLabel, value);
    }

    /// <summary>
    /// The elements that the <c>aria-labelledby</c> attribute refers to, or null if it is missing.
    /// </summary>
    public ImmutableArray<Element>? AriaLabelledByElements
    {
        get => GetReferences(HtmlAttribute.AriaLabelledby);
        set => SetReferences(HtmlAttribute.AriaLabelledby, value);
    }

    /// <summary>The <c>aria-level</c> attribute, or null if it is missing.</summary>
    public string? AriaLevel
    {
        get => GetAttribute(HtmlAttribute.AriaLevel);
        set => SetOptionalAttribute(HtmlAttribute.AriaLevel, value);
    }

    /// <summary>The <c>aria-live</c> attribute, or null if it is missing.</summary>
    public string? AriaLive
    {
        get => GetAttribute(HtmlAttribute.AriaLive);
        set => SetOptionalAttribute(HtmlAttribute.AriaLive, value);
    }

    /// <summary>The <c>aria-modal</c> attribute, or null if it is missing.</summary>
    public string? AriaModal
    {
        get => GetAttribute(HtmlAttribute.AriaModal);
        set => SetOptionalAttribute(HtmlAttribute.AriaModal, value);
    }

    /// <summary>The <c>aria-multiline</c> attribute, or null if it is missing.</summary>
    public string? AriaMultiLine
    {
        get => GetAttribute(HtmlAttribute.AriaMultiline);
        set => SetOptionalAttribute(HtmlAttribute.AriaMultiline, value);
    }

    /// <summary>The <c>aria-multiselectable</c> attribute, or null if it is missing.</summary>
    public string? AriaMultiSelectable
    {
        get => GetAttribute(HtmlAttribute.AriaMultiselectable);
        set => SetOptionalAttribute(HtmlAttribute.AriaMultiselectable, value);
    }

    /// <summary>The <c>aria-orientation</c> attribute, or null if it is missing.</summary>
    public string? AriaOrientation
    {
        get => GetAttribute(HtmlAttribute.AriaOrientation);
        set => SetOptionalAttribute(HtmlAttribute.AriaOrientation, value);
    }

    /// <summary>
    /// The elements that the <c>aria-owns</c> attribute refers to, or null if it is missing.
    /// </summary>
    public ImmutableArray<Element>? AriaOwnsElements
    {
        get => GetReferences(HtmlAttribute.AriaOwns);
        set => SetReferences(HtmlAttribute.AriaOwns, value);
    }

    /// <summary>The <c>aria-placeholder</c> attribute, or null if it is missing.</summary>
    public string? AriaPlaceholder
    {
        get => GetAttribute(HtmlAttribute.AriaPlaceholder);
        set => SetOptionalAttribute(HtmlAttribute.AriaPlaceholder, value);
    }

    /// <summary>The <c>aria-posinset</c> attribute, or null if it is missing.</summary>
    public string? AriaPositionInSet
    {
        get => GetAttribute(HtmlAttribute.AriaPosinset);
        set => SetOptionalAttribute(HtmlAttribute.AriaPosinset, value);
    }

    /// <summary>The <c>aria-pressed</c> attribute, or null if it is missing.</summary>
    public string? AriaPressed
    {
        get => GetAttribute(HtmlAttribute.AriaPressed);
        set => SetOptionalAttribute(HtmlAttribute.AriaPressed, value);
    }

    /// <summary>The <c>aria-readonly</c> attribute, or null if it is missing.</summary>
    public string? AriaReadOnly
    {
        get => GetAttribute(HtmlAttribute.AriaReadonly);
        set => SetOptionalAttribute(HtmlAttribute.AriaReadonly, value);
    }

    /// <summary>The <c>aria-relevant</c> attribute, or null if it is missing.</summary>
    public string? AriaRelevant
    {
        get => GetAttribute(HtmlAttribute.AriaRelevant);
        set => SetOptionalAttribute(HtmlAttribute.AriaRelevant, value);
    }

    /// <summary>The <c>aria-required</c> attribute, or null if it is missing.</summary>
    public string? AriaRequired
    {
        get => GetAttribute(HtmlAttribute.AriaRequired);
        set => SetOptionalAttribute(HtmlAttribute.AriaRequired, value);
    }

    /// <summary>The <c>aria-roledescription</c> attribute, or null if it is missing.</summary>
    public string? AriaRoleDescription
    {
        get => GetAttribute(HtmlAttribute.AriaRoledescription);
        set => SetOptionalAttribute(HtmlAttribute.AriaRoledescription, value);
    }

    /// <summary>The <c>aria-rowcount</c> attribute, or null if it is missing.</summary>
    public string? AriaRowCount
    {
        get => GetAttribute(HtmlAttribute.AriaRowcount);
        set => SetOptionalAttribute(HtmlAttribute.AriaRowcount, value);
    }

    /// <summary>The <c>aria-rowindex</c> attribute, or null if it is missing.</summary>
    public string? AriaRowIndex
    {
        get => GetAttribute(HtmlAttribute.AriaRowindex);
        set => SetOptionalAttribute(HtmlAttribute.AriaRowindex, value);
    }

    /// <summary>The <c>aria-rowindextext</c> attribute, or null if it is missing.</summary>
    public string? AriaRowIndexText
    {
        get => GetAttribute(HtmlAttribute.AriaRowindextext);
        set => SetOptionalAttribute(HtmlAttribute.AriaRowindextext, value);
    }

    /// <summary>The <c>aria-rowspan</c> attribute, or null if it is missing.</summary>
    public string? AriaRowSpan
    {
        get => GetAttribute(HtmlAttribute.AriaRowspan);
        set => SetOptionalAttribute(HtmlAttribute.AriaRowspan, value);
    }

    /// <summary>The <c>aria-selected</c> attribute, or null if it is missing.</summary>
    public string? AriaSelected
    {
        get => GetAttribute(HtmlAttribute.AriaSelected);
        set => SetOptionalAttribute(HtmlAttribute.AriaSelected, value);
    }

    /// <summary>The <c>aria-setsize</c> attribute, or null if it is missing.</summary>
    public string? AriaSetSize
    {
        get => GetAttribute(HtmlAttribute.AriaSetsize);
        set => SetOptionalAttribute(HtmlAttribute.AriaSetsize, value);
    }

    /// <summary>The <c>aria-sort</c> attribute, or null if it is missing.</summary>
    public string? AriaSort
    {
        get => GetAttribute(HtmlAttribute.AriaSort);
        set => SetOptionalAttribute(HtmlAttribute.AriaSort, value);
    }

    /// <summary>The <c>aria-valuemax</c> attribute, or null if it is missing.</summary>
    public string? AriaValueMaximum
    {
        get => GetAttribute(HtmlAttribute.AriaValuemax);
        set => SetOptionalAttribute(HtmlAttribute.AriaValuemax, value);
    }

    /// <summary>The <c>aria-valuemin</c> attribute, or null if it is missing.</summary>
    public string? AriaValueMinimum
    {
        get => GetAttribute(HtmlAttribute.AriaValuemin);
        set => SetOptionalAttribute(HtmlAttribute.AriaValuemin, value);
    }

    /// <summary>The <c>aria-valuenow</c> attribute, or null if it is missing.</summary>
    public string? AriaValueNow
    {
        get => GetAttribute(HtmlAttribute.AriaValuenow);
        set => SetOptionalAttribute(HtmlAttribute.AriaValuenow, value);
    }

    /// <summary>The <c>aria-valuetext</c> attribute, or null if it is missing.</summary>
    public string? AriaValueText
    {
        get => GetAttribute(HtmlAttribute.AriaValuetext);
        set => SetOptionalAttribute(HtmlAttribute.AriaValuetext, value);
    }
}
