// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// One member of a dictionary. Not a <see cref="MemberDefinition"/> — dictionary members always
/// have a name, take no extended-attribute-bearing modifiers, and cannot arrive through a mixin.
/// </summary>
internal sealed class DictionaryMemberDefinition : LocatedSymbol
{
    public required Identifier Name { get; init; }

    public required TypeReference Type { get; init; }

    /// <summary>A required member must be supplied and may carry no default.</summary>
    public bool Required { get; init; }

    public Constant? Default { get; init; }

    public ExtendedAttributeList ExtendedAttributes { get; init; } = ExtendedAttributeList.Empty;

    public DictionaryMemberDefinition()
    {
    }

    [SetsRequiredMembers]
    public DictionaryMemberDefinition(SourceLocation location, Identifier name, TypeReference type,
        bool required, Constant? defaultValue,
        ImmutableArray<ExtendedAttribute> extendedAttributes)
    {
        Location = location;
        Name = name;
        Type = type;
        Required = required;
        Default = defaultValue;
        ExtendedAttributes = extendedAttributes;
    }

    public override string ToString() => Name.Text;
}
