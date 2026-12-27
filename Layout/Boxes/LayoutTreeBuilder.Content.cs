using System;
using System.Text;
using Std.Html.Css;
using Std.Html.Css.Selectors;
using Std.Html.Css.Values;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Layout.Lists;
using Std.Html.Style;
using Std.Html.Style.Values;

namespace Std.Html.Layout.Boxes;

// The content that comes from style sheets: "::before", "::after", and the markers of list items.
internal sealed partial class LayoutTreeBuilder
{
    // The space beside a marker that is a part of the text
    private const float ImageMargin = 7;
    private const float SymbolMargin = 1;
    private const float DisclosureMargin = 0.4f;

    private readonly CounterScopes _counters = new();
    private readonly ListNumbers _listNumbers = new();

    // The number of quotes that are open at the current place
    private int _quoteDepth;

    // The number of quotation marks before the current place, whether they are visible or not
    private int _quotationMarkCount;

    private void AddGeneratedContent(Element element, ElementStyle elementStyle, CssPseudoElement part, AttachContext context)
    {
        if (elementStyle.FindPseudoElement(part) is not { } style || style.Box.Display.IsNone)
        {
            return;
        }

        var content = style.Rare.Content;
        if (content is CssKeywordValue { Keyword: CssValueKeyword.None or CssValueKeyword.Normal })
        {
            return;
        }

        if (style.Box.Display.IsContents)
        {
            AddContentParts(content, new CounterOrigin(element, part), style, context);
            return;
        }

        var node = CreateNode(element, style, part);
        node.Parent = context.Container;
        var origin = new CounterOrigin(element, part);
        _counters.Enter(origin, style);
        if (node is LayoutContainer container)
        {
            AddContentParts(content, origin, style, new AttachContext(container));
        }

        _counters.Leave(origin, style);
        context.Add(node);
    }

    // Adds the texts and images of the property "content".
    private void AddContentParts(CssValue content, CounterOrigin origin, ComputedStyle style, AttachContext context)
    {
        switch (content)
        {
            case CssListValue { Separator: CssListSeparator.Slash } alternatives:
                // The rest is only for people who cannot see the page.
                AddContentParts(alternatives.Values[0], origin, style, context);
                break;
            case CssListValue list:
                foreach (var item in list.Values)
                {
                    AddContentParts(item, origin, style, context);
                }

                break;
            case CssStringValue text:
                AddGeneratedText(text.Text, origin, style, context);
                break;
            case CssKeywordValue keyword:
                AddGeneratedText(ChangeQuote(keyword.Keyword, style), origin, style, context);
                break;
            case CssCounterTextValue counter:
                AddCounterText(counter, origin, style, context);
                break;
            case CssUrlValue url:
                var image = _tree.Images.FindImage(url.Address) ?? ReplacedContent.Missing;
                var imageStyle = _tree.CreateAnonymousStyle(style, StyleDisplay.Inline);
                context.Add(new LayoutReplaced(_tree, origin.Element, imageStyle, image, origin.Part));
                break;
        }
    }

    private void AddGeneratedText(
        string text,
        CounterOrigin origin,
        ComputedStyle style,
        AttachContext context,
        LayoutTextKind kind = LayoutTextKind.Text)
    {
        // Only a marker needs a line even if it is empty.
        if (text.Length == 0 && origin.Part is not CssPseudoElement.Marker)
        {
            return;
        }

        context.Add(new LayoutText(_tree, origin.Element, style, text, kind, origin.Part));
    }

    private void AddCounterText(CssCounterTextValue counter, CounterOrigin origin, ComputedStyle style, AttachContext context)
    {
        // The word "none" is not a style. The counter then does not have a text.
        if (counter.Style is CssIdentifierValue { Name: "none" })
        {
            AddGeneratedText("", origin, style, context);
            return;
        }

        HasCounterTexts = true;
        var counterStyle = GetCounterStyle(counter.Style);
        var numbers = _counters.FindNumbers(origin, counter.Name);
        var text = new StringBuilder();
        var levelCount = counter.Separator is null
            ? 1
            : numbers.Count;
        for (var i = levelCount; i >= 1; i--)
        {
            text.Append(_tree.CounterStyles.CreateText(counterStyle, numbers[i - 1]));
            if (i > 1)
            {
                text.Append(counter.Separator);
            }
        }

        var kind = counterStyle.Symbol is LayoutTextKind.OpenTriangle or LayoutTextKind.ClosedTriangle
            ? counterStyle.Symbol.Value
            : LayoutTextKind.Text;
        AddGeneratedText(text.ToString(), origin, style, context, kind);
    }

    private CounterStyle GetCounterStyle(CssValue value)
    {
        return value switch
        {
            CssIdentifierValue name => _tree.CounterStyles.GetStyle(name.Name),
            CssFunctionValue symbols => new CounterStyle(symbols),
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, "The value is not a counter style."),
        };
    }

    private string ChangeQuote(CssValueKeyword keyword, ComputedStyle style)
    {
        _quotationMarkCount++;
        switch (keyword)
        {
            case CssValueKeyword.OpenQuote:
                _quoteDepth++;
                return QuotationMarks.GetMark(style, _quoteDepth - 1, true);
            case CssValueKeyword.NoOpenQuote:
                _quoteDepth++;
                return "";
            case CssValueKeyword.CloseQuote when _quoteDepth > 0:
                _quoteDepth--;
                return QuotationMarks.GetMark(style, _quoteDepth, false);
            case CssValueKeyword.CloseQuote:
                return "";
            case CssValueKeyword.NoCloseQuote:
                _quoteDepth = int.Max(0, _quoteDepth - 1);
                return "";
            default:
                throw new ArgumentOutOfRangeException(nameof(keyword), keyword, "The word is not a quotation mark.");
        }
    }

    private void AddMarker(Element element, ElementStyle elementStyle, int number, bool isInline, AttachContext context)
    {
        if (elementStyle.FindPseudoElement(CssPseudoElement.Marker) is not { } style || style.Box.Display.IsNone)
        {
            return;
        }

        var origin = new CounterOrigin(element, CssPseudoElement.Marker);
        var itemStyle = elementStyle.Style;
        if (FindMarkerKind(itemStyle, style) is not { } kind)
        {
            return;
        }

        LayoutContainer marker = isInline || itemStyle.List.ListStylePosition is CssValueKeyword.Inside
            ? new LayoutInline(_tree, element, CreateInsideStyle(kind, style), CssPseudoElement.Marker)
            : new LayoutListMarker(_tree, element, style, kind);
        marker.Parent = context.Container;
        _counters.Enter(origin, style);
        var markerContext = new AttachContext(marker);
        switch (kind)
        {
            case ListMarkerKind.Content:
                AddContentParts(style.Rare.Content, origin, marker.Style, markerContext);
                break;
            case ListMarkerKind.Image:
                var imageStyle = _tree.CreateAnonymousStyle(marker.Style, StyleDisplay.Inline);
                var image = CreateMarkerImage(FindMarkerImage(itemStyle)!, imageStyle);
                markerContext.Add(new LayoutReplaced(_tree, element, imageStyle, image, CssPseudoElement.Marker));
                break;
            case ListMarkerKind.Text:
            case ListMarkerKind.Symbol:
            case ListMarkerKind.Disclosure:
                AddMarkerText(itemStyle.List.ListStyleType, number, origin, marker.Style, markerContext);
                break;
            default:
                throw new InvalidOperationException($"The kind {kind} is not defined.");
        }

        _counters.Leave(origin, style);
        context.Add(marker);
    }

    // The text for the element "details" if the document does not have a summary
    private void AddDefaultSummary(DetailsElement details, ComputedStyle style, AttachContext context)
    {
        var summaryStyle = _tree.Styles.CreateSummary(style, details.IsOpen);
        var summary = new LayoutBlock(_tree, null, summaryStyle) { Parent = context.Container };
        var plainStyle = _tree.CreateAnonymousStyle(summaryStyle, StyleDisplay.Inline);
        var marker = new LayoutInline(_tree, null, CreateInsideStyle(ListMarkerKind.Disclosure, plainStyle)) { Parent = summary };
        var origin = new CounterOrigin(details, CssPseudoElement.Marker);
        AddMarkerText(summaryStyle.List.ListStyleType, 0, origin, marker.Style, new AttachContext(marker));
        summary.Add(marker);
        summary.Add(new LayoutText(_tree, null, summaryStyle, _tree.Texts.Details));
        context.Add(summary);
    }

    // Returns null if the item does not have a marker.
    private ListMarkerKind? FindMarkerKind(ComputedStyle itemStyle, ComputedStyle markerStyle)
    {
        switch (markerStyle.Rare.Content)
        {
            case CssKeywordValue { Keyword: CssValueKeyword.Normal }:
                break;
            case CssKeywordValue { Keyword: CssValueKeyword.None }:
                return null;
            default:
                return ListMarkerKind.Content;
        }

        if (FindMarkerImage(itemStyle) is not null)
        {
            return ListMarkerKind.Image;
        }

        switch (itemStyle.List.ListStyleType)
        {
            case CssKeywordValue:
                return null;
            case CssIdentifierValue name:
                return _tree.CounterStyles.GetStyle(name.Name).Symbol switch
                {
                    null => ListMarkerKind.Text,
                    LayoutTextKind.OpenTriangle or LayoutTextKind.ClosedTriangle => ListMarkerKind.Disclosure,
                    _ => ListMarkerKind.Symbol,
                };
            default:
                return ListMarkerKind.Text;
        }
    }

    // Without the image, the item has the marker of "list-style-type".
    private ReplacedContent? FindMarkerImage(ComputedStyle itemStyle)
    {
        return itemStyle.List.ListStyleImage is CssUrlValue url
            ? _tree.Images.FindImage(url.Address)
            : null;
    }

    // An image without a size becomes as large as a bullet.
    private ReplacedContent CreateMarkerImage(ReplacedContent image, ComputedStyle style)
    {
        if (image.Width is > 0 && image.Height is > 0)
        {
            return image;
        }

        var size = (_tree.Fonts.GetMetrics(style).Ascent / 2).ToSingle() / style.EffectiveZoom;
        return new ReplacedContent(size, size, null, null, image.Image);
    }

    private void AddMarkerText(CssValue type, int number, CounterOrigin origin, ComputedStyle style, AttachContext context)
    {
        if (type is CssStringValue text)
        {
            AddGeneratedText(text.Text, origin, style, context);
            return;
        }

        // A bullet does not depend on the number.
        var counterStyle = GetCounterStyle(type);
        var usedNumber = counterStyle.Symbol is null
            ? number
            : 0;
        var numberText = _tree.CounterStyles.CreateText(counterStyle, usedNumber);
        var kind = counterStyle.Symbol ?? LayoutTextKind.Text;
        AddGeneratedText(counterStyle.Prefix + numberText + counterStyle.Suffix, origin, style, context, kind);
    }

    // The distance to the text depends on the kind of the marker.
    private ComputedStyle CreateInsideStyle(ListMarkerKind kind, ComputedStyle style)
    {
        return kind switch
        {
            ListMarkerKind.Text or ListMarkerKind.Content => style,
            ListMarkerKind.Image => _tree.Styles.CreateMarker(style, 0, ImageMargin),
            ListMarkerKind.Symbol => _tree.Styles.CreateMarker(style, -SymbolMargin, style.Font.FontSize),
            ListMarkerKind.Disclosure => _tree.Styles.CreateMarker(style, 0, DisclosureMargin * style.Font.FontSize / style.EffectiveZoom),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind is not defined."),
        };
    }
}
