using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Content;
using HyperText.Style.Values;

namespace HyperText.Editing.Formats;

// Lines below or through the text. The line of an outer element always stays visible, so an inner
// one cannot switch it off.
internal sealed class DecorationFormat : CharacterFormat
{
    private const string On = "on";
    private const string PropertyName = "text-decoration-line";
    private const string ShorthandName = "text-decoration";
    private const string Off = "none";

    public static readonly DecorationFormat Underline = new(
        StyleTextLines.Underline,
        "underline",
        [HtmlTag.U, HtmlTag.Ins],
        HtmlTag.U);

    public static readonly DecorationFormat StrikeThrough = new(
        StyleTextLines.LineThrough,
        "line-through",
        [HtmlTag.S, HtmlTag.Strike, HtmlTag.Del],
        HtmlTag.S);

    private readonly StyleTextLines _line;
    private readonly string _word;
    private readonly ImmutableArray<HtmlTag> _tags;
    private readonly HtmlTag _wrapperTag;

    public override bool IncludesBlocks => true;

    private DecorationFormat(StyleTextLines line, string word, ImmutableArray<HtmlTag> tags, HtmlTag wrapperTag)
    {
        _line = line;
        _word = word;
        _tags = tags;
        _wrapperTag = wrapperTag;
    }

    public override string? FindValueIn(ContentTree tree, Element container)
    {
        return tree.GetStyle(container).Text.WebkitTextDecorationsInEffect.HasFlag(_line)
            ? On
            : null;
    }

    public override bool IsSetBy(ContentTree tree, Element element)
    {
        return tree.GetStyle(element).Decoration.TextDecorationLine.HasFlag(_line);
    }

    public override bool IsPurpose(Element element)
    {
        return _tags.Contains(element.Tag);
    }

    public override bool IsUsual(Element element)
    {
        return this == Underline && element is AnchorElement && element.HasAttribute(HtmlAttribute.Href);
    }

    // Restores the usual line of a link.
    public static void Reset(AnchorElement link)
    {
        StyleText.Set(link, ShorthandName, null);
        StyleText.Set(link, PropertyName, null);
    }

    public override void RemoveFrom(ContentTree tree, Element element)
    {
        var isLink = element is AnchorElement;
        foreach (var property in (ImmutableArray<string>)[ShorthandName, PropertyName])
        {
            if (StyleText.Find(element, property) is not { } value)
            {
                continue;
            }

            var words = new List<string>(value.Split(' '));
            words.RemoveAll(word => word.Equals(_word, StringComparison.OrdinalIgnoreCase));
            var rest = words.Count == 0
                ? null
                : string.Join(' ', words);
            StyleText.Set(element, property, rest);
        }

        // The style sheet of the browser underlines links, and a style sheet of a quote can do so
        // with any other element.
        if (IsSetBy(tree, element) && (isLink || !IsPurpose(element)))
        {
            StyleText.Force(element, ShorthandName, Off, () => !IsSetBy(tree, element));
        }
    }

    public override void Complete(ContentTree tree, Element wrapper, string? value)
    {
        if (value is not null && !IsSetBy(tree, wrapper))
        {
            StyleText.Force(wrapper, ShorthandName, _word, () => IsSetBy(tree, wrapper));
        }
    }

    public override Element? CreateWrapper(Document document, string? value)
    {
        return value is null
            ? null
            : document.CreateElement(_wrapperTag);
    }
}
