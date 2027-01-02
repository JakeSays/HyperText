using System;
using System.Buffers;
using System.Drawing;
using System.Text;

namespace HyperText.Css.Colors;

/// <summary>The names for colors in CSS, such as <c>rebeccapurple</c>.</summary>
public static class CssColorNames
{
    /// <summary>Finds the color with a name. Upper and lower case do not matter.</summary>
    /// <param name="name">The name.</param>
    /// <returns>
    /// The color, or null if the name does not exist. This includes words whose color depends on
    /// the page or the system, such as <c>currentcolor</c> and <c>canvas</c>.
    /// </returns>
    public static Color? FindColor(ReadOnlySpan<char> name)
    {
        // The length of "lightgoldenrodyellow"
        const int MaximumLength = 20;
        if (name.Length > MaximumLength)
        {
            return null;
        }

        Span<char> lowerCase = stackalloc char[name.Length];
        return Ascii.ToLower(name, lowerCase, out _) is OperationStatus.Done
            && CssValueKeywords.Find(lowerCase) is { } keyword
            && CssNamedColors.Find(keyword) is { } bytes
                ? Color.FromArgb((int)bytes)
                : null;
    }
}
