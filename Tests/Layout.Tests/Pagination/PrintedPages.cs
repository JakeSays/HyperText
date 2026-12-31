using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HyperText.Dom.Elements;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Pagination;
using HyperText.Parsing;
using HyperText.Style;
using HyperText.Style.Environment;
using HyperText.Style.Pagination;
using Xunit;

namespace HyperText.Layout.Tests.Pagination;

// Prints a document whose letters are all squares of 20 pixels. A page has room for ten lines of
// twenty letters unless a test needs another size.
internal static class PrintedPages
{
    private const int DefaultWidth = 400;
    private const int DefaultHeight = 200;

    public static PageSequence Create(string html, PaperSettings? settings = null)
    {
        const string StyleSheet = "<style>html { font: 20px/1 Ahem } * { font-family: Ahem !important } body { margin: 0 }</style>";
        settings ??= new PaperSettings(new PageDefaults(DefaultWidth, DefaultHeight, 0, 0, 0, 0, false));
        var cancellationToken = TestContext.Current.CancellationToken;
        var document = new HtmlParser(new HtmlParserOptions())
            .ParseDocument("<!DOCTYPE html>" + StyleSheet + html, cancellationToken)
            .Document;
        using var styles = new StyleEngine(document, new StyleEnvironment(DocumentPaginator.CreateMedia(settings)));
        styles.Update(cancellationToken);
        var tree = new LayoutTree(styles, new AhemFontProvider(), new ImageProvider(), cancellationToken);
        return new DocumentPaginator(tree, settings).Paginate(cancellationToken);
    }

    // The words of each page with the top of their line, for example "0:a 20:b | 0:c"
    public static string DescribeText(string html, PaperSettings? settings = null)
    {
        return string.Join(" | ", Create(html, settings).Pages.Select(static page => DescribePage(page, AddText)));
    }

    // The top and the height of each element with an identifier on each page, for example "a:0+200
    // | a:0+50"
    public static string DescribeBoxes(string html, PaperSettings? settings = null)
    {
        return string.Join(" | ", Create(html, settings).Pages.Select(static page => DescribePage(page, AddIdentifier)));
    }

    private static string DescribePage(PageFragment page, Action<object, PhysicalOffset, List<string>> add)
    {
        var parts = new List<string>();
        AddBox(page.Content, default, parts, add);
        return string.Join(" ", parts);
    }

    private static void AddBox(BoxFragment box, PhysicalOffset offset, List<string> parts, Action<object, PhysicalOffset, List<string>> add)
    {
        add(box, offset, parts);
        foreach (var child in box.Children)
        {
            AddBox(child.Fragment, offset + child.Offset, parts, add);
        }

        foreach (var item in box.Lines)
        {
            if (item is { Kind: LineItemKind.Box, Box: { } inner })
            {
                AddBox(inner, offset + item.Rect.Offset, parts, add);
            }
            else
            {
                add(item, offset + item.Rect.Offset, parts);
            }
        }
    }

    private static void AddText(object part, PhysicalOffset offset, List<string> parts)
    {
        if (part is LineItem { Kind: LineItemKind.Text } item)
        {
            var block = (LayoutBlock)((LayoutText)item.Node).FindContainingBox()!;
            var text = block.InlineContent.Text[item.Characters.Start..item.Characters.End].Trim();
            if (text.Length > 0)
            {
                parts.Add(string.Create(CultureInfo.InvariantCulture, $"{offset.Top}:{text}"));
            }
        }
    }

    private static void AddIdentifier(object part, PhysicalOffset offset, List<string> parts)
    {
        if (part is BoxFragment { Node: { Source: HtmlElement { Id: { Length: > 0 } id }, PseudoElement: null } } box)
        {
            parts.Add(string.Create(CultureInfo.InvariantCulture, $"{id}:{offset.Top}+{box.Size.Height}"));
        }
    }
}
