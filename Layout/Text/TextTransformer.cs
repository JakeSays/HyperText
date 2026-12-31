using System;
using System.Text;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Text;

// Changes a text of the document before the layout, for "text-transform" and
// "-webkit-text-security".
internal static class TextTransformer
{
    // The character before a text that starts with a new word
    public static readonly Rune Space = new(' ');

    // The character before this text shows whether a word starts here.
    public static string Transform(LayoutText node, Rune previous)
    {
        return Transform(Hide(node.Text, node.Style.Text.WebkitTextSecurity), node.Style, previous);
    }

    // The offset in the document for each character of the changed text, and for its end. The
    // result is null if both texts have the same length, because each character then has its own
    // place.
    public static int[]? FindOrigins(LayoutText node, string transformedText)
    {
        return FindOrigins(node.Text, node.Style, transformedText);
    }

    public static int[]? FindOrigins(string text, ComputedStyle style, string transformedText)
    {
        if (text.Length == transformedText.Length)
        {
            return null;
        }

        var origins = new int[transformedText.Length + 1];
        var position = 0;
        var start = 0;
        while (start < text.Length)
        {
            // The rules of some languages depend on the accents of a letter, so they stay together.
            var length = TextElements.FindLength(text.AsSpan(start));
            var count = Transform(text.Substring(start, length), style).Length;
            if (position + count > transformedText.Length)
            {
                break;
            }

            for (var i = 0; i < count; i++)
            {
                var hasOrigin = count == length && !char.IsLowSurrogate(text[start + i]);
                origins[position + i] = hasOrigin || i == 0
                    ? start + i
                    : origins[position + i - 1];
            }

            position += count;
            start += length;
        }

        // Some rules depend on the characters around. Then, the rest of the text is a single unit.
        var rest = position < transformedText.Length
            ? origins[Math.Max(position - 1, 0)]
            : text.Length;
        Array.Fill(origins, rest, position, origins.Length - position);
        origins[^1] = text.Length;
        return origins;
    }

    // The last character in a text or box, or null if it does not have any influence on the text
    // after it. As in Chromium, the text of a button counts, but an image counts as a space.
    public static Rune? FindLastCharacter(LayoutNode node)
    {
        if (node is LayoutText text)
        {
            if (text.Text.Length == 0)
            {
                return null;
            }

            Rune.DecodeLastFromUtf16(text.Text, out var last, out _);
            return last;
        }

        if (node is LayoutContainer container)
        {
            for (var i = container.Children.Count - 1; i >= 0; i--)
            {
                if (FindLastCharacter(container.Children[i]) is { } character)
                {
                    return character;
                }
            }
        }

        return node is LayoutInline or { IsAbsolute: true }
            ? null
            : Space;
    }

    public static string Transform(string text, ComputedStyle style)
    {
        return Transform(text, style, Space);
    }

    // A word starts at the start of the text if the previous character is a space.
    private static string Transform(string text, ComputedStyle style, Rune previous)
    {
        switch (style.Text.TextTransform)
        {
            case CssValueKeyword.None:
                return text;
            case CssValueKeyword.MathAuto:
                return ItalicLetters.Transform(text);
            case CssValueKeyword.Uppercase:
                return CaseMapping.ToUpper(text, style.Language);
            case CssValueKeyword.Lowercase:
                return CaseMapping.ToLower(text, style.Language);
            case CssValueKeyword.Capitalize:
                return CaseMapping.Capitalize(text, previous, style.Language);
            default:
                throw new InvalidOperationException("The value of the property \"text-transform\" is not defined.");
        }
    }

    // Replaces all characters by a shape, for passwords.
    private static string Hide(string text, CssValueKeyword security)
    {
        const char Bullet = '\u2022';
        const char WhiteBullet = '\u25E6';
        const char BlackSquare = '\u25A0';
        return security switch
        {
            CssValueKeyword.None => text,
            CssValueKeyword.Disc => new string(Bullet, text.Length),
            CssValueKeyword.Circle => new string(WhiteBullet, text.Length),
            CssValueKeyword.Square => new string(BlackSquare, text.Length),
            _ => throw new ArgumentOutOfRangeException(nameof(security), security, "The shape is not defined."),
        };
    }
}
