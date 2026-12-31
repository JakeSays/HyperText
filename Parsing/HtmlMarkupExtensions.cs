using System.Diagnostics;
using System.Threading;
using HyperText.Dom;
using HyperText.Dom.CustomElements;
using HyperText.Dom.Elements;

namespace HyperText.Parsing;

/// <summary>Reads and changes parts of a tree in the form of markup.</summary>
/// <remarks>
/// The methods whose name ends with <c>Unsafe</c> keep scripts and event attributes, which some
/// other program could run later. The others always remove them.
/// <para>
/// In an XML document, <c>InnerHtml</c>, <c>OuterHtml</c>, <c>InsertAdjacentHtml</c> and
/// <c>CreateFragment</c> use XML. Markup with an error causes an exception then, and nothing
/// changes. The other methods always use HTML.
/// </para>
/// </remarks>
public static class HtmlMarkupExtensions
{
    // The property InnerHtml ignores declarative shadow roots, as browsers do for old pages.
    private static readonly HtmlParserOptions PropertyOptions = CreateOptions(false);
    private static readonly HtmlParserOptions UnsafeOptions = CreateOptions(true);
    private static readonly XmlParser PropertyXmlParser = new(new XmlParserOptions());

    /// <summary>The members of everything that has children.</summary>
    /// <param name="container">
    /// An element, a shadow root or another fragment. Setting markup is an error for a document.
    /// </param>
    extension(ContainerNode container)
    {
        /// <summary>
        /// The markup of the content. Setting it replaces the content. Nothing is removed from the
        /// markup, except that templates do not become shadow roots.
        /// </summary>
        /// <exception cref="DomException">
        /// The node is a document, the new markup is not valid XML, or the content of an XML
        /// document cannot be expressed in XML.
        /// </exception>
        public string InnerHtml
        {
            get => container.Document.IsXml
                ? XmlSerializer.SerializeContent(container, true)
                : HtmlSerializer.SerializeContent(container);
            set
            {
                using var operation = ChangeOperation.Begin();
                var fragment = ParseForDocument(value, GetContext(container), container);
                GetTarget(container).ReplaceChildren(fragment);
            }
        }

        /// <summary>Creates the markup of the content.</summary>
        /// <param name="options">
        /// What to include besides the ordinary nodes, such as shadow roots.
        /// </param>
        /// <returns>The markup.</returns>
        public string GetHtml(HtmlSerializerOptions options)
        {
            return HtmlSerializer.SerializeContent(container, options);
        }

        /// <summary>Replaces the content with markup and removes its scripts.</summary>
        /// <param name="markup">The markup.</param>
        /// <param name="sanitizer">
        /// Decides what else to remove, or null for the default rules.
        /// </param>
        /// <returns>
        /// Whether the parser stopped at a limit. The element <c>script</c> does not change.
        /// </returns>
        /// <exception cref="DomException">The node is a document.</exception>
        public HtmlParseOutcome SetHtml(string markup, HtmlSanitizer? sanitizer = null)
        {
            return ReplaceContent(container, markup, CreateSafeOptions(sanitizer), true);
        }

        /// <summary>Replaces the content with markup, and keeps its scripts.</summary>
        /// <param name="markup">The markup.</param>
        /// <param name="options">The limits and rules, or null for the default ones.</param>
        /// <returns>Whether the parser stopped at a limit.</returns>
        /// <exception cref="DomException">The node is a document.</exception>
        public HtmlParseOutcome SetHtmlUnsafe(string markup, HtmlParserOptions? options = null)
        {
            return ReplaceContent(container, markup, options ?? UnsafeOptions, false);
        }

        /// <summary>Adds markup after the last child and removes its scripts.</summary>
        /// <param name="markup">The markup.</param>
        /// <param name="sanitizer">
        /// Decides what else to remove, or null for the default rules.
        /// </param>
        /// <returns>
        /// Whether the parser stopped at a limit. The element <c>script</c> does not change.
        /// </returns>
        /// <exception cref="DomException">
        /// The node is a document or its <c>html</c> element.
        /// </exception>
        public HtmlParseOutcome AppendHtml(string markup, HtmlSanitizer? sanitizer = null)
        {
            return InsertMarkup(container, GetTarget(container), null, markup, CreateSafeOptions(sanitizer), true);
        }

        /// <summary>Adds markup after the last child, and keeps its scripts.</summary>
        /// <param name="markup">The markup.</param>
        /// <param name="options">The limits and rules, or null for the default ones.</param>
        /// <returns>Whether the parser stopped at a limit.</returns>
        /// <exception cref="DomException">
        /// The node is a document or its <c>html</c> element.
        /// </exception>
        public HtmlParseOutcome AppendHtmlUnsafe(string markup, HtmlParserOptions? options = null)
        {
            return InsertMarkup(container, GetTarget(container), null, markup, options ?? UnsafeOptions, false);
        }

        /// <summary>Adds markup before the first child and removes its scripts.</summary>
        /// <param name="markup">The markup.</param>
        /// <param name="sanitizer">
        /// Decides what else to remove, or null for the default rules.
        /// </param>
        /// <returns>
        /// Whether the parser stopped at a limit. The element <c>script</c> does not change.
        /// </returns>
        /// <exception cref="DomException">
        /// The node is a document or its <c>html</c> element.
        /// </exception>
        public HtmlParseOutcome PrependHtml(string markup, HtmlSanitizer? sanitizer = null)
        {
            var target = GetTarget(container);
            return InsertMarkup(container, target, target.FirstChild, markup, CreateSafeOptions(sanitizer), true);
        }

        /// <summary>Adds markup before the first child, and keeps its scripts.</summary>
        /// <param name="markup">The markup.</param>
        /// <param name="options">The limits and rules, or null for the default ones.</param>
        /// <returns>Whether the parser stopped at a limit.</returns>
        /// <exception cref="DomException">
        /// The node is a document or its <c>html</c> element.
        /// </exception>
        public HtmlParseOutcome PrependHtmlUnsafe(string markup, HtmlParserOptions? options = null)
        {
            var target = GetTarget(container);
            return InsertMarkup(container, target, target.FirstChild, markup, options ?? UnsafeOptions, false);
        }
    }

    /// <summary>The members of every node. At the top of a tree, they do nothing.</summary>
    /// <param name="node">The node at the place of the change.</param>
    extension(Node node)
    {
        /// <summary>Inserts markup before the node and removes its scripts.</summary>
        /// <param name="markup">The markup.</param>
        /// <param name="sanitizer">
        /// Decides what else to remove, or null for the default rules.
        /// </param>
        /// <returns>Whether the parser stopped at a limit.</returns>
        /// <exception cref="DomException">Markup is not possible at this place.</exception>
        public HtmlParseOutcome BeforeHtml(string markup, HtmlSanitizer? sanitizer = null)
        {
            return InsertNextTo(node, node, markup, CreateSafeOptions(sanitizer), true);
        }

        /// <summary>Inserts markup before the node, and keeps its scripts.</summary>
        /// <param name="markup">The markup.</param>
        /// <param name="options">The limits and rules, or null for the default ones.</param>
        /// <returns>Whether the parser stopped at a limit.</returns>
        /// <exception cref="DomException">Markup is not possible at this place.</exception>
        public HtmlParseOutcome BeforeHtmlUnsafe(string markup, HtmlParserOptions? options = null)
        {
            return InsertNextTo(node, node, markup, options ?? UnsafeOptions, false);
        }

        /// <summary>Inserts markup after the node and removes its scripts.</summary>
        /// <param name="markup">The markup.</param>
        /// <param name="sanitizer">
        /// Decides what else to remove, or null for the default rules.
        /// </param>
        /// <returns>Whether the parser stopped at a limit.</returns>
        /// <exception cref="DomException">Markup is not possible at this place.</exception>
        public HtmlParseOutcome AfterHtml(string markup, HtmlSanitizer? sanitizer = null)
        {
            return InsertNextTo(node, node.NextSibling, markup, CreateSafeOptions(sanitizer), true);
        }

        /// <summary>Inserts markup after the node, and keeps its scripts.</summary>
        /// <param name="markup">The markup.</param>
        /// <param name="options">The limits and rules, or null for the default ones.</param>
        /// <returns>Whether the parser stopped at a limit.</returns>
        /// <exception cref="DomException">Markup is not possible at this place.</exception>
        public HtmlParseOutcome AfterHtmlUnsafe(string markup, HtmlParserOptions? options = null)
        {
            return InsertNextTo(node, node.NextSibling, markup, options ?? UnsafeOptions, false);
        }

        /// <summary>Puts markup in place of the node and removes its scripts.</summary>
        /// <param name="markup">The markup.</param>
        /// <param name="sanitizer">
        /// Decides what else to remove, or null for the default rules.
        /// </param>
        /// <returns>Whether the parser stopped at a limit.</returns>
        /// <exception cref="DomException">Markup is not possible at this place.</exception>
        public HtmlParseOutcome ReplaceWithHtml(string markup, HtmlSanitizer? sanitizer = null)
        {
            return ReplaceNode(node, markup, CreateSafeOptions(sanitizer), true);
        }

        /// <summary>Puts markup in place of the node, and keeps its scripts.</summary>
        /// <param name="markup">The markup.</param>
        /// <param name="options">The limits and rules, or null for the default ones.</param>
        /// <returns>Whether the parser stopped at a limit.</returns>
        /// <exception cref="DomException">Markup is not possible at this place.</exception>
        public HtmlParseOutcome ReplaceWithHtmlUnsafe(string markup, HtmlParserOptions? options = null)
        {
            return ReplaceNode(node, markup, options ?? UnsafeOptions, false);
        }
    }

    /// <summary>The members of elements.</summary>
    /// <param name="element">The element.</param>
    extension(Element element)
    {
        /// <summary>
        /// The markup of the element with everything in it. Setting it puts the new markup in place
        /// of the element. At the top of a tree, nothing happens.
        /// </summary>
        /// <exception cref="DomException">
        /// The element is the root of a document, which cannot be replaced, the new markup is not
        /// valid XML, or an element of an XML document cannot be expressed in XML.
        /// </exception>
        public string OuterHtml
        {
            get => element.Document.IsXml
                ? XmlSerializer.Serialize(element, true)
                : HtmlSerializer.Serialize(element);
            set
            {
                if (element.Parent is not { } parent)
                {
                    return;
                }

                RequireNoDocument(parent);
                var context = parent as Element ?? parent.Document.CreateElement(HtmlTag.Body);
                using var operation = ChangeOperation.Begin();
                var fragment = ParseForDocument(value, context, parent);
                parent.ReplaceChild(fragment, element);
            }
        }

        /// <summary>
        /// Inserts markup at the edge of the element. Nothing is removed from the markup.
        /// </summary>
        /// <param name="position">Where to insert.</param>
        /// <param name="markup">The markup.</param>
        /// <exception cref="DomException">
        /// The place is outside of an element that is a root, or the markup for an XML document is
        /// not valid.
        /// </exception>
        public void InsertAdjacentHtml(AdjacentPosition position, string markup)
        {
            ContainerNode container = element;
            if (position is AdjacentPosition.BeforeBegin or AdjacentPosition.AfterEnd)
            {
                container = element.Parent ?? throw CreateRootException();
                RequireNoDocument(container);
            }

            var context = GetPartContext(container as Element, container.Document);
            using var operation = ChangeOperation.Begin();
            element.InsertAdjacent(position, ParseForDocument(markup, context, container));
        }
    }

    /// <summary>The members of ranges.</summary>
    /// <param name="range">The range.</param>
    extension(AbstractDomRange range)
    {
        /// <summary>
        /// Turns markup into nodes for insertion at the start of the range. The range does not
        /// change.
        /// </summary>
        /// <param name="markup">The markup, from which nothing is removed.</param>
        /// <returns>The nodes.</returns>
        /// <exception cref="DomException">The markup for an XML document is not valid.</exception>
        public DocumentFragment CreateFragment(string markup)
        {
            var node = range.Start.Node;
            var context = GetPartContext(node as Element ?? node.ParentElement, node.Document);
            var container = node as ContainerNode ?? node.Parent;
            using var operation = ChangeOperation.Begin();
            var fragment = ParseForDocument(markup, context, container);
            if (node.Document.IsXml)
            {
                PageElementRemover.Remove(fragment);
            }

            return fragment;
        }
    }

    private static HtmlParserOptions CreateOptions(bool allowsShadowRoots)
    {
        return new HtmlParserOptions(allowsShadowRoots: allowsShadowRoots);
    }

    private static HtmlParserOptions CreateSafeOptions(HtmlSanitizer? sanitizer)
    {
        var safeSanitizer = sanitizer?.Clone() ?? new HtmlSanitizer();
        safeSanitizer.RemoveUnsafe();
        return new HtmlParserOptions(sanitizer: safeSanitizer);
    }

    // Uses the language of the document. XML is all or nothing, so an error only causes an
    // exception there.
    private static DocumentFragment ParseForDocument(string markup, Element context, ContainerNode? container)
    {
        if (!context.Document.IsXml)
        {
            return Parse(markup, context, container, PropertyOptions).Fragment;
        }

        var result = PropertyXmlParser.ParseContent(markup, context, container, CancellationToken.None);
        return result.Outcome switch
        {
            XmlParseOutcome.Complete when result.Error is null => result.Fragment,
            XmlParseOutcome.Complete or XmlParseOutcome.Invalid => throw new DomException(DomErrorKind.Syntax, $"The markup is not valid XML. {result.Error}"),
            XmlParseOutcome.NodeLimitReached => throw new DomException(DomErrorKind.Syntax, "The markup contains too many nodes."),
            XmlParseOutcome.EntityLimitReached => throw new DomException(DomErrorKind.Syntax, "The entities of the markup contain too much text."),
            _ => throw new UnreachableException(),
        };
    }

    // Markup for the element html would create a head and a body in HTML.
    private static Element GetPartContext(Element? element, Document document)
    {
        var isPossible = element is not null && (document.IsXml || element.Tag is not HtmlTag.Html);
        return isPossible
            ? element!
            : document.CreateElement(HtmlTag.Body);
    }

    private static HtmlFragmentParseResult Parse(string markup, Element context, ContainerNode? container, HtmlParserOptions options)
    {
        var parser = new HtmlParser(options);
        var result = parser.ParseContent(markup, context, container, CancellationToken.None);
        if (options.AllowsShadowRoots)
        {
            NewSlots.ReportParsedNodes(result.Fragment);
        }

        return result;
    }

    private static HtmlParseOutcome ReplaceContent(ContainerNode container, string markup, HtmlParserOptions options, bool isSafe)
    {
        var context = GetContext(container);
        if (isSafe && IsScript(context))
        {
            return HtmlParseOutcome.Complete;
        }

        using var operation = ChangeOperation.Begin();
        var result = Parse(markup, context, container, options);
        GetTarget(container).ReplaceChildren(result.Fragment);
        return result.Outcome;
    }

    private static HtmlParseOutcome InsertMarkup(ContainerNode container, ContainerNode target, Node? reference, string markup, HtmlParserOptions options, bool isSafe)
    {
        var context = GetContext(container);
        RequireNoRoot(context);
        if (isSafe && IsScript(context))
        {
            return HtmlParseOutcome.Complete;
        }

        using var operation = ChangeOperation.Begin();
        var result = Parse(markup, context, container, options);
        target.InsertBefore(result.Fragment, reference);
        return result.Outcome;
    }

    private static HtmlParseOutcome InsertNextTo(Node node, Node? reference, string markup, HtmlParserOptions options, bool isSafe)
    {
        if (node.Parent is not { } parent)
        {
            return HtmlParseOutcome.Complete;
        }

        RequireOrdinaryParent(parent);
        return InsertMarkup(parent, parent, reference, markup, options, isSafe);
    }

    private static HtmlParseOutcome ReplaceNode(Node node, string markup, HtmlParserOptions options, bool isSafe)
    {
        if (node.Parent is not { } parent)
        {
            return HtmlParseOutcome.Complete;
        }

        RequireOrdinaryParent(parent);
        var context = GetContext(parent);
        RequireNoRoot(context);
        if (isSafe && IsScript(context))
        {
            return HtmlParseOutcome.Complete;
        }

        using var operation = ChangeOperation.Begin();
        var result = Parse(markup, context, parent, options);
        parent.ReplaceChild(result.Fragment, node);
        return result.Outcome;
    }

    // The element that decides how the markup is read.
    private static Element GetContext(ContainerNode container)
    {
        return container switch
        {
            Element element => element,
            DocumentFragment fragment => fragment.Host ?? fragment.Document.CreateElement(HtmlTag.Body),
            _ => throw new DomException(DomErrorKind.HierarchyRequest, "The content of a document cannot be replaced with a part of a page."),
        };
    }

    private static ContainerNode GetTarget(ContainerNode container)
    {
        return container is TemplateElement template
            ? template.Contents
            : container;
    }

    private static bool IsScript(Element element)
    {
        return element.Tag is HtmlTag.Script || element.Name is { Namespace: MarkupNamespace.Svg, LocalName: "script" };
    }

    private static void RequireNoRoot(Element context)
    {
        if (context.Tag is HtmlTag.Html)
        {
            throw new DomException(DomErrorKind.HierarchyRequest, "Markup inside of the element html always has a head and a body, so it can only replace the whole content.");
        }
    }

    // A template displays its contents, and not its children. For a fragment outside of a host, the
    // element that will contain the markup is unknown.
    private static void RequireOrdinaryParent(ContainerNode parent)
    {
        if (parent is TemplateElement or DocumentFragment { Host: null })
        {
            throw new DomException(DomErrorKind.HierarchyRequest, "Markup cannot be inserted next to this node.");
        }
    }

    private static void RequireNoDocument(ContainerNode parent)
    {
        if (parent is Document)
        {
            throw CreateRootException();
        }
    }

    private static DomException CreateRootException()
    {
        return new DomException(DomErrorKind.NoModificationAllowed, "Markup cannot be inserted next to the root of a tree.");
    }
}
