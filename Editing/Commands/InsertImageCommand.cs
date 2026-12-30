using HyperText.Dom;
using HyperText.Editing.Images;

namespace HyperText.Editing.Commands;

// Replaces the selection by a picture. It becomes smaller if there is not enough room for it.
internal sealed class InsertImageCommand : ContentCommand
{
    private readonly string _address;

    // The size of the file in pixels, or null for a drawing that lacks one
    private readonly float? _width;
    private readonly float? _height;
    private readonly double _maximumWidth;
    private readonly string? _alternativeText;

    public InsertImageCommand(string address, float? width, float? height, double maximumWidth, string? alternativeText)
    {
        _address = address;
        _width = width;
        _height = height;
        _maximumWidth = maximumWidth;
        _alternativeText = alternativeText;
    }

    internal override int CountAddedLevels(EditSession session)
    {
        return 1;
    }

    protected override void Change(EditSession session)
    {
        new ContentRemover(session).RemoveSelection();
        var image = session.Document.CreateElement(HtmlTag.Img);
        image.SetAttribute(HtmlAttribute.Src, _address);
        image.SetAttribute(HtmlAttribute.Alt, _alternativeText ?? "");
        if (_width is > 0 and var width && _height is > 0 and var height)
        {
            var factor = double.Min(1, _maximumWidth / width);
            ImageSize.Set(image, width * factor, height * factor);
        }

        new TextInserter(session).InsertSymbol(image);
    }
}
