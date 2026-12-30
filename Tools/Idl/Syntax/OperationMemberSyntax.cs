// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>undefined append(DOMString name, DOMString value);</c>, and the special forms that prefix it
/// with <c>getter</c>, <c>setter</c> or <c>deleter</c>.
/// </summary>
internal sealed class OperationMemberSyntax : InterfaceMemberSyntax
{
    public required TypeUseSyntax ReturnType { get; init; }

    /// <summary>Null for an anonymous special operation, where the grammar's
    /// <c>OptionalOperationName</c> took its epsilon branch.</summary>
    public required Identifier? Name { get; init; }

    public required ImmutableArray<ArgumentSyntax> Arguments { get; init; }

    public SpecialOperation Special { get; init; }

    public bool Static { get; init; }

    public OperationMemberSyntax()
    {
    }

    [SetsRequiredMembers]
    public OperationMemberSyntax(SourceLocation location, TypeUseSyntax returnType,
        Identifier? name, ImmutableArray<ArgumentSyntax> arguments,
        ImmutableArray<ExtendedAttributeSyntax> extendedAttributes, SpecialOperation special,
        bool isStatic)
    {
        Location = location;
        ReturnType = returnType;
        Name = name;
        Arguments = arguments;
        ExtendedAttributes = extendedAttributes;
        Special = special;
        Static = isStatic;
    }
}
