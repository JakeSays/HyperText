// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// One condition a definition or member sits under. A definition carries a guard for every
/// enclosing directive, and survives only if all of them hold, so nesting needs no conjunction node
/// and the guards keep the source order they were written in.
/// </summary>
/// <remarks>
/// <see cref="Negated"/> is what lets the branch structure collapse into a flat list without
/// inventing nodes that were never written. <c>#ifndef X</c> is <c>defined(X)</c> negated.
/// A <c>#else</c> after <c>#if A</c> is <c>A</c> negated. An <c>#elif B</c> after <c>#if A</c> is
/// two guards: <c>A</c> negated, then <c>B</c> plain. Every
/// <see cref="ConditionSyntax"/> referenced is a real node at the position it was written, even
/// when the branch it guards is somewhere else.
/// </remarks>
internal sealed class ConditionalGuardSyntax : SyntaxNode
{
    public required ConditionSyntax Condition { get; init; }

    public bool Negated { get; init; }

    public ConditionalGuardSyntax()
    {
    }

    [SetsRequiredMembers]
    public ConditionalGuardSyntax(SourceLocation location, ConditionSyntax condition, bool negated)
    {
        Location = location;
        Condition = condition;
        Negated = negated;
    }
}
