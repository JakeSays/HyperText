// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// URIs of images and other files.
internal sealed partial class CssValueReader
{
    // A URI that does not have quotes is a single token. With quotes, options can follow it.
    public CssUrlValue? ReadUrl()
    {
        var start = _stream.Position;
        var kind = _stream.Peek().Kind;
        if (kind is CssTokenKind.Url)
        {
            var uri = _stream.Read().Text.ToString();
            return CheckUrlSource(start, new CssUrlValue(uri, _context.BaseUri));
        }

        if (kind is not CssTokenKind.Function || PeekFunction() is not CssValueKeyword.Url)
        {
            return null;
        }

        CssUrlValue url;
        using (var block = _stream.EnterTentativeBlock())
        {
            _stream.SkipWhiteSpace();
            if (_stream.Peek().Kind is not CssTokenKind.String)
            {
                return null;
            }

            var uri = _stream.ReadAndSkipWhiteSpace().Text.ToString();
            CssUrlOptions? options = null;
            if (!_stream.IsAtEnd)
            {
                options = ReadUrlOptions();
                if (options is null)
                {
                    return null;
                }
            }

            url = new CssUrlValue(uri, _context.BaseUri, options);
            if (!block.Complete())
            {
                return null;
            }
        }

        return CheckUrlSource(start, url);
    }

    // Reads a URI where a string is also possible, as in "@import".
    public CssUrlValue? ReadUrlOrString()
    {
        return ReadString() is { } uri
            ? new CssUrlValue(uri.Text, _context.BaseUri)
            : ReadUrl();
    }

    // A URI must not contain the text of an attribute, because the request would send it to a
    // server.
    private CssUrlValue? CheckUrlSource(int start, CssUrlValue url)
    {
        var range = new CssSourceRange(start, _stream.Position);
        if (_stream.ContainsAttributeText(range))
        {
            _stream.Restore(start);
            return null;
        }

        _stream.SkipWhiteSpace();
        return url;
    }

    // Each option is possible once.
    private CssUrlOptions? ReadUrlOptions()
    {
        CssValueKeyword? crossOrigin = null;
        string? integrity = null;
        CssValueKeyword? referrerPolicy = null;
        while (!_stream.IsAtEnd)
        {
            var function = PeekFunction();
            if (function is null)
            {
                return null;
            }

            using (_stream.EnterBlock())
            {
                _stream.SkipWhiteSpace();
                switch (function.Value)
                {
                    case CssValueKeyword.CrossOrigin when crossOrigin is null:
                        crossOrigin = ReadKeyword(CssValueKeyword.Anonymous, CssValueKeyword.UseCredentials)?.Keyword;
                        break;
                    case CssValueKeyword.Integrity when integrity is null:
                        integrity = ReadString()?.Text;
                        break;
                    case CssValueKeyword.ReferrerPolicy when referrerPolicy is null:
                        referrerPolicy = ReadReferrerPolicy();
                        break;
                    default:
                        return null;
                }

                var isRead = function.Value switch
                {
                    CssValueKeyword.CrossOrigin => crossOrigin is not null,
                    CssValueKeyword.Integrity => integrity is not null,
                    _ => referrerPolicy is not null,
                };
                if (!isRead || !_stream.IsAtEnd)
                {
                    return null;
                }
            }

            _stream.SkipWhiteSpace();
        }

        return new CssUrlOptions(crossOrigin, integrity, referrerPolicy);
    }

    private CssValueKeyword? ReadReferrerPolicy()
    {
        return ReadKeyword(
            CssValueKeyword.NoReferrer,
            CssValueKeyword.NoReferrerWhenDowngrade,
            CssValueKeyword.SameOrigin,
            CssValueKeyword.Origin,
            CssValueKeyword.StrictOrigin,
            CssValueKeyword.OriginWhenCrossOrigin,
            CssValueKeyword.StrictOriginWhenCrossOrigin,
            CssValueKeyword.UnsafeUrl)?.Keyword;
    }
}
