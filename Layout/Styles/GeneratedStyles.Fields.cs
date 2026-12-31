// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Properties;
using HyperText.Css.Values;
using HyperText.Layout.Forms;
using HyperText.Layout.Text;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Styles;

// The styles of the boxes in form fields that a document cannot change.
internal sealed partial class GeneratedStyles
{
    private const double FullPercentage = 100;

    // The box with the text of a text field. It has the properties of the field that matter for
    // text. The user has to see the whole text of the field with the focus, and spaces that
    // disappear would be confusing in a text that the user can change.
    public ComputedStyle CreateInnerEditor(ComputedStyle field, FontMetrics metrics, bool hasSeveralLines, bool hasFocus, bool isEditable)
    {
        var display = hasSeveralLines
            ? StyleDisplay.Block
            : StyleDisplay.FlowRoot;
        var builder = CreateChild(field, display);
        var box = builder.ChangeBox();
        box.UnicodeBidi = field.Box.UnicodeBidi;
        if (!hasFocus)
        {
            box.TextOverflow = field.Box.TextOverflow;
        }

        if (field.Rare.FieldSizing is not CssValueKeyword.Fixed)
        {
            // The cursor needs a place.
            var cursorWidth = StyleLength.CreatePixels(1);
            if (field.Direction.IsHorizontal)
            {
                box.MinWidth = cursorWidth;
            }
            else
            {
                box.MinHeight = cursorWidth;
            }
        }

        if (hasSeveralLines)
        {
            if (isEditable && field.CollapsesSpaces)
            {
                builder.ChangeText().WhiteSpaceCollapse = CssValueKeyword.Preserve;
            }

            return new ComputedStyle(builder);
        }

        var text = builder.ChangeText();
        text.WhiteSpaceCollapse = CssValueKeyword.Preserve;
        text.TextWrapMode = CssValueKeyword.Nowrap;
        text.OverflowWrap = CssValueKeyword.Normal;
        box.OverflowX = CssValueKeyword.Scroll;
        box.OverflowY = CssValueKeyword.Scroll;
        builder.ChangeScroll().ScrollbarWidth = CssValueKeyword.None;

        // A small line height would cut off the letters, and a high field does not need any.
        var lineHeight = field.GetLineHeight(metrics).ToInteger();
        var height = field.LogicalHeight;
        var isHigherThanLine = height.HasPercentage || (height.IsPixels && height.Number > lineHeight);
        if (field.Font.FontSize >= lineHeight || isHigherThanLine)
        {
            builder.Reset(CssPropertyId.LineHeight);
        }

        return new ComputedStyle(builder);
    }

    // The visible part of the text, if other things such as a button are beside it
    public ComputedStyle CreateEditingView(ComputedStyle field)
    {
        var builder = CreateChild(field, StyleDisplay.Block);
        builder.ChangeFlex().FlexGrow = 1;
        var box = builder.ChangeBox();
        box.MinWidth = StyleLength.CreatePixels(0);
        box.MinHeight = StyleLength.CreatePixels(0);
        builder.ChangeText().Direction = CssValueKeyword.Ltr;
        return new ComputedStyle(builder);
    }

    // The text in a list that only displays the selected option. The option decides about the
    // direction of its text.
    public ComputedStyle CreateMenuText(ComputedStyle list, FontMetrics metrics, ComputedStyle? option)
    {
        var builder = CreateChild(list, StyleDisplay.Block);
        var flex = builder.ChangeFlex();
        flex.FlexGrow = 1;
        flex.FlexShrink = 1;
        var box = builder.ChangeBox();
        box.MinWidth = StyleLength.CreatePixels(0);
        box.TextOverflow = list.Box.TextOverflow;
        if (list.Direction.IsHorizontal)
        {
            box.OverflowX = CssValueKeyword.Clip;
        }
        else
        {
            box.OverflowY = CssValueKeyword.Clip;
        }

        var text = builder.ChangeText();
        if (list.Text.LineHeight.IsKeyword)
        {
            text.LineHeight = StyleLength.CreatePixels((metrics.Ascent + metrics.Descent).ToSingle());
        }

        // Automatic margins never move the text above the start of a box that is too small.
        var edges = builder.ChangeEdge();
        if (BoxAlignment.Create(list.Flex.AlignItems).Position is CssValueKeyword.Center)
        {
            edges.MarginTop = StyleLength.Auto;
            edges.MarginBottom = StyleLength.Auto;
            flex.AlignSelf = CssKeywordValue.Create(CssValueKeyword.Start);
        }

        SetMargin(edges, list.Direction.Resolve(CssLogicalSide.InlineStart), MenuListTraits.GetStartSpace(list));
        SetMargin(edges, list.Direction.Resolve(CssLogicalSide.InlineEnd), MenuListTraits.GetEndSpace(list, _environment.Media.PixelRatio));
        var verticalSpace = StyleLength.CreatePixels(MenuListTraits.GetVerticalSpace(list));
        if (list.Direction.IsHorizontal)
        {
            edges.PaddingTop = verticalSpace;
            edges.PaddingBottom = verticalSpace;
        }
        else
        {
            edges.PaddingLeft = verticalSpace;
            edges.PaddingRight = verticalSpace;
        }

        if (option is not null)
        {
            text.Direction = option.Text.Direction;
            text.TextAlign = option.Text.TextAlign;
            box.UnicodeBidi = option.Box.UnicodeBidi;
        }

        return new ComputedStyle(builder);
    }

    // The filled part of a bar
    public ComputedStyle CreateBarValue(ComputedStyle style, double fraction)
    {
        var builder = Copy(style);
        var box = builder.ChangeBox();
        var length = StyleLength.CreatePercentage((float)(fraction * FullPercentage));
        var thickness = StyleLength.CreatePercentage((float)FullPercentage);
        box.Width = style.Direction.IsHorizontal
            ? length
            : thickness;
        box.Height = style.Direction.IsHorizontal
            ? thickness
            : length;
        return new ComputedStyle(builder);
    }

    // The box around the text of a date and the symbol beside it
    public ComputedStyle CreateDateContainer(ComputedStyle field)
    {
        var builder = CreateChild(field, new StyleDisplay(CssValueKeyword.Block, CssValueKeyword.Flex));
        builder.ChangeFlex().AlignItems = CssKeywordValue.Create(CssValueKeyword.Center);
        return new ComputedStyle(builder);
    }

    // The border of a "fieldset" element. The title in the border does not scroll, but only the
    // content.
    public ComputedStyle CreateFieldset(ComputedStyle style)
    {
        if (style.Box is { OverflowX: CssValueKeyword.Visible, OverflowY: CssValueKeyword.Visible })
        {
            return style;
        }

        var builder = Copy(style);
        var box = builder.ChangeBox();
        box.OverflowX = CssValueKeyword.Visible;
        box.OverflowY = CssValueKeyword.Visible;
        return new ComputedStyle(builder);
    }

    // The box for everything in a "fieldset" element except its title. The HTML Standard lists the
    // properties that apply to this box.
    public ComputedStyle CreateFieldsetContent(ComputedStyle fieldset)
    {
        var fieldsetInside = fieldset.Box.Display.Inside;
        var inside = fieldsetInside is CssValueKeyword.Flex or CssValueKeyword.Grid
            ? fieldsetInside
            : CssValueKeyword.FlowRoot;
        var builder = CreateChild(fieldset, new StyleDisplay(CssValueKeyword.Block, inside));
        var box = builder.ChangeBox();
        box.OverflowX = fieldset.Box.OverflowX;
        box.OverflowY = fieldset.Box.OverflowY;
        box.UnicodeBidi = fieldset.Box.UnicodeBidi;
        builder.ChangeScroll().ScrollbarGutter = fieldset.Scroll.ScrollbarGutter;
        var edges = builder.ChangeEdge();
        edges.PaddingTop = fieldset.Edge.PaddingTop;
        edges.PaddingRight = fieldset.Edge.PaddingRight;
        edges.PaddingBottom = fieldset.Edge.PaddingBottom;
        edges.PaddingLeft = fieldset.Edge.PaddingLeft;
        var border = builder.ChangeBorder();
        border.BorderTopLeftRadius = fieldset.Border.BorderTopLeftRadius;
        border.BorderTopRightRadius = fieldset.Border.BorderTopRightRadius;
        border.BorderBottomRightRadius = fieldset.Border.BorderBottomRightRadius;
        border.BorderBottomLeftRadius = fieldset.Border.BorderBottomLeftRadius;
        border.BoxDecorationBreak = fieldset.Border.BoxDecorationBreak;
        var flex = builder.ChangeFlex();
        flex.AlignContent = fieldset.Flex.AlignContent;
        flex.AlignItems = fieldset.Flex.AlignItems;
        flex.ColumnGap = fieldset.Flex.ColumnGap;
        flex.FlexDirection = fieldset.Flex.FlexDirection;
        flex.FlexWrap = fieldset.Flex.FlexWrap;
        flex.GridAutoColumns = fieldset.Flex.GridAutoColumns;
        flex.GridAutoFlow = fieldset.Flex.GridAutoFlow;
        flex.GridAutoRows = fieldset.Flex.GridAutoRows;
        flex.GridTemplateAreas = fieldset.Flex.GridTemplateAreas;
        flex.GridTemplateColumns = fieldset.Flex.GridTemplateColumns;
        flex.GridTemplateRows = fieldset.Flex.GridTemplateRows;
        flex.JustifyContent = fieldset.Flex.JustifyContent;
        flex.JustifyItems = fieldset.Flex.JustifyItems;
        flex.RowGap = fieldset.Flex.RowGap;
        var column = builder.ChangeColumn();
        column.ColumnCount = fieldset.Column.ColumnCount;
        column.ColumnFill = fieldset.Column.ColumnFill;
        column.ColumnHeight = fieldset.Column.ColumnHeight;
        column.ColumnWidth = fieldset.Column.ColumnWidth;
        column.ColumnWrap = fieldset.Column.ColumnWrap;
        CopyGapRules(fieldset.Column, column);
        return new ComputedStyle(builder);
    }

    private static void CopyGapRules(ColumnStyleGroup source, ColumnStyleGroup target)
    {
        target.ColumnRuleBreak = source.ColumnRuleBreak;
        target.ColumnRuleColor = source.ColumnRuleColor;
        target.ColumnRuleInsetCapEnd = source.ColumnRuleInsetCapEnd;
        target.ColumnRuleInsetCapStart = source.ColumnRuleInsetCapStart;
        target.ColumnRuleInsetJunctionEnd = source.ColumnRuleInsetJunctionEnd;
        target.ColumnRuleInsetJunctionStart = source.ColumnRuleInsetJunctionStart;
        target.ColumnRuleStyle = source.ColumnRuleStyle;
        target.ColumnRuleVisibilityItems = source.ColumnRuleVisibilityItems;
        target.ColumnRuleWidth = source.ColumnRuleWidth;
        target.RowRuleBreak = source.RowRuleBreak;
        target.RowRuleColor = source.RowRuleColor;
        target.RowRuleInsetCapEnd = source.RowRuleInsetCapEnd;
        target.RowRuleInsetCapStart = source.RowRuleInsetCapStart;
        target.RowRuleInsetJunctionEnd = source.RowRuleInsetJunctionEnd;
        target.RowRuleInsetJunctionStart = source.RowRuleInsetJunctionStart;
        target.RowRuleStyle = source.RowRuleStyle;
        target.RowRuleVisibilityItems = source.RowRuleVisibilityItems;
        target.RowRuleWidth = source.RowRuleWidth;
        target.RuleOverlap = source.RuleOverlap;
    }

    // The same box with another type
    public ComputedStyle CreateWithDisplay(ComputedStyle style, StyleDisplay display)
    {
        var builder = Copy(style);
        builder.ChangeBox().Display = display;
        return new ComputedStyle(builder);
    }

    // The same box with another length of its lines, in pixels of the screen
    public ComputedStyle CreateWithInlineSize(ComputedStyle style, float size)
    {
        var builder = Copy(style);
        var length = StyleLength.CreatePixels(size);
        if (style.Direction.IsHorizontal)
        {
            builder.ChangeBox().Width = length;
        }
        else
        {
            builder.ChangeBox().Height = length;
        }

        return new ComputedStyle(builder);
    }

    // The same box, but the user cannot see it.
    public ComputedStyle CreateInvisible(ComputedStyle style)
    {
        var builder = Copy(style);
        builder.ChangeText().Visibility = CssValueKeyword.Hidden;
        return new ComputedStyle(builder);
    }

    // The same box, but its long lines simply end at the edge.
    public ComputedStyle CreateWithoutEllipsis(ComputedStyle style)
    {
        var builder = Copy(style);
        builder.ChangeBox().TextOverflow = CssKeywordValue.Create(CssValueKeyword.Clip);
        return new ComputedStyle(builder);
    }

    // The same box with another color
    public ComputedStyle CreateFilled(ComputedStyle style, CssColor color)
    {
        var builder = Copy(style);
        builder.ChangeBackground().BackgroundColor = new StyleColor(color);
        return new ComputedStyle(builder);
    }
}
