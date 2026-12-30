// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// A member of an interface, mixin, namespace or callback interface.
/// </summary>
/// <remarks>
/// <see cref="Name"/> is nullable because a member need not have one: a <c>constructor</c> has no
/// name, and neither does an anonymous special operation such as <c>getter DOMString (unsigned
/// long index);</c>.
/// </remarks>
internal abstract class MemberDefinition : LocatedSymbol
{
    public Identifier? Name { get; init; }

    /// <summary>
    /// The mixin this member arrived through, or null when it was declared on the interface itself.
    /// Kept because a clash diagnostic needs to say where each side came from, and after folding
    /// the two look identical.
    /// </summary>
    public MixinDefinition? Origin { get; init; }

    public ExtendedAttributeList ExtendedAttributes { get; init; } = ExtendedAttributeList.Empty;

    public override string ToString() => Name?.Text ?? "<anonymous>";
}
