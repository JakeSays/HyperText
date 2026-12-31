// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Text;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Values;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Lists;
using HyperText.Layout.Positions;
using HyperText.Layout.Ruby;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Inline;

// The text, the inline elements and the boxes that a block displays in lines, all in one sequence.
internal sealed class InlineContent
{
    private const char NoBreakSpace = '\u00A0';

    // Only for the first line: the usual content of the block, the styles of the elements that the
    // line changes, and the place of each character in the usual text. The last one is null if both
    // texts have the same length.
    private readonly InlineContent? _usualContent;
    private readonly Dictionary<LayoutNode, ComputedStyle>? _lineStyles;
    private readonly int[]? _origins;

    private bool _isPrepared;
    private TextMap? _map;
    private LineCache? _lineCache;

    // The same text before the last change, as long as this one has never been laid out
    private InlineContent? _previous;
    private FinishedLines? _finishedLines;

    public LayoutBlock Block { get; }

    public FontProvider Fonts => Block.Tree.Fonts;

    // The style of the lines. This is that of the block, or that of "::first-line".
    public ComputedStyle Style { get; }

    // The same content with the styles of the first line, or null if this line looks like all
    // others
    public InlineContent? FirstLine { get; private set; }

    public List<InlineItem> Items { get; }

    public string Text { get; }

    // The text for finding the smallest useful width. An image cannot move to another line then, in
    // some old documents.
    public string TextForMeasuring { get; }

    // Whether images in a table cell stay beside each other, which is a rule for old documents
    // only.
    public bool KeepsImagesTogether { get; }

    // Whether nothing but floating and absolute boxes is in the block. Then, the block does not
    // have lines.
    public bool IsBlockLevel { get; }

    // Whether the order of the characters on the screen can differ from that in the text.
    public bool NeedsBidi { get; private set; }

    // Whether each paragraph finds its direction from its text.
    public bool HasPlainTextDirection => Block.Style.Box.UnicodeBidi is CssValueKeyword.Plaintext;

    // Whether an element has its edges in each of its lines, because of "box-decoration-break:
    // clone".
    public bool HasClonedEdges { get; }

    // Whether the first line contains a letter with the property "initial-letter".
    public bool HasInitialLetter { get; }

    // Whether ruby annotations or emphasis marks need room above or below the lines.
    public bool HasAnnotations { get; }

    // Whether the content has ruby elements, even if they lack annotations.
    public bool HasRuby { get; }

    // The direction of the first paragraph
    public bool IsRightToLeft { get; private set; }

    // The lines of the last layout, or else those from before the last change of the text. Only a
    // tree that keeps its boxes has them.
    public FinishedLines? FinishedLines
    {
        get => _finishedLines ?? _previous?._finishedLines;
        set
        {
            _finishedLines = value;
            _previous = null;
        }
    }

    // The lines from earlier attempts to find the height of columns
    public LineCache LineCache => _lineCache ??= new LineCache();

    // Where the characters come from. Only the selection and the like need this, so it does not
    // exist before.
    public TextMap Map => _map ??= CreateMap();

    public InlineContent(LayoutBlock block)
    {
        Block = block;

        // The place beside an anchor does not matter for the content.
        Style = block.OriginalStyle;
        var builder = new InlineItemsBuilder(block.Tree);
        builder.Add(block);
        Items = builder.Items;
        Text = builder.Text;
        IsBlockLevel = builder.IsBlockLevel;
        NeedsBidi = builder.NeedsBidi;
        HasClonedEdges = builder.HasClonedEdges;
        HasInitialLetter = builder.HasInitialLetter;
        HasAnnotations = builder.HasAnnotations;
        HasRuby = builder.HasRuby;
        KeepsImagesTogether = block.Tree.IsQuirksMode && block.Kind is LayoutBoxKind.TableCell && block.Style.LogicalWidth.IsKeyword;
        TextForMeasuring = KeepsImagesTogether
            ? ReplaceImages()
            : Text;
        if (block.Tree.KeepsBoxes)
        {
            ReplacePrevious();
        }
    }

    // Creates the content for the first line. As in Chrome, "text-transform" changes the whole
    // text, even if elements in it have another value.
    private InlineContent(InlineContent usualContent, ComputedStyle style)
    {
        _usualContent = usualContent;
        _isPrepared = true;
        Block = usualContent.Block;
        Style = style;
        Text = usualContent.Text;
        IsBlockLevel = usualContent.IsBlockLevel;
        NeedsBidi = usualContent.NeedsBidi;
        IsRightToLeft = usualContent.IsRightToLeft;
        HasClonedEdges = usualContent.HasClonedEdges;
        HasInitialLetter = usualContent.HasInitialLetter;
        HasAnnotations = usualContent.HasAnnotations;
        HasRuby = usualContent.HasRuby;
        KeepsImagesTogether = usualContent.KeepsImagesTogether;
        if (style.Text.TextTransform != Block.Style.Text.TextTransform)
        {
            Text = TextTransformer.Transform(usualContent.Text, style);
            _origins = TextTransformer.FindOrigins(usualContent.Text, style, Text);
        }

        _lineStyles = new Dictionary<LayoutNode, ComputedStyle> { { Block, style } };
        Items = CreateLineItems(usualContent.Items, _lineStyles);
        TextForMeasuring = KeepsImagesTogether
            ? ReplaceImages()
            : Text;
        var hasOtherGlyphs = Text != usualContent.Text || style.Font.Compare(Block.Style.Font) is StyleChange.Paint or StyleChange.Layout;
        if (hasOtherGlyphs)
        {
            ShapeText();
        }
    }

    private TextMap CreateMap()
    {
        var map = new TextMapBuilder();
        new InlineItemsBuilder(Block.Tree, map).Add(Block);
        return map.Build();
    }

    // Lays out the next line. The context contains its start.
    public LayoutResult LayoutLine(ConstraintSpace space, LineLayoutContext context)
    {
        Prepare();
        return new LineLayoutAlgorithm(this, space, context).Layout();
    }

    public MinMaxSizesResult ComputeMinMaxSizes(ConstraintSpace space, LayoutUnit floatLeftSize, LayoutUnit floatRightSize)
    {
        Prepare();
        return new LineMeasurement(this, space, floatLeftSize + floatRightSize).Compute();
    }

    public Hyphen CreateHyphen(ComputedStyle style)
    {
        var text = style.Text.HyphenateCharacter is CssStringValue value
            ? value.Text
            : Fonts.GetHyphen(style);
        return new Hyphen(text, Fonts.Shape(text, 0, text.Length, style, style.Direction.IsRightToLeft));
    }

    // The start tags before an item whose end tags are not before it.
    public List<InlineItem> FindOpenTags(int endItem)
    {
        return FindOpenTags(0, endItem);
    }

    // The same, but the tags before the start are not included. That has to be outside of all
    // elements that end later.
    public List<InlineItem> FindOpenTags(int startItem, int endItem)
    {
        var openTags = new List<InlineItem>();
        for (var i = startItem; i < endItem; i++)
        {
            if (Items[i].Kind is InlineItemKind.OpenTag)
            {
                openTags.Add(Items[i]);
            }
            else if (Items[i].Kind is InlineItemKind.CloseTag)
            {
                openTags.RemoveAt(openTags.Count - 1);
            }
        }

        return openTags;
    }

    // The style that counts again after the end of an element
    public ComputedStyle GetOuterStyle(InlineItem closeTag)
    {
        var parent = closeTag.Node.Parent!;
        return _lineStyles?.GetValueOrDefault(parent) ?? parent.Style;
    }

    // The next line after one with this content starts with the usual styles again.
    public LineContinuation CreateContinuation(
        InlinePosition position,
        ComputedStyle style,
        bool isAfterForcedBreak,
        bool isPastFirstLine,
        BlockBreakToken? blockToken,
        RubyContinuation? ruby)
    {
        if (_usualContent is null)
        {
            return new LineContinuation(position, style, isAfterForcedBreak, isPastFirstLine, blockToken, ruby);
        }

        var openTags = FindOpenTags(position.Item);
        var usualStyle = openTags.Count == 0
            ? Block.Style
            : openTags[^1].Node.Style;
        var usualRuby = ruby?.MoveTo(GetUsualPosition(ruby.AnnotationPosition));
        return new LineContinuation(GetUsualPosition(position), usualStyle, isAfterForcedBreak, isPastFirstLine, blockToken, usualRuby);
    }

    // The style at the start of a line. The line before knows the usual one.
    public ComputedStyle FindStyle(int item, ComputedStyle usualStyle)
    {
        if (_usualContent is null)
        {
            return usualStyle;
        }

        var openTags = FindOpenTags(item);
        return openTags.Count == 0
            ? Style
            : openTags[^1].Style;
    }

    // The place in the usual content of the block
    public InlinePosition GetUsualPosition(InlinePosition position)
    {
        return new InlinePosition(position.Item, GetUsualCharacter(position.Text));
    }

    // The place in this content for one in the usual content
    public InlinePosition FindPosition(InlinePosition usualPosition)
    {
        if (_origins is null)
        {
            return usualPosition;
        }

        return new InlinePosition(usualPosition.Item, FindCharacter(_origins, usualPosition.Text));
    }

    // The first character that comes from the given place or from one after it, or a negative
    // number
    private static int FindCharacter(int[] origins, int usualCharacter)
    {
        for (var i = 0; i < origins.Length; i++)
        {
            if (origins[i] >= usualCharacter)
            {
                return i;
            }
        }

        return -1;
    }

    // The finished line refers to the usual text of the block, because everything else does.
    public void RestoreCharacters(List<LineChild> children)
    {
        if (_origins is null)
        {
            return;
        }

        foreach (var child in children)
        {
            if (child is not { IsText: true, GeneratedText: null })
            {
                continue;
            }

            var start = GetUsualCharacter(child.Characters.Start);
            var end = GetUsualCharacter(child.Characters.End);
            child.Characters = new TextRange(start, end);
            child.Shape = child.Shape?.RestoreCharacters(_usualContent!.Text, start, end, _origins);
        }
    }

    // A line can also end between two characters that stand for the same one, such as "SS" for "ß".
    // The next line then starts after it.
    private int GetUsualCharacter(int character)
    {
        if (_origins is null)
        {
            return character;
        }

        while (character > 0 && character < _origins.Length - 1 && _origins[character] == _origins[character - 1])
        {
            character++;
        }

        return _origins[character];
    }

    private List<InlineItem> CreateLineItems(List<InlineItem> usualItems, Dictionary<LayoutNode, ComputedStyle> lineStyles)
    {
        // The elements around the current place, with their style in the line, or null if the line
        // does not change it
        var styles = new Stack<ComputedStyle?>();
        styles.Push(Style);
        var items = new List<InlineItem>(usualItems.Count);
        foreach (var item in usualItems)
        {
            var style = item.Style;
            switch (item.Kind)
            {
                case InlineItemKind.OpenTag:
                    var elementStyle = styles.Peek() is { } parentStyle
                        ? FirstLineStyles.Find((LayoutInline)item.Node, parentStyle)
                        : null;
                    if (elementStyle is not null)
                    {
                        lineStyles[item.Node] = elementStyle;
                    }

                    styles.Push(elementStyle);
                    style = elementStyle ?? style;
                    break;
                case InlineItemKind.CloseTag:
                    style = styles.Pop() ?? style;
                    break;
                case InlineItemKind.Text:
                case InlineItemKind.Control:
                case InlineItemKind.OpenRubyColumn:
                case InlineItemKind.CloseRubyColumn:
                case InlineItemKind.RubyPlaceholder:
                    style = styles.Peek() ?? style;
                    break;
                case InlineItemKind.Atomic:
                case InlineItemKind.InitialLetter:
                case InlineItemKind.BlockInInline:
                case InlineItemKind.Float:
                case InlineItemKind.Absolute:
                case InlineItemKind.ListMarker:
                case InlineItemKind.BidiControl:
                    break;
                default:
                    throw new InvalidOperationException($"The kind {item.Kind} is not defined.");
            }

            items.Add(item.CreateForFirstLine(style, FindCharacter(item.Start), FindCharacter(item.End)));
        }

        return items;
    }

    private int FindCharacter(int usualCharacter)
    {
        return FindPosition(new InlinePosition(0, usualCharacter)).Text;
    }

    // The texts remember their last content. This also works for an anonymous block, which is a new
    // object in every tree.
    private void ReplacePrevious()
    {
        foreach (var item in Items)
        {
            if (item.Node is LayoutText text)
            {
                _previous ??= text.Content;
                text.Content = this;
            }
        }
    }

    private string ReplaceImages()
    {
        var text = new StringBuilder(Text);
        foreach (var item in Items)
        {
            if (item.IsImage)
            {
                text[item.Start] = NoBreakSpace;
            }
        }

        return text.ToString();
    }

    // Finds the glyphs of all texts and their direction. The other methods do this if it is
    // necessary.
    public void Prepare()
    {
        if (_isPrepared)
        {
            return;
        }

        _isPrepared = true;
        if (NeedsBidi)
        {
            FindDirections();
        }

        for (var i = 0; i < Items.Count; i++)
        {
            Items[i].Index = i;
        }

        ShapeText();
        if (Block.IsCombinedText)
        {
            CombinedText.Fit(this);
        }

        if (Block.CanContainFirstLine && FirstLineStyles.Find(Block) is { } firstLineStyle)
        {
            FirstLine = new InlineContent(this, firstLineStyle);
        }
    }

    // Splits the items where the direction changes.
    private void FindDirections()
    {
        bool? isRightToLeft = HasPlainTextDirection
            ? null
            : Block.Style.Direction.IsRightToLeft;

        // Floating and absolute boxes are not a part of the text, but have an influence on its
        // direction.
        var text = new StringBuilder(Text);
        var boxCount = 0;
        foreach (var item in Items)
        {
            if (item.IsFloatOrAbsolute)
            {
                text.Insert(item.Start + boxCount, InlineItemsBuilder.ObjectReplacement);
                boxCount++;
            }
        }

        var completeText = text.ToString();
        IsRightToLeft = isRightToLeft ?? BidiAlgorithm.IsFirstLetterRightToLeft(completeText, 0, FindParagraphEnd(completeText));
        if (!IsRightToLeft && BidiAlgorithm.IsLeftToRight(completeText))
        {
            NeedsBidi = false;
            return;
        }

        var levels = BidiAlgorithm.ComputeLevels(completeText, isRightToLeft);

        var position = 0;
        for (var i = 0; i < Items.Count; i++)
        {
            var item = Items[i];
            if (item.IsFloatOrAbsolute)
            {
                item.BidiLevel = levels[position];
                position++;
                continue;
            }

            if (item.Length == 0)
            {
                // An end tag belongs to the text before it, and everything else to the text after
                // it.
                if (item.Kind is InlineItemKind.CloseTag && i > 0)
                {
                    item.BidiLevel = Items[i - 1].BidiLevel;
                }
                else if (position < levels.Length)
                {
                    item.BidiLevel = levels[position];
                }

                continue;
            }

            var level = levels[position];
            var length = 1;
            while (length < item.Length && levels[position + length] == level)
            {
                length++;
            }

            if (length < item.Length)
            {
                Items.Insert(i + 1, item.Split(item.Start + length));
            }

            item.BidiLevel = level;
            position += length;
        }
    }

    private static int FindParagraphEnd(string text)
    {
        var end = text.IndexOf('\n');
        return end < 0
            ? text.Length
            : end;
    }

    // Text with the same font is shaped as a whole, even if elements start or end within it.
    private void ShapeText()
    {
        var tree = Block.Tree;
        var allowsFirstSpace = Block.Style.PreservesSpaces || Block.IsSvgText;
        var index = 0;
        var startsParagraph = true;
        while (index < Items.Count)
        {
            var first = Items[index];
            if (first.Kind is not InlineItemKind.Text || first.Length == 0)
            {
                index++;
                if (first.Length > 0 && !first.IsFloatOrAbsolute)
                {
                    startsParagraph = first.IsForcedBreak;
                }

                continue;
            }

            var edges = FindEdges(first, startsParagraph);
            startsParagraph = false;
            if (first.TextKind is InlineTextKind.SymbolMarker)
            {
                var width = ListMarkers.GetSymbolWidth(tree, (LayoutText)first.Node);
                first.Shape = ShapedText.CreateSpace(first.Start, first.End, first.IsRightToLeft, width.ToSingle());
                index++;
                continue;
            }

            var endIndex = FindEndForShaping(index);
            var last = endIndex - 1;
            while (Items[last].Kind is not InlineItemKind.Text || Items[last].Length == 0)
            {
                last--;
            }

            var shape = Fonts.Shape(Text, first.Start, Items[last].End, first.Style, first.IsRightToLeft, edges);
            shape = LetterSpacing.Create(first.Style).Apply(shape, Text, allowsFirstSpace);
            for (; index < endIndex; index++)
            {
                var item = Items[index];
                if (item.Kind is InlineItemKind.Text && item.Length > 0)
                {
                    item.Shape = shape.Slice(item.Start, item.End);
                }
            }
        }

        AutomaticSpacing.Apply(this);
    }

    // A punctuation mark at the start of a paragraph can lose the empty half of its square.
    private LineEdges FindEdges(InlineItem item, bool startsParagraph)
    {
        if (!startsParagraph)
        {
            return LineEdges.None;
        }

        return item.Style.Font.TextSpacingTrim is CssValueKeyword.TrimStart && AsianPunctuation.IsOpen(Text[item.Start])
            ? LineEdges.StartsLine | LineEdges.TrimsStart
            : LineEdges.StartsLine;
    }

    private int FindEndForShaping(int index)
    {
        const char ZeroWidthNonJoiner = '\u200C';
        var first = Items[index];
        index++;
        while (index < Items.Count)
        {
            var item = Items[index];
            var isEnd = item.Kind switch
            {
                InlineItemKind.Text => item.Length > 0
                    && (item.TextKind is InlineTextKind.SymbolMarker
                        || item.BidiLevel != first.BidiLevel
                        || item.Style.Font.Compare(first.Style.Font) is StyleChange.Paint or StyleChange.Layout
                        || item.Style.Text.TextOrientation != first.Style.Text.TextOrientation
                        || (item.Style != first.Style && item.Node is LayoutText { HasOwnFont: true })
                        || Text[item.Start] == ZeroWidthNonJoiner),
                InlineItemKind.OpenTag => SeparatesText(item.Style, CssLogicalSide.InlineStart),
                InlineItemKind.CloseTag => SeparatesText(item.Style, CssLogicalSide.InlineEnd),
                InlineItemKind.Control => true,
                InlineItemKind.Atomic => true,
                InlineItemKind.InitialLetter => true,
                InlineItemKind.BlockInInline => true,
                InlineItemKind.Float => true,
                InlineItemKind.Absolute => true,
                InlineItemKind.ListMarker => true,
                InlineItemKind.BidiControl => true,
                InlineItemKind.OpenRubyColumn => true,
                InlineItemKind.CloseRubyColumn => true,
                InlineItemKind.RubyPlaceholder => true,
                _ => throw new InvalidOperationException($"The kind {item.Kind} is not defined."),
            };
            if (isEnd)
            {
                return index;
            }

            index++;
        }

        return index;
    }

    // Whether the edge of an element is between the letters, or the element is at another height.
    private static bool SeparatesText(ComputedStyle style, CssLogicalSide side)
    {
        var physicalSide = style.Direction.Resolve(side);
        var borders = style.Direction.ToLogical(style.Borders);
        var border = side is CssLogicalSide.InlineStart
            ? borders.InlineStart
            : borders.InlineEnd;
        return !border.IsZero
            || !style.GetPadding(physicalSide).IsWithoutEffect
            || !style.GetMargin(physicalSide).IsWithoutEffect
            || style.Box.VerticalAlign is not { IsKeyword: true, Keyword: CssValueKeyword.Baseline };
    }
}
