using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Uris;
using HyperText.Painting.Images;

namespace HyperText.Editing.Images;

// Moves the pictures out of the markup of a message. Many mail programs do not display a URI that
// contains the whole file, and such a long text would slow down the editor.
internal sealed class ImageEmbedder
{
    // The pictures that the message already has, or null if it is a new one
    private readonly ImageStore? _existingImages;

    // The new URIs by the old ones, which contain the files
    private readonly Dictionary<string, string> _uris = new(StringComparer.Ordinal);

    public List<EmbeddedImage> Images { get; } = [];

    public ImageEmbedder(ImageStore? existingImages = null)
    {
        _existingImages = existingImages;
    }

    public void Embed(ContainerNode content)
    {
        ImageUris.Replace(content, FindUri);
    }

    private string? FindUri(string uri)
    {
        if (!DataUri.IsData(uri))
        {
            return null;
        }

        if (_uris.TryGetValue(uri, out var knownUri))
        {
            return knownUri;
        }

        // Something else than a picture stays where it is. The message displays the alternative
        // text then.
        if (DataUri.FindContent(uri) is not { } file || ImageFileType.Find(file) is not { } type)
        {
            return null;
        }

        var newUri = _existingImages?.FindUri(file) ?? Add(file, type).Uri;
        _uris.Add(uri, newUri);
        return newUri;
    }

    private EmbeddedImage Add(byte[] file, ImageFileType type)
    {
        var image = EmbeddedImage.Create(file, type, Images.Count + 1);
        Images.Add(image);
        return image;
    }
}
