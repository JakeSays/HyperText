using System;
using HyperText.Dom.Elements;
using HyperText.Dom.Events;

namespace HyperText.Dom;

/// <summary>An element of HTML, SVG, MathML or XML.</summary>
public partial class Element : ContainerNode
{
    private ElementExtras? _extras;

    /// <summary>The name and namespace.</summary>
    public ElementName Name { get; }

    /// <summary>
    /// The name with its prefix. For an HTML element in an HTML document, it has uppercase letters.
    /// </summary>
    public sealed override string NodeName => IgnoresCase
        ? AsciiLetters.ToUpper(Name.QualifiedName)
        : Name.QualifiedName;

    /// <summary>
    /// The HTML tag, or <see cref="HtmlTag.Unknown" /> for an element that HTML does not define.
    /// </summary>
    public HtmlTag Tag => Name.Tag;

    /// <summary>The attributes. Elements with equal attributes share one immutable set.</summary>
    public AttributeSet Attributes { get; internal set; }

    /// <summary>
    /// The nodes that are displayed in place of the children, or null for an ordinary element.
    /// </summary>
    /// <remarks>The value includes closed shadow roots, which browsers hide from scripts.</remarks>
    public ShadowRoot? ShadowRoot => _extras?.ShadowRoot;

    // The form that a form field or an image belongs to. In broken markup, the form that was open
    // at its place counts.
    internal FormElement? FormOwner
    {
        get
        {
            if (!IsFormField && Tag is not HtmlTag.Img)
            {
                return null;
            }

            var root = GetRoot();
            if (_extras?.ParserForm is { } parserForm && parserForm.GetRoot() == root)
            {
                return parserForm;
            }

            // In a document, the attribute counts even if it refers to something else than a form.
            // The field then belongs to none.
            if (IsFormField && GetAttribute(HtmlAttribute.Form) is { } id && root is ContainerNode { IsTreeScope: true, IsConnected: true } tree)
            {
                return tree.FindById(id)?.ResolveReferenceTarget() as FormElement;
            }

            return FindFormAncestor();
        }
    }

    // The elements that the standard calls "listed", because a form lists them.
    internal bool IsFormField => Tag is HtmlTag.Button or HtmlTag.Fieldset or HtmlTag.Input or HtmlTag.Object or HtmlTag.Output or HtmlTag.Select or HtmlTag.Textarea
        || (IsCustomOrPrecustomized && _extras!.Custom!.Definition!.IsFormAssociated);

    // HTML allows a shadow root only for a few elements, and for all custom ones.
    internal bool CanHaveShadowRoot => Tag is HtmlTag.Article or HtmlTag.Aside or HtmlTag.Blockquote or HtmlTag.Body or HtmlTag.Div or HtmlTag.Footer
        or HtmlTag.H1 or HtmlTag.H2 or HtmlTag.H3 or HtmlTag.H4 or HtmlTag.H5 or HtmlTag.H6 or HtmlTag.Header or HtmlTag.Main or HtmlTag.Nav
        or HtmlTag.P or HtmlTag.Section or HtmlTag.Span
        || (Name.Namespace is MarkupNamespace.Html && CustomElementName.IsValid(Name.LocalName));

    private protected ElementExtras? Extras => _extras;

    internal sealed override EventListenerList? Listeners
    {
        get => _extras?.Listeners;
        set
        {
            _extras ??= new ElementExtras();
            _extras.Listeners = value;
        }
    }

    internal Element(Document document, ElementName name, AttributeSet attributes)
        : base(NodeKind.Element, document)
    {
        Name = name;
        Attributes = attributes;
    }

    /// <summary>Inserts a node or text at the edge of the element.</summary>
    /// <param name="position">Where to insert.</param>
    /// <param name="item">What to insert.</param>
    /// <returns>
    /// False if the place is outside of an element that lacks a parent. Nothing happens then.
    /// </returns>
    /// <exception cref="DomException">The node cannot be there.</exception>
    public bool InsertAdjacent(AdjacentPosition position, NodeOrText item)
    {
        var node = item.GetNode(Document);
        switch (position)
        {
            case AdjacentPosition.BeforeBegin:
                Parent?.InsertBefore(node, this);
                return Parent is not null;
            case AdjacentPosition.AfterBegin:
                InsertBefore(node, FirstChild);
                return true;
            case AdjacentPosition.BeforeEnd:
                AppendChild(node);
                return true;
            case AdjacentPosition.AfterEnd:
                Parent?.InsertBefore(node, NextSibling);
                return Parent is not null;
            default:
                throw new ArgumentOutOfRangeException(nameof(position), position, "The position is not defined.");
        }
    }

    /// <summary>
    /// Creates a shadow root, whose nodes are displayed in place of the children. If the markup
    /// created one already, the result is that one, and its content is removed.
    /// </summary>
    /// <param name="options">The properties of the shadow root.</param>
    /// <returns>The empty shadow root.</returns>
    /// <exception cref="DomException">
    /// The element cannot have a shadow root, or code has created one already, or the markup
    /// created one with another mode.
    /// </exception>
    public ShadowRoot AttachShadow(ShadowRootOptions options)
    {
        Document.RequireChangeable();
        if (!CanHaveShadowRoot)
        {
            throw new DomException(DomErrorKind.NotSupported, $"The element {this} cannot have a shadow root.");
        }

        if (CanBeCustom && FindDefinition() is { ForbidsShadowRoot: true })
        {
            throw new DomException(DomErrorKind.NotSupported, $"The definition of the element {this} does not allow a shadow root.");
        }

        if (ShadowRoot is { } existing)
        {
            if (!existing.IsDeclarative || existing.Options.Mode != options.Mode)
            {
                throw new DomException(DomErrorKind.NotSupported, $"The element {this} has a shadow root already.");
            }

            existing.ReplaceChildren();
            existing.IsDeclarative = false;
            return existing;
        }

        var shadowRoot = AttachShadowUnchecked(options, false);
        Document.CompleteShadowRoot(this);
        return shadowRoot;
    }

    // After a node was removed, the connection of a field with a form in another tree ends for
    // good.
    internal static void EndParserForms(Node removedRoot)
    {
        foreach (var node in new NodesWithShadows(removedRoot))
        {
            if (node is not Element element || element._extras is not { } extras)
            {
                continue;
            }

            if (extras.ParserForm is { } form && !removedRoot.Contains(form))
            {
                element.EndParserForm();
            }

            if (extras.ParserFields is null)
            {
                continue;
            }

            // The end of a connection changes the original set.
            Element[] fields = [.. extras.ParserFields];
            foreach (var field in fields)
            {
                if (!removedRoot.Contains(field))
                {
                    field.EndParserForm();
                }
            }
        }
    }

    // The caller has checked that the element can have a shadow root and lacks one.
    internal ShadowRoot AttachShadowUnchecked(ShadowRootOptions options, bool isDeclarative)
    {
        var shadowRoot = new ShadowRoot(this, options, isDeclarative);
        _extras ??= new ElementExtras();
        _extras.ShadowRoot = shadowRoot;
        Document.HasShadowRoots = true;
        return shadowRoot;
    }

    internal void SetParserForm(FormElement form)
    {
        _extras ??= new ElementExtras();
        _extras.ParserForm = form;
        form._extras ??= new ElementExtras();
        form._extras.ParserFields ??= [];
        form._extras.ParserFields.Add(this);
        Document.HasParserForms = true;
    }

    private void EndParserForm()
    {
        if (_extras?.ParserForm is not { } form)
        {
            return;
        }

        _extras.ParserForm = null;
        form._extras!.ParserFields!.Remove(this);
    }

    internal FormElement? FindFormAncestor()
    {
        var ancestor = Parent;
        while (ancestor is not null and not FormElement)
        {
            ancestor = ancestor.Parent;
        }

        return (FormElement?)ancestor;
    }

    // An element with a shadow root can let references to it mean an element inside.
    private Element? ResolveReferenceTarget()
    {
        var target = this;
        while (target?.ShadowRoot is { Options.ReferenceTarget: { } id } shadowRoot)
        {
            target = shadowRoot.FindById(id);
        }

        return target;
    }

    private protected override Node CloneAlone(Document document)
    {
        var copy = document.CreateElement(Name, Attributes);
        CopyState(copy);
        return copy;
    }

    // For elements with a state that their attributes do not contain. The copy has the same class.
    private protected virtual void CopyState(Element copy)
    {
        if (_extras?.Nonce is { } nonce)
        {
            copy.Nonce = nonce;
        }

        if (_extras is { HasOwnIsValue: true })
        {
            copy.IsValue = _extras.IsValue;
        }
    }

    private protected ElementExtras CreateExtras()
    {
        return _extras ??= new ElementExtras();
    }

    // The order of the attributes does not matter.
    private protected sealed override bool HasEqualContent(Node other)
    {
        if (other is not Element element || !element.Name.Equals(Name) || element.Name.Prefix != Name.Prefix || element.Attributes.Entries.Length != Attributes.Entries.Length)
        {
            return false;
        }

        if (element.Attributes == Attributes)
        {
            return true;
        }

        foreach (var attribute in Attributes.Entries)
        {
            if (element.GetAttribute(attribute.Name) != attribute.Value)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Describes the element for a debugger.</summary>
    /// <returns>The name in angle brackets.</returns>
    public override string ToString()
    {
        return $"<{Name}>";
    }
}
