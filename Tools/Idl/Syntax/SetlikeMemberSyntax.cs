// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary><c>setlike&lt;T&gt;</c>, optionally <c>readonly</c>.</summary>
internal sealed class SetlikeMemberSyntax : InterfaceMemberSyntax
{
    public required TypeUseSyntax ValueType { get; init; }

    public bool ReadOnly { get; init; }

    public SetlikeMemberSyntax()
    {
    }

    [SetsRequiredMembers]
    public SetlikeMemberSyntax(SourceLocation location, TypeUseSyntax valueType,
        ImmutableArray<ExtendedAttributeSyntax> extendedAttributes, bool readOnly)
    {
        Location = location;
        ValueType = valueType;
        ExtendedAttributes = extendedAttributes;
        ReadOnly = readOnly;
    }
}
