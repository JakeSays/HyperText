// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>any</c>: "the union of all other possible non-union types", behaving as a discriminated
/// union — every value carries a specific non-<c>any</c> type.
/// </summary>
/// <remarks>
/// Never nullable, because the grammar reaches it through <c>SingleType</c> rather than
/// <c>DistinguishableType</c> and so gives it no <c>?</c>. It does not need one: null is already in
/// the set.
/// </remarks>
internal sealed class Any : IdlType
{
    public static Any Instance { get; } = new();

    private Any()
    {
    }

    public override string ToString() => "any";
}
