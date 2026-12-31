// Copyright 2019 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Text;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Dom.MathMl;
using HyperText.Layout.Blocks;
using HyperText.Layout.Constraints;
using HyperText.Layout.Formulas;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Boxes;

// A part of a formula: a text, an operator, or an arrangement of other parts.
internal sealed class LayoutFormula : LayoutBlock
{
    // Whether everything in the document can be inside, and not only parts of a formula. This is
    // the case for the row in a cell.
    private readonly bool _acceptsAll;

    private List<LayoutBox>? _parts;
    private bool? _isSpace;
    private bool _hasSearchedOperator;
    private LayoutFormula? _coreOperator;
    private FormulaOperator? _operator;

    public FormulaKind FormulaKind { get; }

    // Whether the box contains lines of text instead of other parts.
    public bool IsTextual => FormulaKinds.IsText(FormulaKind);

    // Whether this is the whole formula.
    public bool IsRoot => IsElement(this, "math");

    // Whether this is the empty element between the pairs after the base and those before it.
    public bool IsScriptSeparator => IsElement(this, "mprescripts");

    // Whether the formula has a paragraph of its own.
    public bool HasDisplayStyle => Style.User.MathStyle is CssValueKeyword.Normal;

    // The text of the element, or null if it also contains other elements
    public string? ElementText { get; }

    // Whether the text needs only the room of its visible part, instead of a line with the usual
    // height.
    public bool IsTextOnly => ElementText is not null && HasLines;

    // The boxes in the element, except for absolute ones
    public List<LayoutBox> Parts => _parts ??= FindParts();

    // The properties of the operator. Only the element "mo" has them.
    public FormulaOperator Operator => _operator ??= new FormulaOperator((Element)Source!, ElementText);

    // Whether the box only separates other parts, so it does not matter for an operator beside it.
    public bool IsSpace => _isSpace ??= FindIsSpace();

    // The operator that this box consists of, apart from spaces and scripts, or null. The part
    // around the box treats it like the operator alone.
    public LayoutFormula? CoreOperator
    {
        get
        {
            if (!_hasSearchedOperator)
            {
                _coreOperator = FindCoreOperator();
                _hasSearchedOperator = true;
            }

            return _coreOperator;
        }
    }

    protected override bool CanBreak => false;

    // Whether the content of the element is in an anonymous row, because the element itself only
    // arranges a single part.
    private bool HasInnerRow => FormulaKind is FormulaKind.SquareRoot or FormulaKind.Padded;

    // Whether the number of parts fits the element. Otherwise, the parts are just beside each
    // other.
    private bool HasExpectedParts => FormulaKind switch
    {
        FormulaKind.Row or
        FormulaKind.OtherRow or
        FormulaKind.Token or
        FormulaKind.Text or
        FormulaKind.Operator or
        FormulaKind.Space or
        FormulaKind.SquareRoot or
        FormulaKind.Padded => true,
        FormulaKind.Fraction or
        FormulaKind.Root or
        FormulaKind.Subscript or
        FormulaKind.Superscript or
        FormulaKind.Underscript or
        FormulaKind.Overscript => Parts.Count == 2,
        FormulaKind.SubscriptAndSuperscript or
        FormulaKind.UnderscriptAndOverscript => Parts.Count == 3,
        FormulaKind.Multiscripts => HasPairedScripts(),
        _ => throw new InvalidOperationException("The kind of the formula is not defined."),
    };

    // Whether the limits of an operator are beside it, because the formula is in a line of text.
    private bool HasMovedLimits => !HasDisplayStyle && Parts[0] is LayoutFormula { CoreOperator.Operator.HasMovableLimits: true };

    // Whether the operator needs a larger form than the usual one.
    private bool HasSpecialOperator
    {
        get
        {
            if (!IsTextOnly || !Operator.HasCharacter || !Tree.Fonts.GetFormulaFont(Style).HasGlyph(Operator.Character))
            {
                return false;
            }

            return Operator.IsStretchy || (Operator.IsLarge && HasDisplayStyle);
        }
    }

    public LayoutFormula(LayoutTree tree, Node? source, ComputedStyle style, bool acceptsAll = false)
        : base(tree, source, style)
    {
        _acceptsAll = acceptsAll;
        FormulaKind = FormulaKinds.Find(source);
        HasInlineChildren = IsTextual;
        ElementText = IsTextual
            ? FindText((Element)source!)
            : null;
    }

    // Creates the row for the content of a box that arranges a single part.
    public static LayoutFormula CreateRow(LayoutBox parent, bool acceptsAll)
    {
        var style = parent.Tree.CreateAnonymousStyle(parent.Style, new StyleDisplay(CssValueKeyword.Block, CssValueKeyword.Math));
        return new LayoutFormula(parent.Tree, null, style, acceptsAll);
    }

    private static bool IsElement(LayoutBox box, string name)
    {
        return box is { Source: MathMlElement element, PseudoElement: null } && element.Name.LocalName == name;
    }

    // Whether a node can be in the box. Text between the parts of a formula is not displayed.
    public bool Accepts(LayoutNode child)
    {
        return _acceptsAll
            || IsTextual
            || (FormulaKind is not FormulaKind.Space && child is LayoutBox { Source: MathMlElement, PseudoElement: null });
    }

    public override void Add(LayoutNode child)
    {
        if (!Accepts(child))
        {
            return;
        }

        if (!HasInnerRow)
        {
            base.Add(child);
            return;
        }

        if (LastChild is not LayoutFormula row)
        {
            row = CreateRow(this, false);
            Append(row);
        }

        child.Parent = row;
        row.Add(child);
    }

    protected override LayoutResult Layout(ConstraintSpace space, BoxGeometry geometry, BreakInput input)
    {
        return CreateAlgorithm(space, geometry) is { } algorithm
            ? algorithm.Layout()
            : BlockLayoutAlgorithm.Layout(this, space, geometry, input);
    }

    protected override MinMaxSizesResult MeasureContent(
        ConstraintSpace space,
        BoxGeometry geometry,
        LayoutUnit floatLeftSize,
        LayoutUnit floatRightSize)
    {
        return CreateAlgorithm(space, geometry) is { } algorithm
            ? algorithm.ComputeMinMaxSizes()
            : new BlockLayoutAlgorithm(this, space, geometry).ComputeMinMaxSizes(floatLeftSize, floatRightSize);
    }

    protected override bool FindFormattingContext()
    {
        return true;
    }

    // The result is null for a text with other elements in it, which has usual lines.
    private FormulaLayoutAlgorithm? CreateAlgorithm(ConstraintSpace space, BoxGeometry geometry)
    {
        if (!HasExpectedParts)
        {
            return new RowLayout(this, space, geometry);
        }

        switch (FormulaKind)
        {
            case FormulaKind.Row:
            case FormulaKind.OtherRow:
                return new RowLayout(this, space, geometry);
            case FormulaKind.Operator when HasSpecialOperator:
                return new OperatorLayout(this, space, geometry);
            case FormulaKind.Token:
            case FormulaKind.Text:
            case FormulaKind.Operator:
                return IsTextOnly
                    ? new TokenLayout(this, space, geometry)
                    : null;
            case FormulaKind.Space:
                return new SpaceLayout(this, space, geometry);
            case FormulaKind.Fraction:
                return new FractionLayout(this, space, geometry);
            case FormulaKind.SquareRoot:
            case FormulaKind.Root:
                return new RootLayout(this, space, geometry);
            case FormulaKind.Padded:
                return new PaddedLayout(this, space, geometry);
            case FormulaKind.Subscript:
            case FormulaKind.Superscript:
            case FormulaKind.SubscriptAndSuperscript:
            case FormulaKind.Multiscripts:
                return new ScriptLayout(this, space, geometry);
            case FormulaKind.Underscript:
            case FormulaKind.Overscript:
            case FormulaKind.UnderscriptAndOverscript:
                return HasMovedLimits
                    ? new ScriptLayout(this, space, geometry)
                    : new LimitLayout(this, space, geometry);
            default:
                throw new InvalidOperationException($"The kind {FormulaKind} is not defined.");
        }
    }

    // The text only counts if nothing but text and comments are in the element.
    private static string? FindText(Element element)
    {
        var text = new StringBuilder();
        for (var child = element.FirstChild; child is not null; child = child.NextSibling)
        {
            switch (child)
            {
                case Dom.Text node:
                    text.Append(node.Data);
                    break;
                case CharacterData:
                    break;
                default:
                    return null;
            }
        }

        return text.ToString();
    }

    private List<LayoutBox> FindParts()
    {
        var parts = new List<LayoutBox>(Children.Count);
        foreach (var child in Children)
        {
            if (child is LayoutBox { IsAbsolute: false } box)
            {
                parts.Add(box);
            }
        }

        return parts;
    }

    // Whether each script has a partner, and the pairs before the base are separate from those
    // after it.
    private bool HasPairedScripts()
    {
        if (Parts.Count == 0 || Parts[0] is LayoutFormula { IsScriptSeparator: true })
        {
            return false;
        }

        var hasSeparator = false;
        var isEven = true;
        for (var i = 1; i < Parts.Count; i++)
        {
            if (Parts[i] is not LayoutFormula { IsScriptSeparator: true })
            {
                isEven = !isEven;
                continue;
            }

            if (hasSeparator || !isEven)
            {
                return false;
            }

            hasSeparator = true;
        }

        return isEven;
    }

    private bool FindIsSpace()
    {
        return FormulaKind is FormulaKind.Text or FormulaKind.Space
            || (FormulaKind is FormulaKind.Row or FormulaKind.Padded && Parts.TrueForAll(static part => part is LayoutFormula { IsSpace: true }));
    }

    private LayoutFormula? FindCoreOperator()
    {
        if (FormulaKind is FormulaKind.Operator)
        {
            return this;
        }

        if (FormulaKind is FormulaKind.Fraction || FormulaKinds.HasScripts(FormulaKind))
        {
            return Parts.Count == 0
                ? null
                : (Parts[0] as LayoutFormula)?.CoreOperator;
        }

        if (FormulaKind is not (FormulaKind.Row or FormulaKind.Padded))
        {
            return null;
        }

        // A row counts as an operator if it does not contain anything else but spaces.
        LayoutFormula? result = null;
        foreach (var part in Parts)
        {
            if (part is LayoutFormula { IsSpace: true })
            {
                continue;
            }

            if (result is not null || part is not LayoutFormula { CoreOperator: { } coreOperator })
            {
                return null;
            }

            result = coreOperator;
        }

        return result;
    }
}
