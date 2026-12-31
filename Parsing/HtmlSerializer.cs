using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Parsing;

/// <summary>Turns a tree into HTML, by the rules of the HTML Standard.</summary>
/// <remarks>
/// The parser usually creates the same tree from the result. This is not possible for a tree that
/// HTML cannot express, such as a link inside of another link.
/// </remarks>
public static class HtmlSerializer
{
    private static readonly HtmlSerializerOptions DefaultOptions = new();

    /// <summary>Creates the markup of a node with everything in it.</summary>
    /// <param name="node">
    /// The node. For a document or a fragment, this is the markup of its children.
    /// </param>
    /// <param name="options">What to include, or null for the ordinary nodes only.</param>
    /// <returns>The markup.</returns>
    public static string Serialize(Node node, HtmlSerializerOptions? options = null)
    {
        var output = new StringBuilder();
        Append(output, node, options);
        return output.ToString();
    }

    /// <summary>
    /// Creates the markup of everything inside of a node, but not of the node itself.
    /// </summary>
    /// <param name="node">The node. For a template, this is the markup of its contents.</param>
    /// <param name="options">What to include, or null for the ordinary nodes only.</param>
    /// <returns>The markup.</returns>
    public static string SerializeContent(ContainerNode node, HtmlSerializerOptions? options = null)
    {
        var output = new StringBuilder();
        AppendContent(output, node, options);
        return output.ToString();
    }

    /// <summary>Adds the markup of a node with everything in it to other text.</summary>
    /// <param name="output">Receives the markup.</param>
    /// <param name="node">
    /// The node. For a document or a fragment, this is the markup of its children.
    /// </param>
    /// <param name="options">What to include, or null for the ordinary nodes only.</param>
    public static void Append(StringBuilder output, Node node, HtmlSerializerOptions? options = null)
    {
        var frames = new Stack<SiblingList>();
        AppendNode(output, frames, node, options ?? DefaultOptions);
        AppendFrames(output, frames, options ?? DefaultOptions);
    }

    /// <summary>Adds the markup of everything inside of a node to other text.</summary>
    /// <param name="output">Receives the markup.</param>
    /// <param name="node">The node. For a template, this is the markup of its contents.</param>
    /// <param name="options">What to include, or null for the ordinary nodes only.</param>
    public static void AppendContent(StringBuilder output, ContainerNode node, HtmlSerializerOptions? options = null)
    {
        if (node is Element element && IsVoid(element))
        {
            return;
        }

        var frames = new Stack<SiblingList>();
        BeginContent(output, frames, node, null, options ?? DefaultOptions);
        AppendFrames(output, frames, options ?? DefaultOptions);
    }

    // Each frame contains the nodes that are left at one level of the tree, so a deep tree does not
    // need recursion.
    private static void AppendFrames(StringBuilder output, Stack<SiblingList> frames, HtmlSerializerOptions options)
    {
        while (frames.TryPop(out var frame))
        {
            if (frame.Next is { } node)
            {
                frames.Push(new SiblingList(node.NextSibling, frame.EndTagName));
                AppendNode(output, frames, node, options);
            }
            else if (frame.EndTagName is not null)
            {
                output.Append("</").Append(frame.EndTagName).Append('>');
            }
        }
    }

    private static void AppendNode(StringBuilder output, Stack<SiblingList> frames, Node node, HtmlSerializerOptions options)
    {
        switch (node)
        {
            case Element element:
                AppendStartTag(output, element);
                if (!IsVoid(element))
                {
                    BeginContent(output, frames, element, GetTagName(element), options);
                }

                break;
            case Text text:
                if (IsRawText(text.Parent, options))
                {
                    output.Append(text.Data);
                }
                else
                {
                    MarkupEscaper.AppendHtmlText(output, text.Data);
                }

                break;
            case Comment comment:
                output.Append("<!--").Append(comment.Data).Append("-->");
                break;
            case ProcessingInstruction instruction:
                output.Append("<?").Append(instruction.Target).Append(' ').Append(instruction.Data).Append("?>");
                break;
            case DocumentType doctype:
                AppendDoctype(output, doctype);
                break;
            case ContainerNode container:
                BeginContent(output, frames, container, null, options);
                break;
            case AttributeNode:
                // An attribute alone is not markup.
                break;
            default:
                throw new UnreachableException();
        }
    }

    // The first list on the stack comes first in the markup, so the shadow tree is added after the
    // children.
    private static void BeginContent(StringBuilder output, Stack<SiblingList> frames, ContainerNode node, string? endTagName, HtmlSerializerOptions options)
    {
        var content = node is TemplateElement template
            ? template.Contents
            : node;
        frames.Push(new SiblingList(content.FirstChild, endTagName));
        if (node is Element { ShadowRoot: { } shadowRoot } && options.Includes(shadowRoot))
        {
            AppendShadowRootStartTag(output, shadowRoot);
            frames.Push(new SiblingList(shadowRoot.FirstChild, "template"));
        }
    }

    private static void AppendStartTag(StringBuilder output, Element element)
    {
        output.Append('<').Append(GetTagName(element));

        // The parser needs the attribute to create the same element again.
        if (element.OwnIsValue is { } name && !element.HasAttribute(HtmlAttribute.Is))
        {
            output.Append(" is=\"");
            MarkupEscaper.AppendHtmlAttribute(output, name);
            output.Append('"');
        }

        foreach (var attribute in element.Attributes.Entries)
        {
            output.Append(' ');
            AppendAttributeName(output, attribute.Name);
            output.Append("=\"");
            MarkupEscaper.AppendHtmlAttribute(output, attribute.Value);
            output.Append('"');
        }

        output.Append('>');
    }

    // The attributes have the same order as in Chromium. The standard does not mention all of them.
    private static void AppendShadowRootStartTag(StringBuilder output, ShadowRoot shadowRoot)
    {
        var options = shadowRoot.Options;
        var mode = options.Mode is ShadowRootMode.Open
            ? "open"
            : "closed";
        output.Append("<template shadowrootmode=\"").Append(mode).Append('"');
        if (options.DelegatesFocus)
        {
            output.Append(" shadowrootdelegatesfocus=\"\"");
        }

        if (options.IsSerializable)
        {
            output.Append(" shadowrootserializable=\"\"");
        }

        if (options.SlotAssignment is SlotAssignmentMode.Manual)
        {
            output.Append(" shadowrootslotassignment=\"manual\"");
        }

        if (options.IsClonable)
        {
            output.Append(" shadowrootclonable=\"\"");
        }

        if (options.ReferenceTarget is { } target)
        {
            output.Append(" shadowrootreferencetarget=\"");
            MarkupEscaper.AppendHtmlAttribute(output, target);
            output.Append('"');
        }

        if (shadowRoot.HasDifferentRegistry)
        {
            output.Append(" shadowrootcustomelementregistry=\"\"");
        }

        output.Append('>');
    }

    // The parser does not know prefixes, so for an element of a known namespace, only the local
    // name appears.
    private static string GetTagName(Element element)
    {
        return element.Name.Namespace is MarkupNamespace.Html or MarkupNamespace.Svg or MarkupNamespace.MathMl
            ? element.Name.LocalName
            : element.Name.QualifiedName;
    }

    private static void AppendAttributeName(StringBuilder output, AttributeName name)
    {
        switch (name.Namespace)
        {
            case MarkupNamespace.XLink:
                output.Append("xlink:").Append(name.LocalName);
                break;
            case MarkupNamespace.Xml:
                output.Append("xml:").Append(name.LocalName);
                break;
            case MarkupNamespace.Xmlns:
                if (name.LocalName is not "xmlns")
                {
                    output.Append("xmlns:");
                }

                output.Append(name.LocalName);
                break;
            case MarkupNamespace.None:
            case MarkupNamespace.Html:
            case MarkupNamespace.Svg:
            case MarkupNamespace.MathMl:
            case MarkupNamespace.Other:
                output.Append(name.QualifiedName);
                break;
            default:
                throw new UnreachableException();
        }
    }

    // The standard only includes the name. The identifiers decide the document mode, so they are
    // needed for a document that is parsed again. Chromium includes them too.
    private static void AppendDoctype(StringBuilder output, DocumentType doctype)
    {
        output.Append("<!DOCTYPE ").Append(doctype.Name);
        if (doctype.PublicId is not "")
        {
            output.Append(" PUBLIC");
            AppendIdentifier(output, doctype.PublicId);
        }
        else if (doctype.SystemId is not "")
        {
            output.Append(" SYSTEM");
        }

        if (doctype.SystemId is not "")
        {
            AppendIdentifier(output, doctype.SystemId);
        }

        output.Append('>');
    }

    // Markup cannot escape anything here, but an identifier from markup never contains both kinds
    // of quotation marks.
    private static void AppendIdentifier(StringBuilder output, string identifier)
    {
        var mark = identifier.Contains('"')
            ? '\''
            : '"';
        output.Append(' ').Append(mark).Append(identifier).Append(mark);
    }

    // These elements lack an end tag, and their children cannot be expressed.
    private static bool IsVoid(Element element)
    {
        return element.Tag is HtmlTag.Area or HtmlTag.Base or HtmlTag.Basefont or HtmlTag.Bgsound or HtmlTag.Br or HtmlTag.Col or HtmlTag.Embed
            or HtmlTag.Frame or HtmlTag.Hr or HtmlTag.Img or HtmlTag.Input or HtmlTag.Keygen or HtmlTag.Link or HtmlTag.Meta or HtmlTag.Param
            or HtmlTag.Source or HtmlTag.Track or HtmlTag.Wbr;
    }

    private static bool IsRawText(ContainerNode? parent, HtmlSerializerOptions options)
    {
        return parent is Element element
            && (element.Tag is HtmlTag.Style or HtmlTag.Script or HtmlTag.Xmp or HtmlTag.Iframe or HtmlTag.Noembed or HtmlTag.Noframes or HtmlTag.Plaintext
                || (element.Tag is HtmlTag.Noscript && options.IsScriptingEnabled));
    }

    // The nodes from the next one to the last sibling, and the end tag after them.
    private readonly struct SiblingList
    {
        public Node? Next { get; }

        public string? EndTagName { get; }

        public SiblingList(Node? next, string? endTagName)
        {
            Next = next;
            EndTagName = endTagName;
        }
    }
}
