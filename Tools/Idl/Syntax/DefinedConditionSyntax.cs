// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>defined(NAME)</c>, and what <c>#ifdef</c> and <c>#ifndef</c> reduce to. True when the symbol
/// is defined at all, whatever its value, so <c>#ifdef X</c> holds where <c>#if X</c> does not when
/// <c>X</c> is <c>0</c>.
/// </summary>
internal sealed class DefinedConditionSyntax : ConditionSyntax
{
    public required Identifier Name { get; init; }

    public DefinedConditionSyntax()
    {
    }

    [SetsRequiredMembers]
    public DefinedConditionSyntax(SourceLocation location, Identifier name)
    {
        Location = location;
        Name = name;
    }
}
