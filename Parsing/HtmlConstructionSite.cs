/*
 * Copyright (C) 2010 Google, Inc. All Rights Reserved.
 * Copyright (C) 2011 Apple Inc. All rights reserved.
 *
 * Redistribution and use in source and binary forms, with or without
 * modification, are permitted provided that the following conditions
 * are met:
 * 1. Redistributions of source code must retain the above copyright
 *    notice, this list of conditions and the following disclaimer.
 * 2. Redistributions in binary form must reproduce the above copyright
 *    notice, this list of conditions and the following disclaimer in the
 *    documentation and/or other materials provided with the distribution.
 *
 * THIS SOFTWARE IS PROVIDED BY GOOGLE INC. ``AS IS'' AND ANY
 * EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
 * IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR
 * PURPOSE ARE DISCLAIMED.  IN NO EVENT SHALL GOOGLE INC. OR
 * CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL,
 * EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO,
 * PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR
 * PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY
 * OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
 * (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
 * OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
 */
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Text;
using HyperText.Dom;
using HyperText.Dom.CustomElements;
using HyperText.Dom.Elements;

namespace HyperText.Parsing;

// Creates the nodes for the tree builder and puts them into the tree: usually into the current
// element, but in front of the table for content that cannot be inside one.
internal sealed class HtmlConstructionSite
{
    private readonly Document _document;

    // The document, or the fragment in fragment parsing.
    private readonly ContainerNode _attachmentRoot;

    // Text is collected until something else follows, so that neighboring pieces become one node.
    private readonly CharacterBuffer _pendingText = new();

    private InsertionLocation _pendingTextLocation;

    // The last text node that was extended, with its complete text. Joining strings for each piece
    // would need quadratic time for a table with misplaced text in every row, because all of it
    // becomes one node.
    private readonly CharacterBuffer _extendedText = new();

    private Text? _extendedNode;

    // The names of all markers in the markup so far. Only a template that refers to one of them has
    // to search the tree.
    private readonly HashSet<string> _markerNames = [];

    // The open templates that replace other nodes.
    private readonly Dictionary<TemplateElement, TemplatePatch> _patches = [];

    private readonly FormOwnerTracker _formOwners = new();
    private readonly ElementStates _states = new();

    // The definitions of custom elements for the outermost elements of a fragment.
    private readonly RegistryAssignment _fragmentRegistry;

    // Whether any element so far uses something else than the definitions of the document.
    private bool _hasRegistries;

    private readonly HtmlSanitizer? _sanitizer;

    // At this depth, a new element becomes a sibling of the current one instead of a child.
    private readonly int _maximumTreeDepth;

    // The places in front of a table where elements would be that the sanitizer replaces with their
    // content.
    private readonly Dictionary<Node, InsertionLocation> _replacedLocations = [];

    private AttributeMerger? _htmlAttributes;
    private AttributeMerger? _bodyAttributes;

    public OpenElementStack OpenElements { get; }

    public ActiveFormattingElements ActiveFormattingElements { get; } = new();

    public Element? Head { get; private set; }

    // The form that later controls belong to. A form inside another one is dropped.
    public FormElement? Form { get; private set; }

    // Set while misplaced content of a table is processed. That content goes in front of the table.
    public bool RedirectsToFosterParent { get; set; }

    public int NodeCount { get; private set; }

    // The newest element, which a sanitizer can have left out of the tree
    public Element? LastElement { get; private set; }

    // The elements that SelectedContentCopier fills at the end.
    public List<Element> SelectedContents { get; } = [];

    private bool IsParsingFragment => _attachmentRoot is DocumentFragment;

    private bool RequiresFosterParent => RedirectsToFosterParent && OpenElements.Current.Has(ElementTraits.FosterParenting);

    public HtmlConstructionSite(Document document, HtmlParserOptions options)
    {
        _document = document;
        _document.EncodingFinder = WebEncoding.Find;
        _attachmentRoot = document;
        _sanitizer = options.Sanitizer;
        _maximumTreeDepth = options.MaximumTreeDepth;
        OpenElements = new OpenElementStack(_sanitizer);
    }

    public HtmlConstructionSite(DocumentFragment fragment, FormElement? form, RegistryAssignment registry, HtmlParserOptions options)
    {
        _fragmentRegistry = registry;
        _hasRegistries = registry.Source is not RegistrySource.Document;
        _document = fragment.Document;
        _document.EncodingFinder = WebEncoding.Find;
        _attachmentRoot = fragment;
        _sanitizer = options.Sanitizer;
        _maximumTreeDepth = options.MaximumTreeDepth;
        Form = form;
        OpenElements = new OpenElementStack(_sanitizer);
        OpenElements.PushRoot(fragment);
    }

    // A fragment follows the mode of the document that it is made for.
    public void SetDefaultMode()
    {
        if (!IsParsingFragment)
        {
            _document.Mode = DocumentMode.Quirks;
        }
    }

    public void InsertDoctype(HtmlToken token)
    {
        var name = token.Name.ToString();
        var publicId = token.PublicIdentifier.ToString();
        var systemId = token.SystemIdentifier.ToString();
        var doctype = _document.CreateDocumentType(name, publicId, systemId);
        NodeCount++;
        InsertIntoDocument(doctype);
        _document.Mode = DoctypeModeTable.GetMode(token);
    }

    public Comment CreateComment(HtmlToken token)
    {
        NodeCount++;
        return _document.CreateComment(token.Data.ToString());
    }

    public ProcessingInstruction CreateProcessingInstruction(HtmlToken token)
    {
        NodeCount++;
        // Markup can contain targets that XML does not allow.
        var instruction = new ProcessingInstruction(_document, token.Target.ToString(), token.Data.ToString());
        if (TemplatePatch.GetMarkerName(instruction) is { } name)
        {
            _markerNames.Add(name);
        }

        return instruction;
    }

    // The next three methods are for nodes other than elements and text.
    public void InsertIntoCurrent(Node node)
    {
        Attach(OpenElements.Current.Node, node);
    }

    public void InsertIntoRoot(Node node)
    {
        Attach(OpenElements.Root, node);
    }

    public void InsertIntoDocument(Node node)
    {
        Attach(_attachmentRoot, node);
    }

    public void InsertHtml(in HtmlTagToken token)
    {
        var element = CreateElement(token.Name, token.Attributes);
        InsertIntoDocument(element);
        OpenElements.Push(element);
    }

    public void InsertHead(in HtmlTagToken token)
    {
        InsertElement(token);
        Head = (Element)OpenElements.Current.Node;
    }

    // A template with a "shadowrootmode" attribute creates the shadow root of the current element,
    // and one with a "for" attribute replaces other nodes. Neither becomes a part of the tree
    // itself.
    public void InsertTemplate(in HtmlTagToken token, bool allowsShadowRoots)
    {
        var template = (TemplateElement)CreateElement(token.Name, token.Attributes);
        var parent = OpenElements.Current.Node;
        OpenElements.Push(template);
        var isKept = Sanitize(template) is SanitizerAction.Keep;
        if (isKept && allowsShadowRoots && AttachShadowRoot(template, parent as Element))
        {
            return;
        }

        // Chromium ignores an empty name.
        if (isKept && template.GetAttribute(HtmlAttribute.For) is { Length: > 0 } name && _markerNames.Contains(name))
        {
            // White space in front of the template can still be pending here. It does not belong to
            // the old content.
            var location = new InsertionLocation(parent, null);
            if (TemplatePatch.Create(template, name, location.Parent) is { } patch)
            {
                _patches.Add(template, patch);
                return;
            }
        }

        Attach(parent, template);
    }

    public void FinishTemplate(TemplateElement template)
    {
        if (_patches.Remove(template, out var patch))
        {
            patch.Finish();
        }
    }

    // The result is false if the element cannot have a shadow root or already has one. The template
    // is an ordinary one then.
    private bool AttachShadowRoot(TemplateElement template, Element? host)
    {
        var mode = template.GetAttribute(HtmlAttribute.Shadowrootmode);
        var isClosed = Ascii.EqualsIgnoreCase(mode, "closed");
        if (host is not { CanHaveShadowRoot: true, ShadowRoot: null } || (!isClosed && !Ascii.EqualsIgnoreCase(mode, "open")))
        {
            return false;
        }

        if (_sanitizer?.GetAction(host) is SanitizerAction.Replace)
        {
            return false;
        }

        var shadowRootMode = isClosed
            ? ShadowRootMode.Closed
            : ShadowRootMode.Open;
        var slotAssignment = Ascii.EqualsIgnoreCase(template.GetAttribute(HtmlAttribute.Shadowrootslotassignment), "manual")
            ? SlotAssignmentMode.Manual
            : SlotAssignmentMode.ByName;
        var options = new ShadowRootOptions(
            shadowRootMode,
            slotAssignment,
            template.GetAttribute(HtmlAttribute.Shadowrootdelegatesfocus) is not null,
            template.GetAttribute(HtmlAttribute.Shadowrootclonable) is not null,
            template.GetAttribute(HtmlAttribute.Shadowrootserializable) is not null,
            template.GetAttribute(HtmlAttribute.Shadowrootreferencetarget));
        var shadowRoot = host.AttachShadowUnchecked(options, true);
        if (template.GetAttribute(HtmlAttribute.Shadowrootcustomelementregistry) is not null)
        {
            shadowRoot.Registry = RegistryAssignment.Waiting;
            _hasRegistries = true;
        }

        template.ParserTarget = shadowRoot;
        NodeCount++;
        return true;
    }

    public void InsertForm(in HtmlTagToken token, bool isInTemplate)
    {
        InsertElement(token);
        if (!isInTemplate)
        {
            Form = (FormElement)OpenElements.Current.Node;
        }
    }

    public FormElement? ClearFormPointer()
    {
        var form = Form;
        Form = null;
        return form;
    }

    public void InsertElement(in HtmlTagToken token)
    {
        var element = CreateElement(token.Name, token.Attributes);
        InsertElement(element, true);
    }

    // For elements that cannot have content, such as <br>. They do not stay open.
    public void InsertVoidElement(in HtmlTagToken token)
    {
        var element = CreateElement(token.Name, token.Attributes);
        InsertElement(element, false);
    }

    public void InsertFormattingElement(in HtmlTagToken token)
    {
        var element = CreateElement(token.Name, token.Attributes);
        InsertElement(element, true);

        // Chromium does not repeat an element with this attribute. In browsers it marks a custom
        // element.
        if (token.Attributes.GetValue(HtmlAttribute.Is) is null)
        {
            ActiveFormattingElements.Add(element, token.Attributes);
        }
    }

    public void InsertForeignElement(ElementName name, AttributeSet attributes, bool isSelfClosing)
    {
        var element = CreateElement(name, attributes);
        InsertElement(element, !isSelfClosing);
    }

    // A second <html> or <body> only adds attributes to the first one.
    public void MergeAttributesIntoHtml(AttributeSet attributes)
    {
        if (!attributes.Entries.IsEmpty && OpenElements.Root is Element html)
        {
            _htmlAttributes ??= new AttributeMerger(html);
            _htmlAttributes.Add(attributes);
        }
    }

    public void MergeAttributesIntoBody(AttributeSet attributes)
    {
        if (!attributes.Entries.IsEmpty && OpenElements.Body is { } body)
        {
            _bodyAttributes ??= new AttributeMerger(body);
            _bodyAttributes.Add(attributes);

            // This attribute counts immediately, for all elements that follow.
            if (attributes.GetValue(HtmlAttribute.Customelementregistry) is not null)
            {
                body.Registry = RegistryAssignment.Missing;
                _hasRegistries = true;
            }
        }
    }

    public void InsertText(ReadOnlySpan<char> text)
    {
        var parentLocation = RequiresFosterParent
            ? FindFosterLocation()
            : new InsertionLocation(OpenElements.Current.Node, null);
        var location = SkipReplacedParents(parentLocation);

        // This happens with "<table>a</table>b", where the two texts belong in different places.
        if (_pendingText.Length > 0 && (location.Parent != _pendingTextLocation.Parent || location.NextSibling != _pendingTextLocation.NextSibling))
        {
            FlushPendingText();
        }

        _pendingTextLocation = location;
        _pendingText.Append(text);
    }

    public void FlushPendingText()
    {
        if (_pendingText.Length == 0)
        {
            return;
        }

        var parent = _pendingTextLocation.Parent;
        var nextSibling = _pendingTextLocation.NextSibling;
        var previousSibling = nextSibling is null
            ? parent.LastChild
            : nextSibling.PreviousSibling;
        if (previousSibling is Text previousText)
        {
            ExtendText(previousText, _pendingText.Text);
        }
        else
        {
            var data = CreateString(_pendingText.Text);
            var text = _document.CreateText(data);
            NodeCount++;
            InsertAt(_pendingTextLocation, text);
        }

        _pendingText.Clear();
    }

    // Until this call, one text node can lack its last pieces, and <html> and <body> can lack
    // attributes.
    public void Finish()
    {
        FlushPendingText();
        FinishExtendedText();
        FinishAttributes(_htmlAttributes);
        FinishAttributes(_bodyAttributes);
        SanitizeDocumentElement();
        _formOwners.Finish(_document);
        _states.Finish();
    }

    // Applies the sanitizer to a node before it becomes a part of the tree. A node that stays can
    // lose attributes.
    public SanitizerAction Sanitize(Node node)
    {
        if (_sanitizer is null)
        {
            return SanitizerAction.Keep;
        }

        var action = _sanitizer.GetAction(node);
        if (action is SanitizerAction.Keep && node is Element element)
        {
            _sanitizer.RemoveAttributes(element);
        }

        return action;
    }

    // Creates open formatting elements again whose elements were closed by the end of a block.
    public void ReconstructActiveFormattingElements()
    {
        for (var i = FindFirstClosedFormattingElement(); i < ActiveFormattingElements.Count; i++)
        {
            // Only elements follow the last marker, and the search does not go past it.
            var element = ActiveFormattingElements[i]!;
            var copy = CreateCopy(element);
            InsertElement(copy, true);
            ActiveFormattingElements.ReplaceAt(i, copy);
        }
    }

    // For formatting elements. The copy has all attributes from the markup until the sanitizer
    // removes some of them again.
    public Element CreateCopy(Element element)
    {
        return CreateElement(element.Name, ActiveFormattingElements.GetOriginalAttributes(element));
    }

    public static void RemoveFromParent(Node node)
    {
        node.Parent?.RemoveChildUnchecked(node);
    }

    public void MoveIntoElement(Node child, ContainerNode parent)
    {
        var location = new InsertionLocation(parent, null);
        Move(child, location);
    }

    // For the parent that the adoption agency selects. If that is part of a table, the child goes
    // in front of it.
    public void MoveIntoOpenElement(Node child, in OpenElement parent)
    {
        var location = parent.Has(ElementTraits.FosterParenting)
            ? FindFosterLocation()
            : new InsertionLocation(parent.Node, null);
        Move(child, location);
    }

    public void MoveContent(ContainerNode source, ContainerNode target)
    {
        foreach (var child in source.Children)
        {
            _formOwners.NotifyMoved(child);
        }

        MoveChildren(source, target);
    }

    // The target must not be inside the source.
    public static void MoveChildren(ContainerNode source, ContainerNode target)
    {
        while (source.FirstChild is { } child)
        {
            source.RemoveChildUnchecked(child);
            target.AppendChildUnchecked(child);
        }
    }

    private Element CreateElement(ElementName name, AttributeSet attributes)
    {
        NodeCount++;
        var element = _document.CreateElement(name, attributes);
        LastElement = element;
        if (name.Tag is HtmlTag.Selectedcontent)
        {
            SelectedContents.Add(element);
        }

        if (element is ScriptElement script)
        {
            script.ForcesAsynchronous = false;
        }

        _states.Add(element);
        AssignRegistry(element);

        // The "form" attribute of a field wins over its place.
        var canBelongToForm = name.Tag is HtmlTag.Img || (element.IsFormField && element.GetAttribute(HtmlAttribute.Form) is null);
        if (Form is { } form && canBelongToForm)
        {
            _formOwners.Connect(element, form);
        }

        return element;
    }

    // If the attribute is missing, the element uses the same definitions of custom elements as its
    // parent.
    private void AssignRegistry(Element element)
    {
        if (element.GetAttribute(HtmlAttribute.Customelementregistry) is not null)
        {
            element.Registry = RegistryAssignment.Missing;
            _hasRegistries = true;
            return;
        }

        if (!_hasRegistries)
        {
            return;
        }

        var location = SkipReplacedParents(new InsertionLocation(OpenElements.Current.Node, null));
        element.Registry = location.Parent == _attachmentRoot
            ? _fragmentRegistry
            : location.Parent.ChildRegistry;
    }

    private void ExtendText(Text node, ReadOnlySpan<char> text)
    {
        if (node != _extendedNode)
        {
            FinishExtendedText();
            _extendedNode = node;
            _extendedText.Append(node.Data);
        }

        _extendedText.Append(text);
    }

    // White space between elements repeats a lot, so equal pieces share one string.
    private string CreateString(ReadOnlySpan<char> text)
    {
        return text.ContainsAnyExcept(AsciiWhiteSpace.Characters)
            ? text.ToString()
            : _document.GetSharedString(text);
    }

    // The location is decided before the element is opened, because it depends on the current
    // element.
    private void InsertElement(Element element, bool staysOpen)
    {
        var requiresFosterParent = RequiresFosterParent;
        var parent = OpenElements.Current.Node;
        if (staysOpen)
        {
            OpenElements.Push(element);
        }

        if (!requiresFosterParent)
        {
            Attach(parent, element);
            return;
        }

        var location = SkipReplacedParents(FindFosterLocation());
        if (Insert(element, location) is SanitizerAction.Replace && staysOpen)
        {
            _replacedLocations[element] = location;
            OpenElements.SetHasReplacedLocation(element);
        }
    }

    private void Attach(ContainerNode parent, Node child)
    {
        var limitedParent = OpenElements.Count > _maximumTreeDepth + 1L
            ? parent.Parent ?? parent
            : parent;
        var location = new InsertionLocation(limitedParent, null);
        Insert(child, SkipReplacedParents(location));
    }

    private SanitizerAction Insert(Node child, InsertionLocation location)
    {
        // The sanitizer handles <html> at the end. Browsers do not apply it to comments outside
        // <html>.
        if (location.Parent is not Document && Sanitize(child) is not SanitizerAction.Keep and var action)
        {
            return action;
        }

        FlushPendingText();
        InsertAt(location, child);
        return SanitizerAction.Keep;
    }

    // Since the location was determined, a template or a repair can have removed the later neighbor
    // from its place. The node is dropped then, as in Chromium.
    private static void InsertAt(InsertionLocation location, Node node)
    {
        if (location.NextSibling is null || location.NextSibling.Parent == location.Parent)
        {
            location.Parent.InsertBeforeUnchecked(node, location.NextSibling);
        }
    }

    // The content of an element that the sanitizer replaces goes to the place of the element.
    private InsertionLocation SkipReplacedParents(InsertionLocation location)
    {
        if (_sanitizer is not { ReplacesElements: true } || location.Parent is not Element parent)
        {
            return location;
        }

        var index = OpenElements.IndexOf(parent);
        if (index < 0 || !OpenElements[index].IsReplaced)
        {
            return location;
        }

        var node = OpenElements[OpenElements[index].ContentIndex].Node;
        return _replacedLocations.TryGetValue(node, out var replacedLocation)
            ? replacedLocation
            : new InsertionLocation(node, null);
    }

    private void FinishAttributes(AttributeMerger? merger)
    {
        if (merger is not null)
        {
            merger.Finish();
            Sanitize(merger.Element);
        }
    }

    private void SanitizeDocumentElement()
    {
        if (_attachmentRoot == _document && _document.DocumentElement is { } root && Sanitize(root) is not SanitizerAction.Keep)
        {
            RemoveFromParent(root);
        }
    }

    private void Move(Node child, InsertionLocation unsanitizedLocation)
    {
        // The stack of open elements and the tree can disagree about what contains what, because
        // foster parenting and the depth limit change only the tree. A node must not end up inside
        // itself, so it is dropped instead.
        var location = SkipReplacedParents(unsanitizedLocation);
        var isInside = IsInside(unsanitizedLocation.Parent, child) || (location.Parent != unsanitizedLocation.Parent && IsInside(location.Parent, child));
        if (isInside)
        {
            RemoveFromParent(child);
            return;
        }

        if (location.NextSibling == child || Sanitize(child) is not SanitizerAction.Keep)
        {
            return;
        }

        if (child.Parent is { } oldParent)
        {
            oldParent.RemoveChildUnchecked(child);
            _formOwners.NotifyMoved(child);
        }

        InsertAt(location, child);
    }

    // The contents of a template count as being inside the template.
    private static bool IsInside(ContainerNode node, Node possibleAncestor)
    {
        var current = node;
        while (current is not null)
        {
            if (current == possibleAncestor)
            {
                return true;
            }

            current = current is DocumentFragment { Host: { } host }
                ? host
                : current.Parent;
        }

        return false;
    }

    // Misplaced content of a table goes in front of the table. In a template, it stays in the
    // contents.
    private InsertionLocation FindFosterLocation()
    {
        var templateIndex = OpenElements.LastIndexOf(HtmlTag.Template);
        var tableIndex = OpenElements.LastIndexOf(HtmlTag.Table);
        if (templateIndex > tableIndex)
        {
            return new InsertionLocation(OpenElements[templateIndex].Node, null);
        }

        // In a fragment for the content of a table, the table itself is not open.
        if (tableIndex < 0)
        {
            return new InsertionLocation(OpenElements.Root, null);
        }

        var table = OpenElements[tableIndex].Node;
        if (_replacedLocations.TryGetValue(table, out var replacedLocation))
        {
            return replacedLocation;
        }

        return table.Parent is null
            ? new InsertionLocation(OpenElements[tableIndex - 1].Node, null)
            : new InsertionLocation(table.Parent, table);
    }

    private int FindFirstClosedFormattingElement()
    {
        var index = ActiveFormattingElements.Count;
        while (index > 0)
        {
            var element = ActiveFormattingElements[index - 1];
            if (element is null || OpenElements.Contains(element))
            {
                break;
            }

            index--;
        }

        return index;
    }

    private void FinishExtendedText()
    {
        if (_extendedNode is null)
        {
            return;
        }

        _extendedNode.SetDataUnchecked(_extendedText.Text.ToString());
        _extendedText.Clear();
        _extendedNode = null;
    }
}
