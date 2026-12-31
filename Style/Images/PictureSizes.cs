using System.Collections.Generic;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Style.Attributes;
using HyperText.Style.Cascade;

namespace HyperText.Style.Images;

// The sizes of images that come from the "source" elements beside them. The first one that applies
// replaces both attributes of the image.
internal sealed class PictureSizes
{
    // The last choice for each image of a "picture"
    private readonly Dictionary<ImageElement, SourceElement?> _sources = [];
    private ImageSourceSelector _selector;

    public PictureSizes(ImageSourceSelector selector)
    {
        _selector = selector;
    }

    // Returns null if the size of the image itself counts.
    public StyleBlock? FindBlock(ImageElement image)
    {
        if (image.Parent is not PictureElement)
        {
            return null;
        }

        var source = _selector.FindPictureSource(image);
        _sources[image] = source;
        var width = source?.GetAttribute(HtmlAttribute.Width);
        var height = source?.GetAttribute(HtmlAttribute.Height);
        if (width is null && height is null)
        {
            return null;
        }

        var output = new DeclarationBuilder();
        AddLength(CssPropertyId.Width, width, output);
        AddLength(CssPropertyId.Height, height, output);
        if (width is null || height is null)
        {
            output.Add(CssPropertyId.AspectRatio, CssValueKeyword.Auto);
        }
        else
        {
            output.AddAspectRatio(width, height);
        }

        return output.ToBlock();
    }

    // Uses the settings of another window. The result consists of the images that change to another
    // source.
    public List<ImageElement> ChangeSelector(ImageSourceSelector selector)
    {
        _selector = selector;
        var changedImages = new List<ImageElement>();
        foreach (var (image, source) in _sources)
        {
            if (!image.IsConnected)
            {
                _sources.Remove(image);
            }
            else if (selector.FindPictureSource(image) != source)
            {
                changedImages.Add(image);
            }
        }

        return changedImages;
    }

    private static void AddLength(CssPropertyId property, string? text, DeclarationBuilder output)
    {
        if (text is null)
        {
            output.Add(property, CssValueKeyword.Auto);
        }
        else
        {
            output.AddLength(property, text);
        }
    }
}
