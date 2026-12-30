// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary><c>boolean</c>. Named <c>Bool</c> to stay clear of <c>System.Boolean</c>.</summary>
internal sealed class Bool : PrimitiveType
{
    public static Bool Instance { get; } = new();

    private Bool()
    {
    }

    public override string ToString() => "boolean";
}
