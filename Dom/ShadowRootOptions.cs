using HyperText.Dom.CustomElements;

namespace HyperText.Dom;

/// <summary>
/// The properties of a <see cref="ShadowRoot" /> that are decided when it is created.
/// </summary>
public sealed class ShadowRootOptions
{
    /// <summary>Whether the page around the shadow tree is meant to have access to it.</summary>
    public ShadowRootMode Mode { get; }

    /// <summary>How the children of the element find their slots.</summary>
    public SlotAssignmentMode SlotAssignment { get; }

    /// <summary>
    /// Whether the first focusable part inside gets the focus when the element is clicked.
    /// </summary>
    public bool DelegatesFocus { get; }

    /// <summary>Whether a copy of the element also gets a copy of the shadow tree.</summary>
    public bool IsClonable { get; }

    /// <summary>Whether the shadow tree is part of the element's HTML.</summary>
    public bool IsSerializable { get; }

    /// <summary>
    /// The ID of the element inside that labels and other references to the shadow host mean, or
    /// null.
    /// </summary>
    public string? ReferenceTarget { get; }

    /// <summary>
    /// The definitions of custom elements that belong only to this tree. Null means the ones of the
    /// document, or none at all if a program chose that.
    /// </summary>
    public CustomElementRegistry? CustomElementRegistry => Registry.Registry;

    internal RegistryAssignment Registry { get; }

    /// <summary>Creates the options.</summary>
    /// <param name="mode">
    /// Whether the page around the shadow tree is meant to have access to it.
    /// </param>
    /// <param name="slotAssignment">How the children of the element find their slots.</param>
    /// <param name="delegatesFocus">Whether the first focusable part inside gets the focus.</param>
    /// <param name="isClonable">
    /// Whether a copy of the element also gets a copy of the shadow tree.
    /// </param>
    /// <param name="isSerializable">Whether the shadow tree is part of the element's HTML.</param>
    /// <param name="referenceTarget">
    /// The ID of the element inside that references to the host mean, or null.
    /// </param>
    public ShadowRootOptions(
        ShadowRootMode mode,
        SlotAssignmentMode slotAssignment = SlotAssignmentMode.ByName,
        bool delegatesFocus = false,
        bool isClonable = false,
        bool isSerializable = false,
        string? referenceTarget = null)
    {
        Mode = mode;
        SlotAssignment = slotAssignment;
        DelegatesFocus = delegatesFocus;
        IsClonable = isClonable;
        IsSerializable = isSerializable;
        ReferenceTarget = referenceTarget;
    }

    /// <summary>
    /// Creates the options for a shadow tree with its own definitions of custom elements.
    /// </summary>
    /// <param name="mode">
    /// Whether the page around the shadow tree is meant to have access to it.
    /// </param>
    /// <param name="customElementRegistry">
    /// The definitions. Null means that the tree does not have any until
    /// <see cref="CustomElementRegistry.Initialize" />.
    /// </param>
    /// <param name="slotAssignment">How the children of the element find their slots.</param>
    /// <param name="delegatesFocus">Whether the first focusable part inside gets the focus.</param>
    /// <param name="isClonable">
    /// Whether a copy of the element also gets a copy of the shadow tree.
    /// </param>
    /// <param name="isSerializable">Whether the shadow tree is part of the element's HTML.</param>
    /// <param name="referenceTarget">
    /// The ID of the element inside that references to the host mean, or null.
    /// </param>
    public ShadowRootOptions(
        ShadowRootMode mode,
        CustomElementRegistry? customElementRegistry,
        SlotAssignmentMode slotAssignment = SlotAssignmentMode.ByName,
        bool delegatesFocus = false,
        bool isClonable = false,
        bool isSerializable = false,
        string? referenceTarget = null)
        : this(mode, slotAssignment, delegatesFocus, isClonable, isSerializable, referenceTarget)
    {
        Registry = RegistryAssignment.CreateOwn(customElementRegistry);
    }
}
