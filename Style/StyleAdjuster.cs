using System;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Selectors;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.MathMl;
using HyperText.Dom.Svg;
using HyperText.Style.Values;

namespace HyperText.Style;

// Changes the values that a certain element or its surroundings do not support. For example, a
// floating box is always a block. Most of these rules are in CSS Display and CSS Overflow, and the
// others exist because documents depend on them.
internal sealed class StyleAdjuster
{
    // The space and the border around the content
    private static readonly ImmutableArray<CssPropertyId> BoxProperties =
    [
        CssPropertyId.PaddingTop,
        CssPropertyId.PaddingRight,
        CssPropertyId.PaddingBottom,
        CssPropertyId.PaddingLeft,
        CssPropertyId.BorderImageSource,
        CssPropertyId.BorderImageSlice,
        CssPropertyId.BorderImageWidth,
        CssPropertyId.BorderImageOutset,
        CssPropertyId.BorderImageRepeat,
        CssPropertyId.BorderTopStyle,
        CssPropertyId.BorderTopWidth,
        CssPropertyId.BorderTopColor,
        CssPropertyId.BorderRightStyle,
        CssPropertyId.BorderRightWidth,
        CssPropertyId.BorderRightColor,
        CssPropertyId.BorderBottomStyle,
        CssPropertyId.BorderBottomWidth,
        CssPropertyId.BorderBottomColor,
        CssPropertyId.BorderLeftStyle,
        CssPropertyId.BorderLeftWidth,
        CssPropertyId.BorderLeftColor,
        CssPropertyId.BorderTopLeftRadius,
        CssPropertyId.BorderTopRightRadius,
        CssPropertyId.BorderBottomLeftRadius,
        CssPropertyId.BorderBottomRightRadius,
    ];

    private readonly StyleBuilder _builder;

    // The style of the closest ancestor with a box
    private readonly ComputedStyle _layoutParent;

    private StyleAdjuster(StyleBuilder builder, ComputedStyle layoutParent)
    {
        _builder = builder;
        _layoutParent = layoutParent;
    }

    public static void Adjust(StyleBuilder builder, Element element, ComputedStyle layoutParent)
    {
        new StyleAdjuster(builder, layoutParent).AdjustElement(element);
    }

    // The part belongs to the element with the layout style.
    public static void AdjustPart(StyleBuilder builder, CssPseudoElement part, string name, Element element, ComputedStyle layoutParent)
    {
        var adjuster = new StyleAdjuster(builder, layoutParent);
        adjuster.AdjustPart(part);
        if (builder.Rare.Appearance is not CssValueKeyword.None)
        {
            adjuster.AdjustPartSize(ControlTheme.FindPart(builder, part, name, element));
        }
    }

    private void AdjustElement(Element element)
    {
        var isRoot = element.Parent is Document;
        if (element is HtmlElement htmlElement)
        {
            AdjustHtml(htmlElement);
        }

        var isInTopLayer = element is DialogElement { IsModal: true } or HtmlElement { IsPopoverOpen: true };
        if (isInTopLayer && !_builder.Box.Display.IsNone && !IsOutOfFlow())
        {
            _builder.ChangeBox().Position = CssValueKeyword.Absolute;
        }

        // Only the browser itself can move an element above all others.
        var overlay = isInTopLayer
            ? CssValueKeyword.Auto
            : CssValueKeyword.None;
        if (_builder.Rare.Overlay != overlay)
        {
            _builder.ChangeRare().Overlay = overlay;
        }

        // A value such as "legacy center" is for elements like "center", which also align the
        // blocks in all of their descendants.
        if (_builder.Flex.JustifyItems is CssKeywordValue { Keyword: CssValueKeyword.Legacy }
            && _layoutParent.Flex.JustifyItems is CssPairValue { First: CssKeywordValue { Keyword: CssValueKeyword.Legacy } } alignment)
        {
            _builder.ChangeFlex().JustifyItems = alignment;
        }

        var isInnerSvg = element is SvgElement && !IsOutermostSvg(element);
        if (isInnerSvg && _builder.Box.Position is not CssValueKeyword.Static)
        {
            _builder.ChangeBox().Position = CssValueKeyword.Static;
        }

        if (!_builder.Box.Display.IsNone)
        {
            AdjustDisplay(isRoot, element is not MathMlElement);

            // A cell in a formula contains an anonymous row, so its children are blocks like those
            // of every row.
            var isInFormulaCell = _layoutParent.Box.Display.Outside is CssValueKeyword.TableCell
                && element.GetComposedParent() is MathMlElement { Name.LocalName: "mtd" };
            if (isInFormulaCell && !_builder.Box.Display.IsContents)
            {
                SetDisplay(_builder.Box.Display.ToBlock());
            }
        }

        if (element is SvgElement)
        {
            AdjustSvg(element);
        }
        else if (element is MathMlElement && _builder.Box.Display.IsContents)
        {
            SetDisplay(StyleDisplay.None);
        }

        // Only a part such as "::before" can lack content.
        if (_builder.Rare.Content is CssKeywordValue { Keyword: CssValueKeyword.None })
        {
            _builder.ChangeRare().Content = CssKeywordValue.Create(CssValueKeyword.Normal);
        }

        AdjustOverflow();
        AdjustEditing();
        if (_builder.Rare.Appearance is not CssValueKeyword.None)
        {
            AdjustControl(element);
        }

        var isReplacedLine = !isInnerSvg && element is SvgElement or CanvasElement;
        AddDecorations(isReplacedLine);
    }

    private void AdjustControl(Element element)
    {
        var display = _builder.Box.Display;
        if (ControlTheme.FindUsual(element) is not ControlAppearance.None)
        {
            if (display.IsTablePart || (display.IsInline && !display.IsListItem && display.Inside is CssValueKeyword.Flow or CssValueKeyword.Table))
            {
                SetDisplay(StyleDisplay.InlineBlock);
            }
            else if (display.IsBlock && (display.Inside is CssValueKeyword.Table || (display.IsListItem && display.Inside is CssValueKeyword.Flow)))
            {
                SetDisplay(StyleDisplay.Block);
            }
        }

        var appearance = ControlTheme.FindActual(_builder, element);
        if (appearance is ControlAppearance.None)
        {
            return;
        }

        _builder.ChangeRare().ControlAppearance = appearance;
        switch (appearance)
        {
            case ControlAppearance.CheckBox:
                ResetBox();
                break;
            case ControlAppearance.RadioButton:
                ResetBox();
                SetCircle();
                break;
            case ControlAppearance.MenuList:
            case ControlAppearance.MenuListButton:
            case ControlAppearance.PushButton:
                _builder.Reset(CssPropertyId.LineHeight);
                break;
        }
    }

    // The theme draws a border of its own.
    private void ResetBox()
    {
        foreach (var property in BoxProperties)
        {
            _builder.Reset(property);
        }
    }

    // Outlines and shadows follow the shape of the border.
    private void SetCircle()
    {
        const double HalfPercentage = 50;
        var half = CssNumericValue.Create(HalfPercentage, CssUnit.Percentage);
        var radius = new CssPairValue(half, half);
        var border = _builder.ChangeBorder();
        border.BorderTopLeftRadius = radius;
        border.BorderTopRightRadius = radius;
        border.BorderBottomLeftRadius = radius;
        border.BorderBottomRightRadius = radius;
    }

    private void AdjustPart(CssPseudoElement part)
    {
        if (part is CssPseudoElement.Backdrop && !IsOutOfFlow())
        {
            _builder.ChangeBox().Position = CssValueKeyword.Absolute;
        }
        else if (part is CssPseudoElement.ScrollMarkerGroup && !_builder.Box.Display.IsNone)
        {
            SetDisplay(_builder.Box.Display.ToBlock());
        }
        else if (part is CssPseudoElement.Before or CssPseudoElement.After && _builder.Rare.Content is CssKeywordValue)
        {
            // These parts only exist if they have content.
            _builder.ChangeRare().Content = CssKeywordValue.Create(CssValueKeyword.None);
        }
        else if (part is CssPseudoElement.Marker)
        {
            AdjustMarker();
        }

        if (!_builder.Box.Display.IsNone)
        {
            AdjustDisplay(false, true, part is CssPseudoElement.InnerElement or CssPseudoElement.FileSelectorButton or CssPseudoElement.Placeholder);
            if (part is CssPseudoElement.FirstLetter)
            {
                // The letter cannot float anymore if it is in ruby text.
                var letterDisplay = IsFloating()
                    ? StyleDisplay.Block
                    : StyleDisplay.Inline;
                SetDisplay(letterDisplay);
            }
        }

        AdjustOverflow();
        AddDecorations(false);
    }

    // The theme defines the size of these parts.
    private void AdjustPartSize(ControlAppearance appearance)
    {
        const float ThumbSize = 16;
        const float SpinButtonWidth = 15;
        const float CancelButtonSize = 9;
        const float SmallestCancelButtonSize = 5;
        const float LargestCancelButtonSize = 21;
        const float UsualFontSize = 13;
        _builder.ChangeRare().ControlAppearance = appearance;
        switch (appearance)
        {
            case ControlAppearance.PushButton:
                _builder.Reset(CssPropertyId.LineHeight);
                break;
            case ControlAppearance.SliderThumb:
                SetSize(ThumbSize * _builder.EffectiveZoom);
                break;
            case ControlAppearance.SearchCancelButton:
                var size = CancelButtonSize * _builder.Font.FontSize / UsualFontSize;
                SetSize(MathF.Round(float.Clamp(size, SmallestCancelButtonSize, LargestCancelButtonSize), MidpointRounding.AwayFromZero));
                break;
            case ControlAppearance.SpinButton:
                var width = StyleLength.CreatePixels(SpinButtonWidth * _builder.EffectiveZoom);
                var box = _builder.ChangeBox();
                if (_builder.Text.WritingMode is CssValueKeyword.HorizontalTb)
                {
                    box.Width = width;
                    box.MinWidth = width;
                }
                else
                {
                    box.Height = width;
                    box.MinHeight = width;
                }

                break;
            case ControlAppearance.Button:
            case ControlAppearance.CalendarButton:
            case ControlAppearance.ClockButton:
            case ControlAppearance.None:
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(appearance), appearance, "A part of a field does not have this appearance.");
        }
    }

    private void SetSize(float size)
    {
        var length = StyleLength.CreatePixels(size);
        var box = _builder.ChangeBox();
        box.Width = length;
        box.Height = length;
    }

    // A marker is either a part of the text, or a box beside it. The spaces at its end always count
    // in the box.
    private void AdjustMarker()
    {
        var isInText = _layoutParent.Box.Display is { IsInline: true, IsListItem: true, Inside: CssValueKeyword.Flow };
        if (isInText || _layoutParent.List.ListStylePosition is CssValueKeyword.Inside)
        {
            return;
        }

        SetDisplay(StyleDisplay.InlineBlock);
        var text = _builder.ChangeText();
        text.WhiteSpaceCollapse = CssValueKeyword.Preserve;
        text.TextWrapMode = CssValueKeyword.Nowrap;
    }

    private void SetDisplay(StyleDisplay display)
    {
        var originalDisplay = _builder.Box.OriginalDisplay;
        if (_builder.Box.Display != display)
        {
            var box = _builder.ChangeBox();
            box.Display = display;
            box.OriginalDisplay = originalDisplay;
        }
    }

    private bool IsFloating()
    {
        return _builder.Box.Float is not CssValueKeyword.None;
    }

    private bool IsOutOfFlow()
    {
        return _builder.Box.Position is CssValueKeyword.Absolute or CssValueKeyword.Fixed;
    }

    private void AdjustHtml(HtmlElement element)
    {
        var display = _builder.Box.Display;
        switch (element.Tag)
        {
            case HtmlTag.Table:
                // A table is moved by these words, but does not hand them on to its content.
                if (_builder.Text.TextAlign is CssValueKeyword.WebkitLeft or CssValueKeyword.WebkitCenter or CssValueKeyword.WebkitRight)
                {
                    _builder.ChangeText().TextAlign = CssValueKeyword.Start;
                }

                break;
            case HtmlTag.Frame:
            case HtmlTag.Frameset:
                var box = _builder.ChangeBox();
                box.Position = CssValueKeyword.Static;
                box.Display = StyleDisplay.Block;
                box.Float = CssValueKeyword.None;
                break;
            case HtmlTag.Legend:
                if (!display.IsContents && !display.IsNone)
                {
                    SetDisplay(display.ToBlock());
                }

                break;
            case HtmlTag.Marquee:
                _builder.ChangeBox().OverflowX = CssValueKeyword.Hidden;
                _builder.ChangeBox().OverflowY = CssValueKeyword.Hidden;
                break;
            case HtmlTag.Textarea:
                if (_builder.Box.OverflowX is CssValueKeyword.Visible)
                {
                    _builder.ChangeBox().OverflowX = CssValueKeyword.Auto;
                }

                if (_builder.Box.OverflowY is CssValueKeyword.Visible)
                {
                    _builder.ChangeBox().OverflowY = CssValueKeyword.Auto;
                }

                break;
        }

        // These elements do not have content that could stay behind.
        if (display.IsContents && IsReplaced(element.Tag))
        {
            SetDisplay(StyleDisplay.None);
        }
    }

    private static bool IsReplaced(HtmlTag tag)
    {
        return tag is
            HtmlTag.Audio or
            HtmlTag.Br or
            HtmlTag.Canvas or
            HtmlTag.Embed or
            HtmlTag.Iframe or
            HtmlTag.Img or
            HtmlTag.Input or
            HtmlTag.Meter or
            HtmlTag.Object or
            HtmlTag.Progress or
            HtmlTag.Select or
            HtmlTag.Textarea or
            HtmlTag.Video or
            HtmlTag.Wbr;
    }

    private void AdjustDisplay(bool isRoot, bool resetsMath, bool isFieldPart = false)
    {
        var display = _builder.Box.Display;
        if (isRoot || (!display.IsContents && (IsOutOfFlow() || IsFloating())))
        {
            var blockDisplay = isRoot && display.IsContents
                ? StyleDisplay.Block
                : display.ToBlock();
            SetDisplay(blockDisplay);
        }

        if (resetsMath && _builder.Box.Display.Inside is CssValueKeyword.Math)
        {
            var usualDisplay = _builder.Box.Display.IsBlock
                ? StyleDisplay.Block
                : StyleDisplay.Inline;
            SetDisplay(usualDisplay);
        }

        // The children of a flexible box or of a grid are blocks. The old flexible box puts its
        // inline children into one block. The type of a form field does not have any influence on
        // its parts.
        var parentInside = _layoutParent.Box.Display.Inside;
        if (parentInside is CssValueKeyword.Flex or CssValueKeyword.Grid or CssValueKeyword.Math
            && !isFieldPart
            && !_builder.Box.Display.IsContents)
        {
            SetDisplay(_builder.Box.Display.ToBlock());
        }

        // Everything in ruby text is a part of the line.
        _builder.IsInRuby = _layoutParent.HasOnlyInlineChildren && !IsOutOfFlow();
        if (_builder.IsInRuby)
        {
            if (IsFloating())
            {
                _builder.ChangeBox().Float = CssValueKeyword.None;
            }

            SetDisplay(_builder.Box.Display.ToInline());
        }

        AdjustWritingMode();
        AdjustLineClamp();
    }

    // Text with another direction of the lines needs a box of its own. Rows and columns always have
    // the direction of the table.
    private void AdjustWritingMode()
    {
        var parent = _layoutParent.Text;
        if (_builder.Text.WritingMode == parent.WritingMode && _builder.Text.TextOrientation == parent.TextOrientation)
        {
            return;
        }

        var display = _builder.Box.Display;
        if (display.IsTablePart && display.Outside is not (CssValueKeyword.TableCell or CssValueKeyword.TableCaption))
        {
            _builder.ChangeText().WritingMode = parent.WritingMode;
            _builder.ChangeText().TextOrientation = parent.TextOrientation;
        }
        else if (display == StyleDisplay.Inline && _builder.Text.WritingMode != parent.WritingMode)
        {
            SetDisplay(StyleDisplay.InlineBlock);
        }
    }

    // The old way to limit the number of lines needs an old flexible box, which becomes a usual
    // block then.
    private void AdjustLineClamp()
    {
        var display = _builder.Box.Display;
        if (display.Inside is CssValueKeyword.WebkitBox
            && !_builder.Box.WebkitLineClamp.IsNone
            && _builder.Flex.WebkitBoxOrient is CssValueKeyword.Vertical or CssValueKeyword.BlockAxis)
        {
            SetDisplay(new StyleDisplay(display.Outside, CssValueKeyword.FlowRoot));
        }
    }

    // If only one direction scrolls, the other one cannot stay visible.
    private void AdjustOverflow()
    {
        var x = _builder.Box.OverflowX;
        var y = _builder.Box.OverflowY;
        if (x is CssValueKeyword.Visible && y is CssValueKeyword.Visible)
        {
            return;
        }

        var scrollsX = x is not (CssValueKeyword.Visible or CssValueKeyword.Clip);
        var scrollsY = y is not (CssValueKeyword.Visible or CssValueKeyword.Clip);
        if ((scrollsX || scrollsY) && _builder.Box.Display.Inside is CssValueKeyword.Table)
        {
            // A table does not scroll, and can only hide content in both directions together.
            var hidesBoth = x is CssValueKeyword.Hidden && y is CssValueKeyword.Hidden;
            x = hidesBoth
                ? CssValueKeyword.Hidden
                : CssValueKeyword.Visible;
            y = x;
        }
        else if (scrollsY && x is CssValueKeyword.Visible)
        {
            x = CssValueKeyword.Auto;
        }
        else if (scrollsX && y is CssValueKeyword.Visible)
        {
            y = CssValueKeyword.Auto;
        }

        x = ReplaceOverlay(x);
        y = ReplaceOverlay(y);
        if (x != _builder.Box.OverflowX || y != _builder.Box.OverflowY)
        {
            _builder.ChangeBox().OverflowX = x;
            _builder.ChangeBox().OverflowY = y;
        }
    }

    // An old word for "auto"
    private static CssValueKeyword ReplaceOverlay(CssValueKeyword overflow)
    {
        return overflow is CssValueKeyword.Overlay
            ? CssValueKeyword.Auto
            : overflow;
    }

    // Spaces that disappear would confuse the user while typing plain text.
    private void AdjustEditing()
    {
        if (_builder.User.WebkitUserModify is not CssValueKeyword.ReadWritePlaintextOnly)
        {
            return;
        }

        var collapse = _builder.Text.WhiteSpaceCollapse;
        if (collapse is CssValueKeyword.Collapse or CssValueKeyword.PreserveBreaks)
        {
            _builder.ChangeText().WhiteSpaceCollapse = CssValueKeyword.Preserve;
        }
    }

    // Only a few SVG elements can disappear and leave their content in place.
    private void AdjustSvg(Element element)
    {
        var tag = element.Name.LocalName;
        var display = _builder.Box.Display;
        if (!display.IsNone)
        {
            // SVG does not have marks at the letters, and lines always have their usual place.
            _builder.Reset(CssPropertyId.TextEmphasisStyle);
            _builder.Reset(CssPropertyId.TextUnderlineOffset);
            _builder.Reset(CssPropertyId.TextUnderlinePosition);
        }

        if (display.IsContents && (IsOutermostSvg(element) || tag is not ("svg" or "g" or "use" or "tspan")))
        {
            SetDisplay(StyleDisplay.None);
        }
        else if (tag is "foreignObject" or "text" && display.IsInline)
        {
            SetDisplay(StyleDisplay.Block);
        }

        if (tag is "text")
        {
            // This text never has columns.
            _builder.Reset(CssPropertyId.ColumnCount);
            _builder.Reset(CssPropertyId.ColumnWidth);
        }
    }

    // An "<svg>" element in HTML is a box like an image. All other SVG elements are only shapes in
    // it.
    public static bool IsOutermostSvg(Element element)
    {
        return element is SvgRootElement && element.GetComposedParent() is not SvgElement { Name.LocalName: not "foreignObject" };
    }

    // The lines of an ancestor also run through this element, except if it is separate from the
    // text around it.
    private void AddDecorations(bool isReplacedLine)
    {
        var display = _builder.Box.Display;
        var isSeparate = isReplacedLine
            || IsFloating()
            || IsOutOfFlow()
            || (display.IsInline && display.Inside is not (CssValueKeyword.Flow or CssValueKeyword.Ruby))
            || display.Outside is CssValueKeyword.RubyText;
        var decorations = isSeparate
            ? []
            : _layoutParent.Text.Decorations;

        // Only an element with a box can have lines of its own. See
        // https://drafts.csswg.org/css-text-decor/#line-decoration.
        if (_builder.Decoration.TextDecorationLine is not StyleTextLines.None && !display.IsContents)
        {
            decorations = decorations.Add(CreateDecoration());
        }

        var lines = StyleTextLines.None;
        foreach (var decoration in decorations)
        {
            lines |= decoration.Lines;
        }

        // A document can set the other property, but this does not have an effect.
        if (decorations != _builder.Text.Decorations || lines != _builder.Text.WebkitTextDecorationsInEffect)
        {
            var text = _builder.ChangeText();
            text.Decorations = decorations;
            text.WebkitTextDecorationsInEffect = lines;
        }
    }

    private TextDecoration CreateDecoration()
    {
        var decoration = _builder.Decoration;
        var color = decoration.TextDecorationColor == StyleColor.Current
            ? FindLetterColor()
            : decoration.TextDecorationColor;
        return new TextDecoration(
            decoration.TextDecorationLine,
            decoration.TextDecorationStyle,
            color.Resolve(_builder.Text.Color.Resolve(default)),
            decoration.TextDecorationThickness,
            _builder.Text.TextUnderlineOffset,
            decoration.TextDecorationInset,
            _builder.Border.BoxDecorationBreak is CssValueKeyword.Clone);
    }

    // The color of the line around letters, or else the color inside of them
    private StyleColor FindLetterColor()
    {
        var text = _builder.Text;
        var hasStroke = text.WebkitTextStrokeWidth > 0
            && text.WebkitTextStrokeColor != StyleColor.Current
            && text.WebkitTextStrokeColor.Resolve(default).Alpha > 0;
        return hasStroke
            ? text.WebkitTextStrokeColor
            : text.WebkitTextFillColor;
    }
}
