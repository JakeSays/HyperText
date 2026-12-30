// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// A complex type declared under a name: an interface, a dictionary, an enumeration, a callback.
/// Everything a <see cref="TypeDefinition"/> is, plus an identifier other files can refer to it by.
/// </summary>
/// <remarks>
/// The one <see cref="TypeDefinition"/> that is not here is <see cref="Union"/>, which is written
/// inline and has no name to be found under.
/// </remarks>
internal abstract class NamedDefinition : TypeDefinition
{
    public required Identifier Name { get; init; }

    public override string ToString() => Name.Text;
}
