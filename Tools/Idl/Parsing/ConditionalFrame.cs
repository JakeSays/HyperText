// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Generic;
using HyperText.Idl.Syntax;

namespace HyperText.Idl.Parsing;

/// <summary>
/// One open <c>#if</c> chain while parsing. Entering a later branch rewinds the guard list to
/// <see cref="GuardBaseCount"/> and re-pushes every earlier branch's guard inverted, which is how
/// <c>#elif</c> and <c>#else</c> get their negations without any node being invented.
/// </summary>
internal sealed class ConditionalFrame
{
    public int GuardBaseCount { get; }

    /// <summary>The guard each branch of this chain contributed, in source order. A
    /// <c>#else</c> contributes none.</summary>
    public List<ConditionalGuardSyntax> BranchGuards { get; } = [];

    /// <summary>The <c>#</c> that opened the chain, so an unterminated one can be reported at it.
    /// </summary>
    public Token Directive { get; }

    public bool SeenElse { get; set; }

    public ConditionalFrame(int guardBaseCount, Token directive)
    {
        GuardBaseCount = guardBaseCount;
        Directive = directive;
    }
}
