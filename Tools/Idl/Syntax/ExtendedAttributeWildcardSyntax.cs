// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary><c>[Exposed=*]</c> — an identifier assigned the wildcard.</summary>
internal sealed class ExtendedAttributeWildcardSyntax : ExtendedAttributeSyntax
{
    public ExtendedAttributeWildcardSyntax()
    {
    }

    [SetsRequiredMembers]
    public ExtendedAttributeWildcardSyntax(SourceLocation location, Identifier name)
    {
        Location = location;
        Name = name;
    }
}
