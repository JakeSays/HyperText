// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>A written <c>!</c>, as in <c>#if !defined(X)</c>.</summary>
internal sealed class NotConditionSyntax : ConditionSyntax
{
    public required ConditionSyntax Operand { get; init; }

    public NotConditionSyntax()
    {
    }

    [SetsRequiredMembers]
    public NotConditionSyntax(SourceLocation location, ConditionSyntax operand)
    {
        Location = location;
        Operand = operand;
    }
}
