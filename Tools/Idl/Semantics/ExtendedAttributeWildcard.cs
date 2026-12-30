// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary><c>[Exposed=*]</c>: every global, rather than a listed set.</summary>
internal sealed class ExtendedAttributeWildcard : ExtendedAttribute
{
    public ExtendedAttributeWildcard()
    {
    }

    [SetsRequiredMembers]
    public ExtendedAttributeWildcard(SourceLocation location, Identifier name)
    {
        Location = location;
        Name = name;
    }
}
