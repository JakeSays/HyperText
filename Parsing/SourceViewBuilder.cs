/*
 * Copyright (C) 2006, 2008, 2009, 2010 Apple Inc. All rights reserved.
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
 * THIS SOFTWARE IS PROVIDED BY APPLE COMPUTER, INC. ``AS IS'' AND ANY
 * EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
 * IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR
 * PURPOSE ARE DISCLAIMED.  IN NO EVENT SHALL APPLE COMPUTER, INC. OR
 * CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL,
 * EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO,
 * PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY
 * OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
 * (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
 * OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
 */
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using HyperText.Dom;

namespace HyperText.Parsing;

// Builds a document that shows the source of another one: a table with one row for each line, and a class for each
// kind of markup, so that a style sheet can color it.
internal sealed class SourceViewBuilder
{
    private const string ClassAttribute = "class";
    private const string HrefAttribute = "href";
    private const string SrcAttribute = "src";
    private const string SrcsetAttribute = "srcset";
    private const string LineWrapClass = "line-wrap";
    private const string LineWrapLabel = "Line wrap";
    private const string DoctypeClass = "html-doctype";
    private const string EndOfFileClass = "html-end-of-file";
    private const string TagClass = "html-tag";
    private const string AttributeNameClass = "html-attribute-name";
    private const string AttributeValueClass = "html-attribute-value";
    private const string CommentClass = "html-comment";
    private const string ProcessingInstructionClass = "html-processing-instruction";
    private const string ExternalLinkClass = "html-attribute-value html-external-link";
    private const string ResourceLinkClass = "html-attribute-value html-resource-link";
    private const string BlankAddress = "about:blank";
    private const string JavaScriptScheme = "javascript:";

    private readonly Document _document;
    private readonly List<ElementAttribute> _attributes = [];
    private readonly Element _rows;

    // The element that gets the next text. Between two lines, it is the list of rows.
    private Element _current;

    // The cell for the text of the current line.
    private Element _line;

    private int _lineNumber;

    // Every line of a tag that has several gets the class of the tag.
    private bool _isInTag;

    public int NodeCount { get; private set; }

    public SourceViewBuilder(Document document, bool wrapsLines)
    {
        _document = document;
        _document.Mode = DocumentMode.NoQuirks;
        var html = Append(document, HtmlTag.Html, []);
        var head = Append(html, HtmlTag.Head, []);
        Append(head, HtmlTag.Meta, [new("name", "color-scheme"), new("content", "light dark")]);
        var body = Append(html, HtmlTag.Body, []);

        // The style sheet extends the column with the line numbers to the end of the window with this one.
        Append(body, HtmlTag.Div, [new(ClassAttribute, "line-gutter-backdrop")]);
        AppendLineWrapControl(body, wrapsLines);
        var container = Append(body, HtmlTag.Div, [new(ClassAttribute, "source-container")]);
        var table = wrapsLines
            ? Append(container, HtmlTag.Table, [new(ClassAttribute, LineWrapClass)])
            : Append(container, HtmlTag.Table, []);
        _rows = Append(table, HtmlTag.Tbody, []);
        _current = _rows;
        _line = _rows;
    }

    public void Add(HtmlToken token, ReadOnlySpan<char> source)
    {
        switch (token.Kind)
        {
            case HtmlTokenKind.Text:
                AddText(source, "", null);
                break;
            case HtmlTokenKind.StartTag:
            case HtmlTokenKind.EndTag:
                AddTag(token, source);
                break;
            case HtmlTokenKind.Comment:
                AddColoredText(source, CommentClass);
                break;
            case HtmlTokenKind.ProcessingInstruction:
                AddColoredText(source, ProcessingInstructionClass);
                break;
            case HtmlTokenKind.Doctype:
                AddColoredText(source, DoctypeClass);
                break;
            case HtmlTokenKind.EndOfFile:
                AddColoredText(source, EndOfFileClass);
                break;
            default:
                throw new UnreachableException();
        }
    }

    private void AppendLineWrapControl(Element body, bool wrapsLines)
    {
        var form = Append(body, HtmlTag.Form, [new("autocomplete", "off")]);
        var label = Append(form, HtmlTag.Label, [new(ClassAttribute, "line-wrap-control")]);
        AppendText(label, LineWrapLabel);
        var checkbox = Append(label, HtmlTag.Input, [new("type", "checkbox"), new("aria-label", LineWrapLabel)]);
        if (wrapsLines)
        {
            var name = _document.GetAttributeName("checked");
            checkbox.Attributes = checkbox.Attributes.SetValue(name, "");
        }
    }

    private void AddColoredText(ReadOnlySpan<char> source, string className)
    {
        AddText(source, className, null);
        _current = _line;
    }

    private void AddTag(HtmlToken token, ReadOnlySpan<char> source)
    {
        _current = AppendSpan(TagClass);

        // The first line of the tag already has its class at this point.
        _isInTag = true;
        var isAnchor = token.Name is "a";
        var isBase = token.Name is "base";
        var scanner = new TagSourceScanner(source);
        var position = 0;
        for (var i = 0; scanner.MoveNext(); i++)
        {
            var name = token.GetAttributeName(i);
            var value = token.GetAttributeValue(i);
            position = AddRange(source, position, scanner.Name.Start.Value, "", null);
            position = AddRange(source, position, scanner.Name.End.Value, AttributeNameClass, null);
            if (isBase && name is HrefAttribute)
            {
                Append(_current, HtmlTag.Base, [new(HrefAttribute, value.ToString())]);
            }

            position = AddRange(source, position, scanner.Value.Start.Value, "", null);
            if (name is SrcsetAttribute)
            {
                AddSourceSet(source[scanner.Value]);
                position = scanner.Value.End.Value;
                continue;
            }

            var link = name is SrcAttribute or HrefAttribute
                ? new SourceViewLink(value.ToString(), isAnchor)
                : null;
            position = AddRange(source, position, scanner.Value.End.Value, AttributeValueClass, link);
        }

        AddRange(source, position, source.Length, "", null);
        _current = _line;
        _isInTag = false;
    }

    // Returns the end.
    private int AddRange(ReadOnlySpan<char> source, int start, int end, string className, SourceViewLink? link)
    {
        if (start == end)
        {
            return end;
        }

        AddText(source[start..end], className, link);
        if (className is not "" && _current != _rows)
        {
            _current = (Element)_current.Parent!;
        }

        return end;
    }

    // Every image in the list is a link of its own.
    private void AddSourceSet(ReadOnlySpan<char> sourceSet)
    {
        var container = _current;
        while (true)
        {
            var length = sourceSet.IndexOf(',');
            var isLast = length < 0;
            var part = isLast
                ? sourceSet
                : sourceSet[..length];
            var trimmedPart = part.TrimStart(' ');
            if (trimmedPart.IsEmpty)
            {
                var partWithComma = isLast
                    ? sourceSet
                    : sourceSet[..(length + 1)];
                AddText(partWithComma, AttributeValueClass, null);
            }
            else
            {
                var urlLength = trimmedPart.IndexOf(' ');
                var url = urlLength < 0
                    ? trimmedPart
                    : trimmedPart[..urlLength];
                AddText(part, AttributeValueClass, new SourceViewLink(url.ToString(), false));
                _current = container;
                if (!isLast)
                {
                    AddText(",", AttributeValueClass, null);
                }
            }

            _current = container;
            if (isLast)
            {
                return;
            }

            sourceSet = sourceSet[(length + 1)..];
        }
    }

    // The class is empty for ordinary text.
    private void AddText(ReadOnlySpan<char> text, string className, SourceViewLink? link)
    {
        if (text.IsEmpty)
        {
            return;
        }

        while (true)
        {
            var length = text.IndexOfAny('\r', '\n');
            var isLast = length < 0;
            var line = isLast
                ? text
                : text[..length];
            if (_current == _rows)
            {
                AddLine();
            }

            if (!line.IsEmpty)
            {
                if (link is not null)
                {
                    _current = AppendLink(link);
                }
                else if (className is not "")
                {
                    _current = AppendSpan(className);
                }

                AppendText(_current, line);
            }

            if (isLast)
            {
                return;
            }

            FinishLine();
            var breakLength = text[length..] is ['\r', '\n', ..]
                ? 2
                : 1;
            text = text[(length + breakLength)..];
        }
    }

    private void AddLine()
    {
        var row = Append(_rows, HtmlTag.Tr, []);
        _lineNumber++;
        var number = _lineNumber.ToString(CultureInfo.InvariantCulture);

        // The style sheet shows the number, so that it is not a part of selected text.
        Append(row, HtmlTag.Td, [new(ClassAttribute, "line-number"), new("value", number)]);
        _line = Append(row, HtmlTag.Td, [new(ClassAttribute, "line-content")]);
        _current = _line;
        if (_isInTag)
        {
            _current = AppendSpan(TagClass);
        }
    }

    // The height of an empty line comes from the <br> element.
    private void FinishLine()
    {
        if (_current.FirstChild is null)
        {
            Append(_current, HtmlTag.Br, []);
        }

        _current = _rows;
    }

    private Element AppendSpan(string className)
    {
        if (_current == _rows)
        {
            AddLine();
        }

        return Append(_current, HtmlTag.Span, [new(ClassAttribute, className)]);
    }

    private Element AppendLink(SourceViewLink link)
    {
        var className = link.IsAnchor
            ? ExternalLinkClass
            : ResourceLinkClass;
        var address = IsJavaScript(link.Address)
            ? BlankAddress
            : link.Address;
        return Append(
            _current,
            HtmlTag.A,
            [new(ClassAttribute, className), new("target", "_blank"), new(HrefAttribute, address), new("rel", "noreferrer noopener")]);
    }

    private Element Append(ContainerNode parent, HtmlTag tag, ReadOnlySpan<KeyValuePair<string, string>> attributes)
    {
        _attributes.Clear();
        foreach (var attribute in attributes)
        {
            var name = _document.GetAttributeName(attribute.Key);
            var value = _document.GetSharedString(attribute.Value);
            var entry = new ElementAttribute(name, value);
            _attributes.Add(entry);
        }

        var element = _document.CreateElement(tag);
        element.Attributes = _document.GetSharedAttributes(CollectionsMarshal.AsSpan(_attributes));
        parent.AppendChildUnchecked(element);
        NodeCount++;
        return element;
    }

    private void AppendText(Element parent, ReadOnlySpan<char> text)
    {
        var data = _document.GetSharedString(text);
        var node = _document.CreateText(data);
        parent.AppendChildUnchecked(node);
        NodeCount++;
    }

    // URLs ignore control characters and spaces at the start, and tabs and line breaks everywhere.
    private static bool IsJavaScript(string address)
    {
        var matchedLength = 0;
        foreach (var character in address)
        {
            if (character is '\t' or '\n' or '\r' || (matchedLength == 0 && character <= ' '))
            {
                continue;
            }

            if (char.ToLowerInvariant(character) != JavaScriptScheme[matchedLength])
            {
                return false;
            }

            matchedLength++;
            if (matchedLength == JavaScriptScheme.Length)
            {
                return true;
            }
        }

        return false;
    }
}
