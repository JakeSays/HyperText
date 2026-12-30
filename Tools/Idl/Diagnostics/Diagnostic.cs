// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using HyperText.Idl.Text;

namespace HyperText.Idl.Diagnostics;

/// <summary>
/// Something the compiler wants to say about a span of source. Every stage reports through these
/// rather than throwing, because a malformed <c>.idl</c> is an expected input.
/// </summary>
internal sealed class Diagnostic
{
    public DiagnosticSeverity Severity { get; }

    public string Message { get; }

    public SourceDocument Document { get; }

    public SourcePosition Start { get; }

    /// <summary>One past the last character, matching how a token spells its extent.</summary>
    public SourcePosition End { get; }

    private string SeverityText => Severity switch
    {
        DiagnosticSeverity.Error => "error",
        _ => "warning",
    };

    public Diagnostic(DiagnosticSeverity severity, string message, SourceDocument document,
        SourcePosition start, SourcePosition end)
    {
        Severity = severity;
        Message = message;
        Document = document;
        Start = start;
        End = end;
    }

    /// <summary>
    /// The position is left out when there is none, rather than printed as a placeholder an editor
    /// would try to jump to.
    /// </summary>
    public override string ToString() => Start.IsValid
        ? $"{Document.Path}:{Start}: {SeverityText}: {Message}"
        : $"{Document.Path}: {SeverityText}: {Message}";
}
