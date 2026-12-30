// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Idl.Syntax;
using HyperText.Idl.Text;

namespace HyperText.Idl.SemanticAnalysis;

/// <summary>
/// Everything written under one name: the primary definition and every <c>partial</c> extending it,
/// gathered before anything is built.
/// </summary>
/// <remarks>
/// The partials usually live in other files — in this tree, all of them do — so the group can only
/// be complete once every document has been read. That is the reason analysis takes the whole set
/// rather than a file at a time.
/// </remarks>
internal sealed class DefinitionGroup
{
    public Identifier Name { get; }

    /// <summary>Null when only partials were found, which is an error the caller reports.</summary>
    public DefinitionSyntax? Primary { get; set; }

    public List<DefinitionSyntax> Partials { get; } = [];

    /// <summary>Falls back to the first partial so a diagnostic still has somewhere to point when
    /// the primary is missing.</summary>
    public SourceLocation PrimaryLocation =>
        Primary?.Location ?? Partials[0].Location;

    public DefinitionGroup(Identifier name)
    {
        Name = name;
    }

    /// <summary>
    /// The primary first, then each partial, partials ordered by the path of the file they were
    /// written in.
    /// </summary>
    /// <remarks>
    /// This is the order a merged member list inherits, so it decides the order the members of a
    /// multi-file interface are declared in — and for a binding generator that is the order the
    /// properties are installed, which is the order they enumerate in.
    ///
    /// Declaration order within a file is what carries meaning and is preserved. Between files
    /// there is nothing to preserve: the set arrives as a set, and three files each extending
    /// <c>GlobalEventHandlers</c> have no relative order of their own. Sorting by path gives them
    /// one that does not change when the caller enumerates its inputs differently.
    /// </remarks>
    public IEnumerable<DefinitionSyntax> InOrder()
    {
        if (Primary is not null)
        {
            yield return Primary;
        }

        foreach (var partial in ByDocument(Partials))
        {
            yield return partial;
        }
    }

    public ImmutableArray<SourceLocation> PartialLocations() =>
        [.. ByDocument(Partials).Select(partial => partial.Location)];

    // OrderBy is stable, so two partials of the same name in one file keep their order.
    private static IEnumerable<DefinitionSyntax> ByDocument(List<DefinitionSyntax> partials) =>
        partials.OrderBy(partial => partial.Location.Document.Path, StringComparer.Ordinal);
}
