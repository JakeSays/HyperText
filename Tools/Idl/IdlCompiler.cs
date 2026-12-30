// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using HyperText.Idl.Diagnostics;
using HyperText.Idl.Parsing;
using HyperText.Idl.SemanticAnalysis;
using HyperText.Idl.Semantics;
using HyperText.Idl.Syntax;
using HyperText.Idl.Text;

namespace HyperText.Idl;

/// <summary>
/// The whole compiler behind one call: parse a set of IDL files, bind them together and check them.
/// This is what a driver uses; the stages underneath are reachable but a caller needing all of them
/// in order needs this instead.
/// </summary>
/// <remarks>
/// The unit is the set, not the file. A name declared in one file is used in another, and a
/// <c>partial interface</c> or an <c>includes</c> statement *modifies* an interface declared
/// elsewhere — those edges point from the extension to its target, so no per-file dependency list
/// could find them. Every file that participates has to be handed over together.
///
/// A returned compilation is fully resolved and fully checked. Anything short of that is a failure
/// and comes back as null, because a generator running against a tree with holes emits plausible,
/// wrong output rather than stopping.
/// </remarks>
internal sealed class IdlCompiler
{
    /// <summary>
    /// The symbols <c>#if</c> and <c>#ifdef</c> test. A definition guarded by a symbol that is not
    /// here is parsed and discarded, so switched-off IDL still has to be well formed.
    /// </summary>
    public Dictionary<string, string> Defines { get; } = new(StringComparer.Ordinal);

    /// <summary>Reads each path and compiles the set.</summary>
    public Compilation? Compile(IEnumerable<string> paths, DiagnosticBag diagnostics,
        ITypeResolver? resolver = null, bool allowUnresolvedNames = false) =>
        Compile(Read(paths, diagnostics), diagnostics, resolver, allowUnresolvedNames);

    /// <summary>
    /// Compiles documents already in hand, for a caller holding sources that are not files.
    /// </summary>
    /// <param name="documents">The whole set that participates, since the unit is the set.</param>
    /// <param name="diagnostics">Where every stage reports.</param>
    /// <param name="resolver">Supplies names the set never declares. See
    /// <see cref="ITypeResolver"/>.</param>
    /// <param name="allowUnresolvedNames">
    /// Hands back a compilation even when the set refers to names nothing in it declares, listing
    /// them in <see cref="Compilation.UnresolvedNames"/> and reporting each as a warning. What
    /// keeps that honest is that every reference to a missing name reads <see cref="Unresolved"/> —
    /// never a substitute — so a consumer that cannot work around a hole checks
    /// <see cref="Compilation.IsFullyResolved"/> and stops. It buys nothing else: a syntax error, a
    /// name declared twice, a name resolving to something that is not a type, and every validation
    /// rule all still fail the compile.
    /// </param>
    public Compilation? Compile(IEnumerable<SourceDocument> documents, DiagnosticBag diagnostics,
        ITypeResolver? resolver = null, bool allowUnresolvedNames = false)
    {
        var errorsBefore = diagnostics.ErrorCount;
        var parsed = ImmutableArray.CreateBuilder<DocumentSyntax>();

        // Every file is parsed even after one fails, so a caller sees all the syntax errors at once
        // rather than one per run.
        foreach (var document in documents)
        {
            parsed.Add(Parser.Parse(document, diagnostics));
        }

        if (diagnostics.ErrorCount != errorsBefore)
        {
            return null;
        }

        var compilation = Analyzer.Analyze(parsed.ToImmutable(), Defines, diagnostics, resolver,
            allowUnresolvedNames);

        if (compilation is null)
        {
            return null;
        }

        return Validator.Validate(compilation, diagnostics)
            ? compilation
            : null;
    }

    /// <summary>
    /// A path that cannot be read is reported like any other finding rather than thrown, since a
    /// driver handing over a stale file list is an ordinary thing to happen.
    /// </summary>
    private static IEnumerable<SourceDocument> Read(IEnumerable<string> paths,
        DiagnosticBag diagnostics)
    {
        foreach (var path in paths)
        {
            var document = ReadDocument(path, diagnostics);

            if (document is not null)
            {
                yield return document;
            }
        }
    }

    private static SourceDocument? ReadDocument(string path, DiagnosticBag diagnostics)
    {
        try
        {
            return new SourceDocument(path, File.ReadAllText(path));
        }
        catch (IOException error)
        {
            ReportUnreadable(path, error.Message, diagnostics);
            return null;
        }
        catch (UnauthorizedAccessException error)
        {
            ReportUnreadable(path, error.Message, diagnostics);
            return null;
        }
    }

    private static void ReportUnreadable(string path, string reason, DiagnosticBag diagnostics) =>
        diagnostics.AddError($"cannot read '{path}': {reason}", new SourceDocument(path, ""),
            SourcePosition.Invalid, SourcePosition.Invalid);
}
