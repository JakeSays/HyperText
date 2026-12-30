// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// One parameter of an operation, constructor or callback. A parameter rather than an argument
/// because this is the declaration; the grammar's <c>Argument</c> is the spelling of one.
/// </summary>
internal sealed class ParameterDefinition : Symbol
{
    public required Identifier Name { get; init; }

    public required TypeReference Type { get; init; }

    public required SourceLocation Location { get; init; }

    public bool Optional { get; init; }

    public bool Variadic { get; init; }

    /// <summary>The default written after <c>=</c>, or null when there was none.</summary>
    public Constant? Default { get; init; }

    public ExtendedAttributeList ExtendedAttributes { get; init; } = ExtendedAttributeList.Empty;

    public ParameterDefinition()
    {
    }

    [SetsRequiredMembers]
    public ParameterDefinition(SourceLocation location, Identifier name, TypeReference type,
        bool optional, bool variadic, Constant? defaultValue,
        ImmutableArray<ExtendedAttribute> extendedAttributes)
    {
        Location = location;
        Name = name;
        Type = type;
        Optional = optional;
        Variadic = variadic;
        Default = defaultValue;
        ExtendedAttributes = extendedAttributes;
    }

    public override string ToString() => Name.Text;
}
