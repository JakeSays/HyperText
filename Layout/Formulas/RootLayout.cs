// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;

namespace HyperText.Layout.Formulas;

// Puts the sign for a root before a part and a line above it. An index can be above the start of
// the sign.
internal sealed class RootLayout : FormulaLayoutAlgorithm
{
    private const int RootSign = 0x221A;

    // The usual distances before and after the index, in 18ths of the size of the font
    private const double LeadingUnits = 5;
    private const double TrailingUnits = -10;
    private const double UnitsPerFontSize = 18;

    // The usual height of the lower edge of the index, relative to the height of the sign
    private const float UsualIndexRaise = 0.6f;

    private readonly LayoutBox? _base;
    private readonly LayoutBox? _index;
    private readonly bool _hasSign;

    public RootLayout(LayoutFormula box, ConstraintSpace space, BoxGeometry geometry)
        : base(box, space, geometry)
    {
        _base = Parts.Count > 0
            ? Parts[0]
            : null;
        _index = Parts.Count > 1
            ? Parts[1]
            : null;
        _hasSign = Metrics.Font.HasGlyph(RootSign);
    }

    public override LayoutResult Layout()
    {
        AddAbsoluteBoxes();
        var ruleThickness = FindRuleThickness();
        var gap = FindGap();
        var extraAscender = Metrics.FindSize(FormulaConstant.RadicalExtraAscender, ruleThickness.ToSingle());
        var content = _base is null
            ? null
            : LayoutPart(_base);
        var index = _index is null
            ? null
            : LayoutPart(_index);
        var contentAscent = content?.Ascent ?? LayoutUnit.Zero;
        var contentDescent = content?.Descent ?? LayoutUnit.Zero;

        // The sign starts after the index, which can overlap with it.
        var signOffset = LayoutUnit.Zero;
        var indexOffset = LayoutUnit.Zero;
        if (index is not null)
        {
            indexOffset = FindLeadingDistance().ClampNegativeToZero();
            signOffset = index.OuterWidth + indexOffset + LayoutUnit.Max(FindTrailingDistance(), -index.OuterWidth);
        }

        var sign = _hasSign
            ? Metrics.Font.Stretch(RootSign, true, Direction.IsRightToLeft, (contentAscent + contentDescent + gap + ruleThickness).ToSingle())
            : null;
        var signWidth = LayoutUnit.FromPixels(sign?.Width ?? 0);
        var signHeight = LayoutUnit.FromPixels((sign?.Ascent + sign?.Descent) ?? 0);
        var ascent = contentAscent + gap + ruleThickness + extraAscender;
        var descent = LayoutUnit.Max(contentDescent, signHeight + extraAscender - ascent);
        var indexRaise = LayoutUnit.Zero;
        if (index is not null)
        {
            indexRaise = Metrics.FindSize(FormulaConstant.RadicalDegreeBottomRaisePercent, UsualIndexRaise) * signHeight;
            var indexHeight = index.Descent + index.Ascent;
            ascent = LayoutUnit.Max(ascent, indexRaise + indexHeight - descent);
            descent = LayoutUnit.Max(descent, descent - indexRaise + indexHeight);
        }

        var baseline = ascent + Edges.BlockStart;
        if (content is not null)
        {
            var contentOffset = Edges.InlineStart + signWidth + signOffset + content.Margins.InlineStart;
            Builder.AddResult(content.Result, new LogicalOffset(contentOffset, baseline - content.Baseline));
        }

        if (index is not null)
        {
            var offset = Edges.InlineStart + index.Margins.InlineStart + indexOffset;
            var blockOffset = index.Margins.BlockStart + baseline + descent - indexRaise - index.Descent - index.Ascent;
            Builder.AddResult(index.Result, new LogicalOffset(offset, blockOffset));
        }

        SetSize(baseline, baseline + descent + Edges.BlockEnd);
        if (sign is not null)
        {
            Builder.Formula = CreateDrawing(sign, content, signOffset, baseline - gap, ruleThickness);
        }

        return Build();
    }

    // The sign and the line above the content. As in Chrome, the height of the sign relates to the
    // baseline of the content.
    private FormulaParts CreateDrawing(StretchedSymbol sign, FormulaItem? content, LayoutUnit signOffset, LayoutUnit raisedBaseline, LayoutUnit ruleThickness)
    {
        var signWidth = LayoutUnit.FromPixels(sign.Width);
        var signAscent = LayoutUnit.FromPixels(sign.Ascent);
        var signDescent = LayoutUnit.FromPixels(sign.Descent);
        var margins = content?.Margins ?? default;
        var inlineOffset = Builder.BorderPadding.InlineStart + signOffset;

        // As in Chrome, the margin at the side of the content counts here, and not the one above
        // it.
        var blockOffset = raisedBaseline - (content?.Baseline ?? LayoutUnit.Zero) - margins.InlineStart;
        var outerSize = Direction.ToPhysical(Builder.Size);
        var drawing = new FormulaParts
        {
            Symbol = sign.Text,
            SymbolOrigin = Direction.ToPhysical(
                new LogicalOffset(inlineOffset, blockOffset + signAscent),
                outerSize,
                new PhysicalSize(signWidth, signAscent + signDescent)),
        };
        if (!ruleThickness.IsZero)
        {
            var barSize = new PhysicalSize((content?.Size.Inline ?? LayoutUnit.Zero) + margins.InlineSum, ruleThickness);
            var barOffset = Direction.ToPhysical(new LogicalOffset(inlineOffset + signWidth, blockOffset), outerSize, barSize);
            drawing.Bar = new PhysicalRect(barOffset, barSize);
        }

        return drawing;
    }

    // As in Chrome, a root with "contain: size" still has the size of its content.
    protected override MinMaxSizesResult? FindIndependentSizes()
    {
        return null;
    }

    protected override MinMaxSizesResult MeasureParts()
    {
        var sizes = default(MinMaxSizes);
        var dependsOnBlockConstraints = false;
        if (_index is not null)
        {
            var result = MeasurePart(_index);
            dependsOnBlockConstraints = result.DependsOnBlockConstraints;
            var trailingDistance = FindTrailingDistance();
            sizes = result.Sizes;
            sizes.Minimum += LayoutUnit.Max(trailingDistance, -result.Sizes.Minimum);
            sizes.Maximum += LayoutUnit.Max(trailingDistance, -result.Sizes.Maximum);
            sizes.Add(FindLeadingDistance().ClampNegativeToZero());
        }

        if (_hasSign)
        {
            AddSizes(ref sizes, Metrics.Font.MeasureWidths(RootSign, Direction.IsRightToLeft));
        }

        if (_base is not null)
        {
            var result = MeasurePart(_base);
            dependsOnBlockConstraints |= result.DependsOnBlockConstraints;
            AddSizes(ref sizes, result.Sizes);
        }

        sizes.Add(Edges.InlineSum);
        return new MinMaxSizesResult(sizes, dependsOnBlockConstraints);
    }

    private LayoutUnit FindRuleThickness()
    {
        return Metrics.FindSize(FormulaConstant.RadicalRuleThickness, Metrics.Font.UnderlineThickness);
    }

    // The space between the content and the line above it
    private LayoutUnit FindGap()
    {
        const float XHeightPart = 4;
        const float ThicknessFactor = 5;
        var thickness = Metrics.Font.UnderlineThickness;
        var defaultGap = Metrics.HasDisplayStyle
            ? thickness + (Metrics.XHeight / XHeightPart)
            : ThicknessFactor * thickness / XHeightPart;
        return Metrics.FindSize(FormulaConstant.RadicalVerticalGap, FormulaConstant.RadicalDisplayStyleVerticalGap, defaultGap);
    }

    private LayoutUnit FindLeadingDistance()
    {
        return Metrics.FindSize(FormulaConstant.RadicalKernBeforeDegree, (float)(LeadingUnits * Metrics.FontSize / UnitsPerFontSize));
    }

    private LayoutUnit FindTrailingDistance()
    {
        return Metrics.FindSize(FormulaConstant.RadicalKernAfterDegree, (float)(TrailingUnits * Metrics.FontSize / UnitsPerFontSize));
    }
}
