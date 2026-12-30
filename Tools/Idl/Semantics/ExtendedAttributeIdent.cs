// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>[PutForwards=name]</c>. <see cref="Identity"/> is kept as written and not resolved — what it
/// denotes depends entirely on which extended attribute this is.
/// </summary>
internal sealed class ExtendedAttributeIdent : ExtendedAttribute
{
    public required Identifier Identity { get; init; }

    public ExtendedAttributeIdent()
    {
    }

    [SetsRequiredMembers]
    public ExtendedAttributeIdent(SourceLocation location, Identifier name, Identifier identity)
    {
        Location = location;
        Name = name;
        Identity = identity;
    }
}
