using System;
using HyperText.Dom.CustomElements;

namespace HyperText.Dom;

/// <summary>
/// The root of a shadow tree: nodes that are displayed in place of an element's children, but are
/// not among them.
/// </summary>
public sealed class ShadowRoot : DocumentFragment
{
    private SlotAssignment? _slots;

    /// <summary>The properties that were decided when the shadow root was created.</summary>
    public ShadowRootOptions Options { get; }

    /// <summary>
    /// Whether the markup created it, with a template that has a <c>shadowrootmode</c> attribute,
    /// and code has not claimed it with <see cref="Element.AttachShadow" /> yet.
    /// </summary>
    public bool IsDeclarative { get; internal set; }

    /// <summary>
    /// The element of this tree that has the focus, or null. For an element inside of a deeper
    /// shadow tree, this is the host of that tree.
    /// </summary>
    public Element? FocusedElement
    {
        get
        {
            Node? node = Document.FocusTarget;
            while (node is not null && node.GetRoot() is { } root && root != this)
            {
                node = (root as ShadowRoot)?.Host;
            }

            return node as Element;
        }
    }

    /// <summary>
    /// The definitions of custom elements for new elements in this tree, or null. Usually this is
    /// the registry of the document.
    /// </summary>
    public CustomElementRegistry? CustomElementRegistry => Registry.FindRegistry(this);

    // Whether the definitions are not those of the document. The contents of a template do not have
    // any.
    internal bool HasDifferentRegistry => CustomElementRegistry != default(RegistryAssignment).FindRegistry(this);

    internal RegistryAssignment Registry
    {
        get;
        set
        {
            field = value;
            if (value.Source is not RegistrySource.Document)
            {
                Document.UseRegistry(value.Registry);
            }
        }
    }

    // Only the shadow tree itself waits for a registry.
    internal override RegistryAssignment ChildRegistry => Registry.Source is RegistrySource.Waiting
        ? RegistryAssignment.Missing
        : Registry;

    // The first use creates the assignment, because most documents are only displayed once and
    // never change.
    internal SlotAssignment Slots => _slots ??= Options.SlotAssignment switch
    {
        SlotAssignmentMode.ByName => new NamedSlotAssignment(this),
        SlotAssignmentMode.Manual => new ManualSlotAssignment(this),
        _ => throw new InvalidOperationException("The mode of slot assignment is not defined."),
    };

    internal override bool IsTreeScope => true;

    internal override ElementIdIndex? IdIndex { get; set; }

    internal ShadowRoot(Element host, ShadowRootOptions options, bool isDeclarative)
        : base(host.Document, host)
    {
        Options = options;
        IsDeclarative = isDeclarative;
        BelongsToTemplate = host.BelongsToTemplate;
        Registry = options.Registry;
    }

    // What counts after the host gets another document, or gets into a template or out of it. A
    // registry that belongs only to this tree stays.
    internal RegistryAssignment ChooseNextRegistry()
    {
        var isKept = Registry.Source is RegistrySource.Waiting
            || (Registry.Registry is not null && !Registry.BelongsTo(Document));
        return isKept
            ? Registry
            : default;
    }
}
