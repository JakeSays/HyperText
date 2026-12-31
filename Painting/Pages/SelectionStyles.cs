using System.Collections.Generic;
using System.Numerics;
using HyperText.Dom;
using HyperText.Painting.Display;
using HyperText.Style;

namespace HyperText.Painting.Pages;

// The styles of selected content that a document defines with "::selection"
internal sealed class SelectionStyles
{
    private readonly StyleEngine _engine;
    private readonly Dictionary<Element, SelectionStyle?> _styles = [];
    private readonly Dictionary<(ComputedStyle Style, SelectionStyle Selection), ComputedStyle> _textStyles = [];

    public SelectionStyles(StyleEngine engine)
    {
        _engine = engine;
    }

    // The result is null for the usual look. The node is a text or an element.
    public SelectionStyle? Find(Node? node)
    {
        var path = new List<Element>();
        var current = node as Element ?? node?.GetComposedParent() as Element;
        var style = default(SelectionStyle);
        while (current is not null && !_styles.TryGetValue(current, out style))
        {
            path.Add(current);
            current = current.GetComposedParent() as Element;
        }

        for (var i = path.Count; i >= 1; i--)
        {
            style = _engine.FindSelectionStyle(path[i - 1], style);
            _styles.Add(path[i - 1], style);
        }

        return style;
    }

    // Changes the style of a text while it is selected.
    public ComputedStyle CreateTextStyle(ComputedStyle style, SelectionStyle selection)
    {
        if (!_textStyles.TryGetValue((style, selection), out var result))
        {
            result = _engine.CreateSelectedStyle(style, selection);
            _textStyles.Add((style, selection), result);
        }

        return result;
    }

    // A color that lets the user see a picture behind it. In front of a white area, it looks like
    // the original color.
    public static PaintColor MakeTransparent(PaintColor color)
    {
        const float FirstAlpha = 0.6f;
        const float LastAlpha = 0.8f;
        const float Step = 1 / 15f;
        if (!color.IsOpaque)
        {
            return color;
        }

        var result = color;
        for (var alpha = FirstAlpha; alpha <= LastAlpha + (Step / 2); alpha += Step)
        {
            var channels = (color.Channels - new Vector3(1 - alpha)) / alpha;
            result = new PaintColor(Vector3.Max(channels, Vector3.Zero), alpha);
            if (channels == result.Channels)
            {
                break;
            }
        }

        return result;
    }
}
