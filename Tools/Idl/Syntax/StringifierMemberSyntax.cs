// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// A bare <c>stringifier;</c>, the <c>";"</c> alternative of <c>StringifierRest</c>. The forms that
/// declare an attribute or an operation are those nodes with their <c>Stringifier</c> flag set.
/// </summary>
internal sealed class StringifierMemberSyntax : InterfaceMemberSyntax
{
    public StringifierMemberSyntax()
    {
    }

    [SetsRequiredMembers]
    public StringifierMemberSyntax(SourceLocation location,
        ImmutableArray<ExtendedAttributeSyntax> extendedAttributes)
    {
        Location = location;
        ExtendedAttributes = extendedAttributes;
    }
}
