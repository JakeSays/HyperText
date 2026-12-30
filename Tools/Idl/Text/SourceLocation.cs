// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Text;

/// <summary>
/// Where something came from: a span in a document. Shared by both trees — a syntax node's
/// <c>Location</c> and a semantic node's are the same type, and neither exposes a syntax node to
/// get at it.
/// </summary>
internal sealed class SourceLocation
{
    public SourceDocument Document { get; }

    public SourcePosition Start { get; }

    /// <summary>One past the last character of the construct, matching how a token spells its
    /// extent.</summary>
    public SourcePosition End { get; }

    public string Path => Document.Path;

    public int Line => Start.Line;

    public int Column => Start.Column;

    public int Offset => Start.Offset;

    public int Length => End.Offset - Start.Offset;

    public SourceLocation(SourceDocument document, SourcePosition start, SourcePosition end)
    {
        Document = document;
        Start = start;
        End = end;
    }

    public override string ToString() => Start.IsValid
        ? $"{Path}:{Line}:{Column}"
        : Path;
}
