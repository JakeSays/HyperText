// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>object</c>: "the set of all possible non-null object references". Unstructured — no members,
/// nothing to introspect — and the only way to admit null is the nullable form <c>object?</c>.
/// </summary>
internal sealed class ObjectRef : IdlType
{
    public static ObjectRef Instance { get; } = new();

    private ObjectRef()
    {
    }

    public override string ToString() => "object";
}
