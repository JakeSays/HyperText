// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Text;
using Std.Html.Css;
using Std.Html.Css.Properties;
using Std.Html.Css.Values;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Lists;
using Std.Html.Layout.Positions;
using Std.Html.Layout.Sizing;
using Std.Html.Layout.Styles;
using Std.Html.Layout.Text;
using Std.Html.Style;
using Std.Html.Style.Values;

namespace Std.Html.Layout.Inline;

// The text, the inline elements and the boxes that a block displays in lines, all in one sequence.
internal sealed class InlineContent
{
    private const char NoBreakSpace = '\u00A0';

    private bool _isPrepared;
    private TextMap? _map;

    // The same text before the last change, as long as this one has never been laid out
    private InlineContent? _previous;
    private FinishedLines? _finishedLines;

    public LayoutBlock Block { get; }

    public FontProvider Fonts => Block.Tree.Fonts;

    public List<InlineItem> Items { get; }

    public string Text { get; }

    // The text for finding the smallest useful width. An image cannot move to another line then, in some old documents.
    public string TextForMeasuring { get; }

    // Whether images in a table cell stay beside each other, which is a rule for old documents only.
    public bool KeepsImagesTogether { get; }

    // Whether nothing but floating and absolute boxes is in the block. Then, the block does not have lines.
    public bool IsBlockLevel { get; }

    // Whether the order of the characters on the screen can differ from that in the text.
    public bool NeedsBidi { get; private set; }

    // Whether each paragraph finds its direction from its text.
    public bool HasPlainTextDirection => Block.Style.Box.UnicodeBidi is CssValueKeyword.Plaintext;

    // The direction of the first paragraph
    public bool IsRightToLeft { get; private set; }

    // The lines of the last layout, or else those from before the last change of the text. Only a tree that keeps its boxes has them.
    public FinishedLines? FinishedLines
    {
        get => _finishedLines ?? _previous?._finishedLines;
        set
        {
            _finishedLines = value;
            _previous = null;
        }
    }

    // Where the characters come from. Only the selection and the like need this, so it does not exist before.
    public TextMap Map => _map ??= CreateMap();

    public InlineContent(LayoutBlock block)
    {
        Block = block;
        var builder = new InlineItemsBuilder(block.Tree);
        builder.Add(block);
        Items = builder.Items;
        Text = builder.Text;
        IsBlockLevel = builder.IsBlockLevel;
        NeedsBidi = builder.NeedsBidi;
        KeepsImagesTogether = block.Tree.IsQuirksMode && block.Kind is LayoutBoxKind.TableCell && block.Style.LogicalWidth.IsKeyword;
        TextForMeasuring = KeepsImagesTogether
            ? ReplaceImages()
            : Text;
        if (block.Tree.KeepsBoxes)
        {
            ReplacePrevious();
        }
    }

    private TextMap CreateMap()
    {
        var map = new TextMapBuilder();
        new InlineItemsBuilder(Block.Tree, map).Add(Block);
        return map.Build();
    }

    // Lays out the next line. The context tells where it starts.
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
        var openTags = new List<InlineItem>();
        for (var i = 0; i < endItem; i++)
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

    // The texts remember their last content. This also works for an anonymous block, which is a new object in every tree.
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

    // Finds the glyphs of all texts and their direction. The other methods do this if it is necessary.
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
    }

    // Splits the items where the direction changes.
    private void FindDirections()
    {
        bool? isRightToLeft = HasPlainTextDirection
            ? null
            : Block.Style.Direction.IsRightToLeft;

        // Floating and absolute boxes are not a part of the text, but have an influence on its direction.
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
                // An end tag belongs to the text before it, and everything else to the text after it.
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
        while (index < Items.Count)
        {
            var first = Items[index];
            if (first.Kind is not InlineItemKind.Text || first.Length == 0)
            {
                index++;
                continue;
            }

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

            var shape = Fonts.Shape(Text, first.Start, Items[last].End, first.Style, first.IsRightToLeft);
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
                        || (item.Style != first.Style && item.Node is LayoutText { HasOwnFont: true })
                        || Text[item.Start] == ZeroWidthNonJoiner),
                InlineItemKind.OpenTag => SeparatesText(item.Style, CssLogicalSide.InlineStart),
                InlineItemKind.CloseTag => SeparatesText(item.Style, CssLogicalSide.InlineEnd),
                InlineItemKind.Control => true,
                InlineItemKind.Atomic => true,
                InlineItemKind.BlockInInline => true,
                InlineItemKind.Float => true,
                InlineItemKind.Absolute => true,
                InlineItemKind.ListMarker => true,
                InlineItemKind.BidiControl => true,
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
