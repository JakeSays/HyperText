using System.Collections.Immutable;

namespace HyperText.Editing.Formats;

// All formats that belong to the look of a text. A link is not one of them, because it is a part of
// the content.
internal static class CharacterFormats
{
    public static readonly ImmutableArray<CharacterFormat> All =
    [
        InheritedFormat.Bold,
        InheritedFormat.Italic,
        DecorationFormat.Underline,
        DecorationFormat.StrikeThrough,
        ScriptFormat.Instance,
        InheritedFormat.Font,
        InheritedFormat.Size,
        InheritedFormat.Color,
        HighlightFormat.Instance,
    ];
}
