// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System;

namespace HyperText.Idl.Text;

/// <summary>
/// One source file: where it came from and what is in it. Tokens hold a reference to the document
/// they were cut from and slice their text out of it on demand, so lexing a file allocates no
/// strings.
/// </summary>
internal sealed class SourceDocument
{
    public string Path { get; }

    public string Content { get; }

    public SourceDocument(string path, string content)
    {
        Path = path;
        Content = content;
    }

    public ReadOnlySpan<char> Slice(int offset, int length)
    {
        return Content.AsSpan(offset, length);
    }

    public override string ToString()
    {
        return Path;
    }
}
