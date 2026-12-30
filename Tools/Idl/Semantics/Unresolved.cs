// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary>
/// The target of a reference whose name never resolved. Not a WebIDL type — it exists so that a
/// failure is visible instead of being disguised.
/// </summary>
/// <remarks>
/// A <see cref="Compilation"/> the analyzer returns can never contain one: analysis resolves every
/// reference and returns nothing if any failed. It appears only on a tree built by hand, or one
/// whose analysis reported errors and was used regardless — and there, a generator that reaches it
/// can say so.
///
/// The earlier fallback was <see cref="Any"/>, which was worse for exactly the reason it looked
/// convenient: <c>any</c> is a real type, so an unresolved reference was indistinguishable from a
/// genuine one and would have produced plausible, wrong output.
/// </remarks>
internal sealed class Unresolved : IdlType
{
    public static Unresolved Instance { get; } = new();

    private Unresolved()
    {
    }

    public override string ToString() => "<unresolved>";
}
