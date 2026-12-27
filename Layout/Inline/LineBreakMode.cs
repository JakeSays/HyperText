namespace Std.Html.Layout.Inline;

// The purpose of breaking a text into lines.
internal enum LineBreakMode : byte
{
    // The lines are the result.
    Content,

    // To find the width of the longest word
    MinimumSize,

    // To find the width without any optional line break
    MaximumSize,
}
