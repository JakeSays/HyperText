// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;

namespace HyperText.Idl.Semantics;

/// <summary>
/// The result of analysing a set of documents together: every declaration that survived, and the
/// table to find them by name.
/// </summary>
/// <remarks>
/// The unit is the set, not the file. WebIDL's conformance class is a "conforming set of IDL
/// fragments", judged only taken together, and the set is explicitly unordered — so a lone
/// <c>.idl</c> is not a thing the spec calls correct or incorrect. Partials, <c>includes</c>
/// statements and typedefs are gone by this point; they existed only to be resolved.
/// </remarks>
internal sealed class Compilation
{
    public required TypeManager Types { get; init; }

    /// <summary>
    /// Names nothing in the set declared, sorted and without repeats. Empty unless the compiler was
    /// told to allow them, since otherwise a set with a missing name produces no compilation at all.
    /// </summary>
    /// <remarks>
    /// Every reference to one of these reads <see cref="Unresolved"/> — never a substitute that
    /// might pass for the real thing. A consumer that cannot work with holes should check
    /// <see cref="IsFullyResolved"/> and stop.
    /// </remarks>
    public ImmutableArray<string> UnresolvedNames { get; init; } = [];

    public bool IsFullyResolved => UnresolvedNames.IsEmpty;

    /// <summary>In the order the documents were given, and within a document in source order.
    /// </summary>
    public required ImmutableArray<NamedDefinition> Definitions { get; init; }

    public required ImmutableArray<MixinDefinition> Mixins { get; init; }

    public required ImmutableArray<NamespaceDefinition> Namespaces { get; init; }
}
