// Copyright 2019 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Style;
using HyperText.Style.Formulas;

namespace HyperText.Layout.Formulas;

// The sizes for the parts of a formula in one style. If the font does not define them, the standard
// "MathML Core" has a replacement for each.
internal readonly struct FormulaMetrics
{
    private const float Half = 0.5f;

    private readonly ComputedStyle _style;

    public FormulaFont Font { get; }

    // The height of the letter "x"
    public float XHeight { get; }

    // As in Chrome, distances in a formula only depend on the size in whole pixels.
    public int FontSize => (int)(_style.Font.FontSize + Half);

    // Whether the formula has a paragraph of its own, so there is more space between its parts than
    // in a line of text.
    public bool HasDisplayStyle => _style.User.MathStyle is CssValueKeyword.Normal;

    // The height of the line in a fraction above the baseline. Operators have their middle there.
    public LayoutUnit AxisHeight => FindSize(FormulaConstant.AxisHeight, XHeight / 2);

    public LayoutUnit FractionLineThickness
    {
        get
        {
            var usualThickness = FindSize(FormulaConstant.FractionRuleThickness, Font.UnderlineThickness);
            var thickness = FindSize(FormulaAttribute.LineThickness, usualThickness) ?? usualThickness;
            return thickness.ClampNegativeToZero();
        }
    }

    public FormulaMetrics(ComputedStyle style, FontProvider fonts)
    {
        _style = style;
        Font = fonts.GetFormulaFont(style);
        XHeight = fonts.GetMetrics(style).XHeight;
    }

    // A size from the font in pixels
    public LayoutUnit FindSize(FormulaConstant constant, float defaultSize)
    {
        return LayoutUnit.FromPixels(Font.FindConstant(constant) ?? defaultSize);
    }

    // The same for a size with another value in formulas that have a paragraph of their own
    public LayoutUnit FindSize(FormulaConstant constant, FormulaConstant displayConstant, float defaultSize)
    {
        var usedConstant = HasDisplayStyle
            ? displayConstant
            : constant;
        return FindSize(usedConstant, defaultSize);
    }

    // A size from an attribute of the element, or null if the attribute is missing
    public LayoutUnit? FindSize(FormulaAttribute attribute, LayoutUnit percentageBase)
    {
        return _style.FormulaSizes?.Find(attribute)?.ToLayoutUnit(percentageBase);
    }
}
