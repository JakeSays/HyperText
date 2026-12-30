// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Syntax;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// An operation, and the special forms prefixed with <c>getter</c>, <c>setter</c> or
/// <c>deleter</c>. Called an operation rather than a method because that is the spec's word for it.
/// </summary>
/// <remarks>
/// <see cref="MemberDefinition.Name"/> is null for an anonymous special operation such as
/// <c>getter DOMString (unsigned long index);</c>, which declares indexed access without adding a
/// callable name.
/// </remarks>
internal sealed class OperationDefinition : MemberDefinition
{
    public required TypeReference ReturnType { get; init; }

    public required ImmutableArray<ParameterDefinition> Parameters { get; init; }

    public SpecialOperation Special { get; init; }

    public bool Static { get; init; }

    public OperationDefinition()
    {
    }

    [SetsRequiredMembers]
    public OperationDefinition(SourceLocation location, Identifier? name,
        TypeReference returnType,
        ImmutableArray<ParameterDefinition> parameters,
        ImmutableArray<ExtendedAttribute> extendedAttributes, SpecialOperation special,
        bool isStatic)
    {
        Location = location;
        Name = name;
        ReturnType = returnType;
        Parameters = parameters;
        ExtendedAttributes = extendedAttributes;
        Special = special;
        Static = isStatic;
    }
}
