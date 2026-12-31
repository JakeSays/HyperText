using System.Collections.Generic;
using System.Text;
using HyperText.Css.Values;
using HyperText.Dom.Elements;
using HyperText.Editing.Content;
using HyperText.Layout.Lists;

namespace HyperText.Editing.Output;

// Creates the bullets and numbers of lists in a plain text.
internal sealed class MarkerTexts
{
    private readonly ContentTree _tree;
    private readonly ListNumbers _numbers = new();
    private readonly CounterStyles _styles;

    // The marker of each item so far. The lines below it start at the same place.
    private readonly Dictionary<ListItemElement, string> _markers = [];

    public MarkerTexts(ContentTree tree)
    {
        _tree = tree;
        _styles = new CounterStyles(tree.Definitions, tree.Environment);
    }

    // The text before the first line of a paragraph. The other lines get spaces with the same
    // length. The caller has to do this for all paragraphs in their order, because the numbers
    // depend on the items before.
    public string CreateText(List<ListMarker> items, out string indentation)
    {
        var first = new StringBuilder();
        var others = new StringBuilder();
        foreach (var item in items)
        {
            if (!_markers.TryGetValue(item.Item, out var marker))
            {
                marker = CreateMarker(item.Item);
                _markers.Add(item.Item, marker);
            }

            others.Append(' ', marker.Length);
            if (item.IsVisible)
            {
                first.Append(marker);
            }
            else
            {
                first.Append(' ', marker.Length);
            }
        }

        indentation = others.ToString();
        return first.ToString();
    }

    private string CreateMarker(ListItemElement item)
    {
        const string Bullet = "- ";
        var style = _tree.GetStyle(item);
        var number = _numbers.AddItem(item, style);
        switch (style.List.ListStyleType)
        {
            case CssIdentifierValue name:
                var counterStyle = _styles.GetStyle(name.Name);
                return counterStyle.Symbol is null
                    ? counterStyle.Prefix + _styles.CreateText(counterStyle, number) + counterStyle.Suffix
                    : Bullet;
            case CssStringValue text:
                return text.Text;
            case CssKeywordValue:
                return "";
            default:
                return Bullet;
        }
    }
}
