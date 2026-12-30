// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Idl.Syntax;

namespace HyperText.Idl.SemanticAnalysis;

/// <summary>
/// Decides whether a definition or member survives the conditional directives it sits under.
/// </summary>
/// <remarks>
/// Two forms that look alike and are not. A bare symbol is true when it is defined **and** its
/// value is not <c>"0"</c>; <c>defined(X)</c> tests presence alone. So under
/// <c>WEB_ENABLE_MEDIA=0</c>, <c>#ifdef WEB_ENABLE_MEDIA</c> holds where <c>#if WEB_ENABLE_MEDIA</c>
/// does not. That asymmetry is inherited from the old C++ LibIDL and from C, and code depends on
/// it.
/// </remarks>
internal sealed class ConditionEvaluator
{
    private readonly IReadOnlyDictionary<string, string> _defines;

    public ConditionEvaluator(IReadOnlyDictionary<string, string> defines)
    {
        _defines = defines;
    }

    /// <summary>Whether every guard holds, which is what a definition needs to survive.</summary>
    public bool IsActive(ImmutableArray<ConditionalGuardSyntax> guards)
    {
        if (guards.IsDefaultOrEmpty)
        {
            return true;
        }

        foreach (var guard in guards)
        {
            if (Evaluate(guard.Condition) == guard.Negated)
            {
                return false;
            }
        }

        return true;
    }

    public bool Evaluate(ConditionSyntax condition) => condition switch
    {
        SymbolConditionSyntax symbol => IsTruthy(symbol.Name.Text),
        DefinedConditionSyntax defined => _defines.ContainsKey(defined.Name.Text),
        NotConditionSyntax not => !Evaluate(not.Operand),
        _ => false,
    };

    private bool IsTruthy(string name) =>
        _defines.TryGetValue(name, out var value) && value != "0";
}
