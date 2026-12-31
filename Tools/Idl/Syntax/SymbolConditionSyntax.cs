// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// A bare symbol, as in <c>#if WEB_ENABLE_WORKERS</c>. True when the symbol is defined and its
/// value is not <c>"0"</c> — which is what makes it differ from
/// <see cref="DefinedConditionSyntax"/> and what lets <c>WEB_ENABLE_MEDIA=0</c> read as false,
/// matching the C++ side.
/// </summary>
internal sealed class SymbolConditionSyntax : ConditionSyntax
{
    public required Identifier Name { get; init; }

    public SymbolConditionSyntax()
    {
    }

    [SetsRequiredMembers]
    public SymbolConditionSyntax(SourceLocation location, Identifier name)
    {
        Location = location;
        Name = name;
    }
}
