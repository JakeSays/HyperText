/*
 * Copyright (C) 2004, 2005, 2006, 2007, 2008, 2009, 2010, 2012 Apple Inc. All
 * rights reserved.
 * Copyright (C) 2005 Alexey Proskuryakov.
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
 * PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR
 * PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY
 * OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
 * (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
 * OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
 *
 * Modifications Copyright (c) Jake Helfert.
 */

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.MathMl;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Formulas;
using HyperText.Layout.Inline;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Positions;

// Turns the selected part of a page into plain text, with line breaks between blocks and tabs
// between cells.
internal sealed class PlainTextBuilder
{
    private const char Newline = '\n';
    private const char Tab = '\t';

    private readonly StringBuilder _output = new();
    private readonly PageSelection _selection;
    private readonly PageText _page;
    private readonly bool _usesOriginalCase;
    private readonly Node _startNode;
    private readonly Node _endNode;
    private readonly int _startOffset;
    private readonly int _endOffset;
    private readonly int _startPart;
    private readonly int _endPart;

    // The nodes that do not have anything visible after them. They do not need a line break at
    // their end.
    private readonly HashSet<Node> _lastNodes = [];

    // The end of the output, or zero after an image
    private char _lastCharacter;
    private bool _hasContent;
    private bool _hasText;
    private bool _isStarted;

    private PlainTextBuilder(PageSelection selection, bool usesOriginalCase)
    {
        var start = selection.Start;
        var end = selection.End;
        _selection = selection;
        _page = selection.Text;
        _usesOriginalCase = usesOriginalCase;
        _startPart = start.Part;
        _startNode = _page.Parts[start.Part].Node;
        _startOffset = start.Offset;
        _endPart = end.Part;
        _endNode = _page.Parts[end.Part].Node;
        _endOffset = end.Offset;
    }

    // "text-transform" changes the text on the screen, but copied text usually has the case of the
    // document.
    public static string Build(PageSelection selection, bool usesOriginalCase)
    {
        if (selection.Shrink() is not { } range)
        {
            return "";
        }

        var builder = new PlainTextBuilder(range, usesOriginalCase);
        builder.CollectLastNodes(range.Text.Document);
        builder.Visit(range.Text.Document, false);
        return builder._output.ToString();
    }

    private void CollectLastNodes(Node node)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        _lastNodes.Add(node);
        var children = new List<Node>();
        foreach (var child in node.ComposedChildren)
        {
            children.Add(child);
        }

        for (var i = children.Count - 1; i >= 0; i--)
        {
            CollectLastNodes(children[i]);
            if (_page.FindTextNode(children[i]) is not null)
            {
                break;
            }
        }
    }

    // The result is false after the end of the selection.
    private bool Visit(Node node, bool isClipped)
    {
        if (_selection.IsExcluded(node) || !RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return true;
        }

        var box = _page.FindTextNode(node);

        // An image can be empty because its file is missing, but it still separates the texts
        // around it.
        var isClosed = box is not null && node is not ImageElement && _page.IsClosed(box);
        isClipped = isClosed || (isClipped && box is not { IsAbsolute: true });
        if (_usesOriginalCase && node is MathMlElement formula && box is LayoutFormula { IsRoot: true } && IsWhole(_page.FindParts(node)))
        {
            // Chrome puts each sign on a line of its own, but nobody could read such a formula.
            _isStarted = true;
            if (!isClipped && box is { IsVisible: true, Style.IsSelectable: true })
            {
                AddFormula(formula, box);
            }

            return _endPart >= _page.FindParts(node).End;
        }

        _isStarted |= node == _startNode;
        if (!_isStarted)
        {
            var parts = _page.FindParts(node);
            return _startPart < parts.Start || _startPart >= parts.End || VisitChildren(node, box, isClipped);
        }

        if (node == _endNode && _endOffset == 0)
        {
            return false;
        }

        if (box is null)
        {
            // The children of an element with "display: contents" are visible. A group in an SVG
            // image can contain texts.
            return node is not (Document or SvgElement or Element { RenderingData: ElementStyle { Style.Box.Display.IsContents: true } })
                || VisitChildren(node, box, isClipped);
        }

        if (box.Style.IsSelectable)
        {
            Handle(node, box, isClipped);
        }

        if (node == _endNode && node is CharacterData)
        {
            return false;
        }

        var hasHiddenChildren = node is ImageElement or TextFieldElement or SelectElement;
        var continues = hasHiddenChildren || VisitChildren(node, box, isClipped);
        return continues && node != _endNode;
    }

    // Whether the selection contains everything in an element with some parts of the page.
    private bool IsWhole(TextRange parts)
    {
        if (parts.IsEmpty)
        {
            return false;
        }

        var startsBefore = _startPart < parts.Start || (_startPart == parts.Start && _startOffset == 0);
        var last = parts.End - 1;
        return startsBefore && (_endPart > last || (_endPart == last && _endOffset == _page.Parts[last].Length));
    }

    private void AddFormula(MathMlElement formula, LayoutNode box)
    {
        var text = FormulaText.Create(formula);
        if (text.Length == 0)
        {
            return;
        }

        Enter(formula, box);
        _output.Append(text);
        _lastCharacter = text[^1];
        _hasContent = true;
        _hasText = true;
        Leave(formula, box);
    }

    private bool VisitChildren(Node node, LayoutNode? box, bool isClipped)
    {
        var hasChildren = false;
        var hasVisibleEnd = false;
        foreach (var child in node.ComposedChildren)
        {
            if (!Visit(child, isClipped))
            {
                return false;
            }

            hasChildren = true;
            hasVisibleEnd = _page.FindTextNode(child) is not null;
        }

        var isBlock = box is LayoutBox and not LayoutReplaced && box.Parent is not null and not LayoutInline;
        if (hasChildren && _isStarted && box is not null && (hasVisibleEnd || isBlock))
        {
            Leave(node, box);
        }

        return true;
    }

    private void Handle(Node node, LayoutNode box, bool isClipped)
    {
        switch (node)
        {
            case Dom.Text text:
                if (!isClipped)
                {
                    _hasText = true;
                    AddText(text);
                }

                break;
            case LineBreakElement:
                Add(Newline);
                break;
            case ImageElement or FormFieldElement or LegendElement or MeterElement or ProgressElement:
            case not SvgRootElement when box is LayoutReplaced:
                if (!isClipped && box.IsVisible)
                {
                    _hasContent = true;
                    _lastCharacter = '\0';
                }

                break;
            default:
                Enter(node, box);
                break;
        }
    }

    private void Enter(Node node, LayoutNode box)
    {
        char? separator = null;
        if (box is LayoutTableCell cell)
        {
            separator = IsFirstCell(cell)
                ? null
                : Tab;
        }
        else if (IsSeparateBlock(node, box))
        {
            separator = Newline;
        }
        else if (box is LayoutTable { IsInlineLevel: true })
        {
            separator = ' ';
        }

        if (separator is { } character && NeedsSeparator(node))
        {
            Add(character);
        }
    }

    // A second line break in a row, or one before all text, does not separate anything.
    private bool NeedsSeparator(Node node)
    {
        if (_lastCharacter == Newline)
        {
            return false;
        }

        if (_hasContent)
        {
            return true;
        }

        var current = node;
        while (current is not null && current != _startNode)
        {
            current = current.GetComposedParent();
        }

        return current is null;
    }

    private void Leave(Node node, LayoutNode box)
    {
        if (!_hasContent)
        {
            return;
        }

        if (_hasText && IsSeparateBlock(node, box) && !_lastNodes.Contains(node))
        {
            // A paragraph has an empty line after it.
            var isParagraph = node is HtmlElement { Tag: HtmlTag.P } && box is LayoutBox;
            if (_lastCharacter != Newline)
            {
                Add(Newline);
            }
            else if (!isParagraph)
            {
                return;
            }

            if (isParagraph)
            {
                Add(Newline);
            }
        }
        else if (box is LayoutTable { IsInlineLevel: true })
        {
            Add(' ');
        }
    }

    private static bool IsFirstCell(LayoutTableCell cell)
    {
        return cell.Parent is LayoutTableRow row
            && FindFirst<LayoutTableCell>(row) == cell
            && row.Parent is LayoutTableSection section
            && FindFirst<LayoutTableRow>(section) == row
            && section.Parent is LayoutTable table
            && FindFirst<LayoutTableSection>(table) == section;
    }

    private static TNode? FindFirst<TNode>(LayoutContainer container)
        where TNode : LayoutNode
    {
        foreach (var child in container.Children)
        {
            if (child is TNode result)
            {
                return result;
            }
        }

        return null;
    }

    // Whether the content of the box is on lines of its own.
    private static bool IsSeparateBlock(Node node, LayoutNode box)
    {
        return box switch
        {
            LayoutTableCell or LayoutReplaced or LayoutListMarker => false,
            LayoutTableRow => box.Parent?.Parent is not LayoutTable { IsInlineLevel: true },
            LayoutBox { IsBody: false, IsInlineLevel: false, IsFloatingOrAbsolute: false } => node is not (OptionElement or OptionGroupElement),
            _ => false,
        };
    }

    private void AddText(Dom.Text node)
    {
        var parts = _page.FindParts(node);
        if (parts.IsEmpty)
        {
            return;
        }

        if (_page.FindLetter(node) is { } letter)
        {
            AddText(node, letter);
        }

        AddText(node, _page.Parts[parts.Start]);
    }

    private void AddText(Dom.Text node, PageTextPart part)
    {
        if (part.Content is not { } content)
        {
            return;
        }

        var start = node == _startNode
            ? _startOffset
            : 0;
        var end = node == _endNode
            ? _endOffset
            : node.Length;
        var style = part.Box.Style;
        if (!part.Box.IsVisible)
        {
            return;
        }

        for (var i = part.FirstUnit; i < part.FirstUnit + part.UnitCount; i++)
        {
            var unit = content.Map.Units[i];
            var unitStart = Math.Max(unit.NodeStart, start);
            var unitEnd = Math.Min(unit.NodeEnd, end);
            if (unit.Kind is TextMapKind.Collapsed || unitStart >= unitEnd)
            {
                continue;
            }

            // A password only consists of dots, even in a copy.
            var usesNode = _usesOriginalCase
                && style.Text.TextTransform is not CssValueKeyword.None
                && style.Text.WebkitTextSecurity is CssValueKeyword.None;
            var text = usesNode
                ? GetOriginalText(node, unitStart, unitEnd, style)
                : GetText(content, unit, unitStart, unitEnd);
            _output.Append(text);
            _lastCharacter = text[^1];
            _hasContent = true;
        }
    }

    private static string GetOriginalText(Dom.Text node, int start, int end, ComputedStyle style)
    {
        var text = node.Data[start..end];
        return style.PreservesBreaks
            ? text
            : text.Replace(Newline, ' ').Replace(Tab, ' ');
    }

    private static string GetText(InlineContent content, TextMapUnit unit, int nodeStart, int nodeEnd)
    {
        return unit.Kind is TextMapKind.Identity
            ? content.Text[unit.GetTextOffset(nodeStart)..unit.GetTextOffset(nodeEnd)]
            : content.Text[unit.TextStart..unit.TextEnd];
    }

    private void Add(char character)
    {
        _output.Append(character);
        _lastCharacter = character;
        _hasContent = true;
    }
}
