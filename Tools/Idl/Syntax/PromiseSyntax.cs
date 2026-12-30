// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>Promise&lt;T&gt;</c>. A <c>SingleType</c> alternative rather than a
/// <c>DistinguishableType</c>, so the grammar gives it no <c>Null</c> and it carries no
/// nullability. The result is a bare <c>Type</c>, which admits no extended attributes either.
/// </summary>
internal sealed class PromiseSyntax : TypeSyntax
{
    public required TypeUseSyntax ResultType { get; init; }

    public PromiseSyntax()
    {
    }

    [SetsRequiredMembers]
    public PromiseSyntax(SourceLocation location, TypeUseSyntax resultType)
    {
        Location = location;
        ResultType = resultType;
    }
}
