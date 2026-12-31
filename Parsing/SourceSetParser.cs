/*
 * Copyright (C) 2013 Apple Inc. All rights reserved.
 * Copyright (C) 2013 Google Inc. All rights reserved.
 *
 * Redistribution and use in source and binary forms, with or without
 * modification, are permitted provided that the following conditions are
 * met:
 *
 *     * Redistributions of source code must retain the above copyright
 * notice, this list of conditions and the following disclaimer.
 *     * Redistributions in binary form must reproduce the above
 * copyright notice, this list of conditions and the following disclaimer
 * in the documentation and/or other materials provided with the
 * distribution.
 *     * Neither the name of Google Inc. nor the names of its
 * contributors may be used to endorse or promote products derived from
 * this software without specific prior written permission.
 *
 * THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS
 * "AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT
 * LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR
 * A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT
 * OWNER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL,
 * SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT
 * LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE,
 * DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY
 * THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
 * (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
 * OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
 */
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Globalization;
using HyperText.Dom;

namespace HyperText.Parsing;

// Parses the "srcset" attribute of images: URLs with a width such as "480w" or a density such as
// "2x".
internal ref struct SourceSetParser
{
    private readonly ReadOnlySpan<char> _text;

    private int _position;

    // The descriptors of the current candidate.
    private int? _width;
    private int? _height;
    private float? _density;

    private SourceSetParser(ReadOnlySpan<char> text)
    {
        _text = text;
    }

    // A candidate with invalid descriptors is dropped, and the others stay.
    public static ImmutableArray<ImageCandidate> Parse(ReadOnlySpan<char> text)
    {
        var parser = new SourceSetParser(text);
        var candidates = ImmutableArray.CreateBuilder<ImageCandidate>();
        while (parser.MoveToUrl())
        {
            if (parser.ReadCandidate() is { } candidate)
            {
                candidates.Add(candidate);
            }
        }

        return candidates.ToImmutable();
    }

    private bool MoveToUrl()
    {
        while (_position < _text.Length && (_text[_position] is ',' || AsciiWhiteSpace.Contains(_text[_position])))
        {
            _position++;
        }

        return _position < _text.Length;
    }

    private ImageCandidate? ReadCandidate()
    {
        _width = null;
        _height = null;
        _density = null;
        var start = _position;
        while (_position < _text.Length && !AsciiWhiteSpace.Contains(_text[_position]))
        {
            _position++;
        }

        // A comma can be a part of the URL, but at the end it separates two candidates. This one
        // lacks descriptors then.
        var url = _text[start.._position];
        var isValid = url is [.., ','] || ReadDescriptors();
        return isValid
            ? new ImageCandidate(url.TrimEnd(',').ToString(), _width, _height, _density)
            : null;
    }

    // Reads up to the comma behind the candidate. A comma in parentheses belongs to the descriptor.
    private bool ReadDescriptors()
    {
        var isValid = true;
        while (_position < _text.Length)
        {
            var start = _position;
            var isInParentheses = false;
            while (_position < _text.Length)
            {
                var character = _text[_position];
                if (isInParentheses)
                {
                    isInParentheses = character is not ')';
                }
                else if (character is '(')
                {
                    isInParentheses = true;
                }
                else if (character is ',' || AsciiWhiteSpace.Contains(character))
                {
                    break;
                }

                _position++;
            }

            if (_position > start)
            {
                isValid = isValid && ReadDescriptor(_text[start.._position]);
            }

            if (_position < _text.Length)
            {
                _position++;
                if (_text[_position - 1] is ',')
                {
                    break;
                }
            }
        }

        // A height is only useful together with a width.
        return isValid && (_height is null || _width is not null);
    }

    private bool ReadDescriptor(ReadOnlySpan<char> descriptor)
    {
        var number = descriptor[..^1];
        switch (descriptor[^1])
        {
            case 'w' when _density is null && _width is null:
                return ReadSize(number, out _width);
            case 'h' when _density is null && _height is null:
                return ReadSize(number, out _height);
            case 'x' when _density is null && _width is null && _height is null:
                return ReadDensity(number, out _density);
            default:
                return false;
        }
    }

    private static bool ReadSize(ReadOnlySpan<char> text, out int? size)
    {
        size = int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value > 0
            ? value
            : null;
        return size is not null;
    }

    private static bool ReadDensity(ReadOnlySpan<char> text, out float? density)
    {
        density = HtmlNumberParser.ParseStrict(text, out var value) && value >= 0
            ? (float)value
            : null;
        return density is not null;
    }
}
