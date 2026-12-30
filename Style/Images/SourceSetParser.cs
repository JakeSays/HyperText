using System;
using System.Collections.Generic;
using System.Globalization;
using HyperText.Dom;

namespace HyperText.Style.Images;

// Reads the attribute "srcset": addresses with a width or a density after them. The rules are those of the HTML standard.
internal sealed class SourceSetParser
{
    private const string Spaces = " \t\n\f\r";
    private const string SpacesAndCommas = " \t\n\f\r,";

    private readonly string _text;
    private int _position;

    private SourceSetParser(string text)
    {
        _text = text;
    }

    // A part with an error is left out.
    public static List<ImageCandidate> Parse(string text)
    {
        var parser = new SourceSetParser(text);
        var candidates = new List<ImageCandidate>();
        while (parser.SkipSeparators())
        {
            if (parser.ReadCandidate() is { } candidate)
            {
                candidates.Add(candidate);
            }
        }

        return candidates;
    }

    // Returns false at the end of the text.
    private bool SkipSeparators()
    {
        var length = _text.AsSpan(_position).IndexOfAnyExcept(SpacesAndCommas);
        _position = length < 0
            ? _text.Length
            : _position + length;
        return length >= 0;
    }

    private ImageCandidate? ReadCandidate()
    {
        var length = _text.AsSpan(_position).IndexOfAny(Spaces);
        var end = length < 0
            ? _text.Length
            : _position + length;
        var address = _text[_position..end];
        _position = end;
        if (address.EndsWith(','))
        {
            // The comma belongs to the list, so nothing describes this image.
            return new ImageCandidate(address.TrimEnd(','));
        }

        return CreateCandidate(address, ReadDescriptors());
    }

    // Reads the words up to the next comma. A comma in parentheses does not count.
    private List<string> ReadDescriptors()
    {
        var descriptors = new List<string>();
        var start = _position;
        var isInParentheses = false;
        while (_position < _text.Length)
        {
            var character = _text[_position];
            if (isInParentheses)
            {
                isInParentheses = character != ')';
            }
            else if (character == '(')
            {
                isInParentheses = true;
            }
            else if (character == ',')
            {
                AddDescriptor(descriptors, start);
                _position++;
                return descriptors;
            }
            else if (Spaces.Contains(character))
            {
                AddDescriptor(descriptors, start);
                start = _position + 1;
            }

            _position++;
        }

        AddDescriptor(descriptors, start);
        return descriptors;
    }

    private void AddDescriptor(List<string> descriptors, int start)
    {
        if (_position > start)
        {
            descriptors.Add(_text[start.._position]);
        }
    }

    // Returns null if the words after the address are not valid.
    private static ImageCandidate? CreateCandidate(string address, List<string> descriptors)
    {
        int? width = null;
        int? height = null;
        float? density = null;
        foreach (var descriptor in descriptors)
        {
            var number = descriptor[..^1];
            switch (descriptor[^1])
            {
                case 'w' when width is null && density is null && FindSize(number) is { } foundWidth:
                    width = foundWidth;
                    break;
                case 'h' when height is null && density is null && FindSize(number) is { } foundHeight:
                    height = foundHeight;
                    break;
                case 'x' when width is null && height is null && density is null && FindDensity(number) is { } foundDensity:
                    density = foundDensity;
                    break;
                default:
                    return null;
            }
        }

        // A height alone does not have a meaning.
        return height is not null && width is null
            ? null
            : new ImageCandidate(address, width, density);
    }

    private static int? FindSize(string text)
    {
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var size) && size > 0
            ? size
            : null;
    }

    private static float? FindDensity(string text)
    {
        return NumberRules.IsNumber(text) && NumberRules.ParseNumber(text) is { } density and >= 0
            ? (float)density
            : null;
    }
}
