// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections;
using System.Collections.Generic;
using HyperText.Idl.Text;

namespace HyperText.Idl.Diagnostics;

/// <summary>
/// Where every stage puts what it found. One bag is shared across a whole compilation, so a stage
/// that wants to know whether it alone succeeded compares <see cref="ErrorCount"/> before and after
/// rather than asking whether the bag is clean.
/// </summary>
internal sealed class DiagnosticBag : IEnumerable<Diagnostic>
{
    private readonly List<Diagnostic> _diagnostics = [];

    public int Count => _diagnostics.Count;

    public int ErrorCount { get; private set; }

    public bool HasErrors => ErrorCount > 0;

    public void Add(Diagnostic diagnostic)
    {
        _diagnostics.Add(diagnostic);

        if (diagnostic.Severity == DiagnosticSeverity.Error)
        {
            ErrorCount++;
        }
    }

    public void AddError(string message, SourceDocument document, SourcePosition start,
        SourcePosition end) =>
        Add(new Diagnostic(DiagnosticSeverity.Error, message, document, start, end));

    public void AddWarning(string message, SourceDocument document, SourcePosition start,
        SourcePosition end) =>
        Add(new Diagnostic(DiagnosticSeverity.Warning, message, document, start, end));

    public IEnumerator<Diagnostic> GetEnumerator() => _diagnostics.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
