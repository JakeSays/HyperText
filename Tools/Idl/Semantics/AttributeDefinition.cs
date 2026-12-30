// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary><c>attribute DOMString name;</c> and its modified forms.</summary>
internal sealed class AttributeDefinition : MemberDefinition
{
    public required TypeReference Type { get; init; }

    public bool ReadOnly { get; init; }

    /// <summary>An <c>inherit</c> attribute: the getter defers to the inherited one, so only the
    /// setter is this interface's.</summary>
    public bool Inherit { get; init; }

    /// <summary>On the interface object rather than the prototype.</summary>
    public bool Static { get; init; }

    /// <summary>Declared with <c>stringifier</c>, making this attribute's value the result of
    /// converting the object to a string.</summary>
    public bool Stringifier { get; init; }

    public AttributeDefinition()
    {
    }

    [SetsRequiredMembers]
    public AttributeDefinition(SourceLocation location, Identifier name, TypeReference type,
        ImmutableArray<ExtendedAttribute> extendedAttributes, bool readOnly, bool inherit,
        bool isStatic, bool stringifier)
    {
        Location = location;
        Name = name;
        Type = type;
        ExtendedAttributes = extendedAttributes;
        ReadOnly = readOnly;
        Inherit = inherit;
        Static = isStatic;
        Stringifier = stringifier;
    }
}
