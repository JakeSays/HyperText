// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>any</c>. A <c>SingleType</c> alternative rather than a <c>DistinguishableType</c>, so the
/// grammar gives it no <c>Null</c> and it carries no nullability.
/// </summary>
internal sealed class AnySyntax : TypeSyntax
{
    public AnySyntax()
    {
    }

    [SetsRequiredMembers]
    public AnySyntax(SourceLocation location)
    {
        Location = location;
    }
}
