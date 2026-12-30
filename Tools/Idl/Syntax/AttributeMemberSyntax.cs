// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>attribute DOMString name;</c>. The grammar reaches <c>AttributeRest</c> through several
/// members that each prepend a modifier; the flags record which one it came through.
/// </summary>
internal sealed class AttributeMemberSyntax : InterfaceMemberSyntax
{
    public required TypeUseSyntax Type { get; init; }

    public required Identifier Name { get; init; }

    public bool ReadOnly { get; init; }

    public bool Inherit { get; init; }

    public bool Static { get; init; }

    /// <summary>Set for <c>stringifier attribute …</c>, which declares the attribute and marks it
    /// as the stringifier in one member.</summary>
    public bool Stringifier { get; init; }

    public AttributeMemberSyntax()
    {
    }

    [SetsRequiredMembers]
    public AttributeMemberSyntax(SourceLocation location, TypeUseSyntax type, Identifier name,
        ImmutableArray<ExtendedAttributeSyntax> extendedAttributes, bool readOnly, bool inherit,
        bool isStatic, bool stringifier)
    {
        Location = location;
        Type = type;
        Name = name;
        ExtendedAttributes = extendedAttributes;
        ReadOnly = readOnly;
        Inherit = inherit;
        Static = isStatic;
        Stringifier = stringifier;
    }
}
