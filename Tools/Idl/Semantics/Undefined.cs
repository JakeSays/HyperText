// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>undefined</c>. What a spec means by an operation that returns nothing, and the type
/// that replaced the old <c>void</c>.</summary>
internal sealed class Undefined : IdlType
{
    public static Undefined Instance { get; } = new();

    private Undefined()
    {
    }

    public override string ToString() => "undefined";
}
