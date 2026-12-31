// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>
/// An HTML template. Its contents are outside of the tree, so they are neither displayed nor found
/// by a search.
/// </summary>
public sealed partial class TemplateElement : HtmlElement
{
    /// <summary>The <c>for</c> attribute, or an empty string.</summary>
    public string For
    {
        get => GetAttribute(HtmlAttribute.For) ?? "";
        set => SetAttribute(HtmlAttribute.For, value);
    }

    /// <summary>
    /// The keyword in the <c>shadowrootmode</c> attribute: <c>open</c> or <c>closed</c>. This is an
    /// empty string if the attribute is missing or has another value.
    /// </summary>
    public string ShadowRootMode
    {
        get => AttributeKeywords.ShadowRootMode.Find(GetAttribute(HtmlAttribute.Shadowrootmode)) ?? "";
        set => SetAttribute(HtmlAttribute.Shadowrootmode, value);
    }

    /// <summary>Whether the element has the <c>shadowrootdelegatesfocus</c> attribute.</summary>
    public bool DelegatesShadowRootFocus
    {
        get => HasAttribute(HtmlAttribute.Shadowrootdelegatesfocus);
        set => SetFlag(HtmlAttribute.Shadowrootdelegatesfocus, value);
    }

    /// <summary>Whether the element has the <c>shadowrootserializable</c> attribute.</summary>
    public bool IsShadowRootSerializable
    {
        get => HasAttribute(HtmlAttribute.Shadowrootserializable);
        set => SetFlag(HtmlAttribute.Shadowrootserializable, value);
    }

    /// <summary>
    /// The keyword in the <c>shadowrootslotassignment</c> attribute: <c>named</c> or <c>manual</c>.
    /// This is <c>named</c> if the attribute is missing or has another value.
    /// </summary>
    public string ShadowRootSlotAssignment
    {
        get => AttributeKeywords.ShadowRootSlotAssignment.Find(GetAttribute(HtmlAttribute.Shadowrootslotassignment)) ?? "";
        set => SetAttribute(HtmlAttribute.Shadowrootslotassignment, value);
    }

    /// <summary>Whether the element has the <c>shadowrootclonable</c> attribute.</summary>
    public bool IsShadowRootClonable
    {
        get => HasAttribute(HtmlAttribute.Shadowrootclonable);
        set => SetFlag(HtmlAttribute.Shadowrootclonable, value);
    }

    /// <summary>The <c>shadowrootcustomelementregistry</c> attribute, or an empty string.</summary>
    public string ShadowRootCustomElementRegistry
    {
        get => GetAttribute(HtmlAttribute.Shadowrootcustomelementregistry) ?? "";
        set => SetAttribute(HtmlAttribute.Shadowrootcustomelementregistry, value);
    }
}
