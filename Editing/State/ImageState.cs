using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Editing.Images;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Editing.State;

/// <summary>The selected picture.</summary>
public sealed class ImageState
{
    /// <summary>
    /// The URI. It starts with <c>cid:</c> if the file is a part of the message.
    /// </summary>
    public string Uri { get; }

    /// <summary>
    /// What the picture shows, for readers who cannot see it. It is empty if the message does not
    /// contain a description.
    /// </summary>
    public string AlternativeText { get; }

    /// <summary>
    /// The width in pixels, or null if it depends on the file or on the space for it.
    /// </summary>
    public double? Width { get; }

    /// <summary>
    /// The height in pixels, or null if it depends on the file or on the space for it.
    /// </summary>
    public double? Height { get; }

    private ImageState(ContentTree tree, ImageElement image)
    {
        var style = tree.GetStyle(image);
        Uri = image.GetAttribute(HtmlAttribute.Src) ?? "";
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
