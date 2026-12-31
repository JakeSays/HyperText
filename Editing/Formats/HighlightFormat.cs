using HyperText.Dom;
using HyperText.Editing.Content;

namespace HyperText.Editing.Formats;

// A color behind the text. It belongs to the element that sets it, and the text of inner elements
// is on top of it.
internal sealed class HighlightFormat : CharacterFormat
{
    private const string PropertyName = "background-color";

    public static readonly HighlightFormat Instance = new();

    private HighlightFormat()
    {
    }

    public override string? FindValueIn(ContentTree tree, Element container)
    {
        foreach (var element in tree.GetInlines(container))
        {
            if (FindOwnColor(tree, element) is { } color)
            {
                return color;
            }
        }

        return null;
    }

    public override string? Normalize(string? value)
    {
        return InheritedFormat.Color.Normalize(value);
    }

    public override bool IsSetBy(ContentTree tree, Element element)
    {
        return FindOwnColor(tree, element) is not null;
    }

    public override bool IsPurpose(Element element)
    {
        return element.Tag is HtmlTag.Mark;
    }

    public override void RemoveFrom(ContentTree tree, Element element)
    {
        const string Transparent = "transparent";

        // A background image stays.
        StyleText.Set(element, PropertyName, null);
        if (IsSetBy(tree, element) && !IsPurpose(element))
        {
            // The color comes from a style sheet.
            StyleText.Force(element, PropertyName, Transparent, () => !IsSetBy(tree, element));
        }
    }

    public override void Complete(ContentTree tree, Element wrapper, string? value)
    {
        var normalValue = Normalize(value);
        if (value is not null && FindOwnColor(tree, wrapper) != normalValue)
        {
            StyleText.Force(wrapper, PropertyName, value, () => FindOwnColor(tree, wrapper) == normalValue);
        }
    }

    public override Element? CreateWrapper(Document document, string? value)
    {
        if (value is null)
        {
            return null;
        }

        var wrapper = document.CreateElement(HtmlTag.Span);
        StyleText.Set(wrapper, PropertyName, value);
        return wrapper;
    }

    private static string? FindOwnColor(ContentTree tree, Element element)
    {
        var style = tree.GetStyle(element);
        var color = style.Resolve(style.Background.BackgroundColor);
        return color.Alpha > 0
            ? color.ToString()
            : null;
    }
}
