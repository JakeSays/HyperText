// Copyright 2019 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Style.CustomProperties;

// Collects the parts of a value while functions such as "var()" are replaced. Two parts never
// become one token together: a comment separates them if necessary.
internal sealed class SubstitutionBuffer
{
    private readonly StringBuilder _text = new();
    private readonly ImmutableArray<CssSourceRange>.Builder _attributeRanges = ImmutableArray.CreateBuilder<CssSourceRange>();

    // A long text can come from a few variables that contain each other several times.
    private readonly int _maximumLength;

    private CssToken _lastToken;

    // The length up to the white space at the end.
    private int _contentLength;

    public bool HasAttributeText => _attributeRanges.Count > 0;

    public ImmutableArray<CssSourceRange> AttributeRanges => _attributeRanges.ToImmutable();

    public SubstitutionBuffer(int maximumLength)
    {
        _maximumLength = maximumLength;
    }

    // The text belongs to the token, and can also contain comments in front of it. The result is
    // false if it is too long.
    public bool Append(CssToken token, ReadOnlySpan<char> text, bool isAttributeText)
    {
        if (_text.Length + text.Length > _maximumLength)
        {
            return false;
        }

        var start = _text.Length;
        AppendSeparator(token);
        _text.Append(text);
        AddRange(start, isAttributeText);
        _lastToken = token;
        if (token.Kind is not CssTokenKind.WhiteSpace)
        {
            _contentLength = _text.Length;
        }

        return true;
    }

    // Appends a text with any number of tokens.
    public bool Append(string text, bool isAttributeText)
    {
        if (_text.Length + text.Length > _maximumLength)
        {
            return false;
        }

        var stream = new CssTokenStream(text);
        if (stream.Peek().Kind is CssTokenKind.EndOfFile)
        {
            return true;
        }

        var start = _text.Length;
        AppendSeparator(stream.Peek());
        while (stream.Peek().Kind is not CssTokenKind.EndOfFile)
        {
            _lastToken = stream.ReadRaw();
        }

        _text.Append(text);
        _contentLength = _text.Length;
        AddRange(start, isAttributeText);
        return true;
    }

    public SubstitutedText ToText()
    {
        return new SubstitutedText(ToString(), HasAttributeText);
    }

    public override string ToString()
    {
        return _text.ToString(0, _contentLength);
    }

    private void AppendSeparator(CssToken next)
    {
        if (_text.Length > 0 && _lastToken.NeedsSeparator(next))
        {
            _text.Append("/**/");
        }
    }

    private void AddRange(int start, bool isAttributeText)
    {
        if (isAttributeText)
        {
            _attributeRanges.Add(new CssSourceRange(start, _text.Length));
        }
    }
}
