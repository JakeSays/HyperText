using System;
using HyperText.Dom;
using HyperText.Painting.Images;

namespace HyperText.Editing.Images;

// Puts the files of a message into a copy of its content. Outside of the message, their addresses do not lead anywhere.
internal sealed class ImageUnpacker
{
    private readonly ImageStore _images;

    // How many characters the copy can still grow
    private int _remainingSize;

    public ImageUnpacker(ImageStore images, int maximumSize)
    {
        _images = images;
        _remainingSize = maximumSize;
    }

    public void Unpack(ContainerNode content)
    {
        ImageAddresses.Replace(content, FindAddress);
    }

    // The result is null for a picture from the internet, and for one that is too large.
    private string? FindAddress(string address)
    {
        if (_images.FindFile(address) is not { } file || ImageFileType.Find(file.Span) is not { } type)
        {
            return null;
        }

        var prefix = $"data:{type.MediaType};base64,";
        var size = prefix.Length + GetEncodedLength(file.Length);
        if (size > _remainingSize)
        {
            return null;
        }

        _remainingSize -= (int)size;
        return prefix + Convert.ToBase64String(file.Span);
    }

    private static long GetEncodedLength(int byteCount)
    {
        const int GroupByteCount = 3;
        const int GroupLength = 4;
        return ((long)byteCount + GroupByteCount - 1) / GroupByteCount * GroupLength;
    }
}
