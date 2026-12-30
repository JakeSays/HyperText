// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// An extended attribute after analysis. Distinct from the syntax form because the two
/// argument-carrying shapes hold resolved <see cref="ParameterDefinition"/>s rather than argument
/// syntax with unresolved types.
/// </summary>
internal abstract class ExtendedAttribute : Symbol
{
    public required Identifier Name { get; init; }

    public required SourceLocation Location { get; init; }

    public override string ToString() => Name.Text;
}
