using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Editing.Commands;
using Std.Html.Editing.Content;
using Std.Html.Editing.Images;
using Std.Html.Style;
using Std.Html.Style.Values;

namespace Std.Html.Editing.State;

/// <summary>The selected picture.</summary>
public sealed class ImageState
{
    /// <summary>
    /// The address. It starts with <c>cid:</c> if the file is a part of the message.
    /// </summary>
    public string Address { get; }

    /// <summary>What the picture shows, for readers who cannot see it. It is empty if the message does not tell this.</summary>
    public string AlternativeText { get; }

    /// <summary>The width in pixels, or null if it depends on the file or on the space for it.</summary>
    public double? Width { get; }

    /// <summary>The height in pixels, or null if it depends on the file or on the space for it.</summary>
    public double? Height { get; }

    private ImageState(ContentTree tree, ImageElement image)
    {
        var style = tree.GetStyle(image);
        Address = image.GetAttribute(HtmlAttribute.Src) ?? "";
        AlternativeText = image.GetAttribute(HtmlAttribute.Alt) ?? "";
        Width = FindSize(style.Box.Width, style);
        Height = FindSize(style.Box.Height, style);
    }

    internal static ImageState? Create(EditSession session)
    {
        return ImageCommand.FindSelected(session) is { } image
            ? new ImageState(session.Tree, image)
            : null;
    }

    private static double? FindSize(StyleLength length, ComputedStyle style)
    {
        return length.Kind is StyleLengthKind.Pixels
            ? length.Number / style.EffectiveZoom
            : null;
    }
}
