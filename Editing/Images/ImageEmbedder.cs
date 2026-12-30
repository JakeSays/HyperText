using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Addresses;
using HyperText.Painting.Images;

namespace HyperText.Editing.Images;

// Moves the pictures out of the markup of a message. Many mail programs do not display an address that contains the whole file, and such
// a long text would slow down the editor.
internal sealed class ImageEmbedder
{
    // The pictures that the message already has, or null if it is a new one
    private readonly ImageStore? _existingImages;

    // The new addresses by the old ones, which contain the files
    private readonly Dictionary<string, string> _addresses = new(StringComparer.Ordinal);

    public List<EmbeddedImage> Images { get; } = [];

    public ImageEmbedder(ImageStore? existingImages = null)
    {
        _existingImages = existingImages;
    }

    public void Embed(ContainerNode content)
    {
        ImageAddresses.Replace(content, FindAddress);
    }

    private string? FindAddress(string address)
    {
        if (!DataAddress.IsData(address))
        {
            return null;
        }

        if (_addresses.TryGetValue(address, out var knownAddress))
        {
            return knownAddress;
        }

        // Something else than a picture stays where it is. The message displays the alternative text then.
        if (DataAddress.FindContent(address) is not { } file || ImageFileType.Find(file) is not { } type)
        {
            return null;
        }

        var newAddress = _existingImages?.FindAddress(file) ?? Add(file, type).Address;
        _addresses.Add(address, newAddress);
        return newAddress;
    }

    private EmbeddedImage Add(byte[] file, ImageFileType type)
    {
        var image = EmbeddedImage.Create(file, type, Images.Count + 1);
        Images.Add(image);
        return image;
    }
}
