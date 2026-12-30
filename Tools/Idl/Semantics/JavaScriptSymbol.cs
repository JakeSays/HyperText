// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>symbol</c>: the ECMAScript symbol primitive, an opaque non-object value equal only to itself.
/// </summary>
/// <remarks>
/// Reachable in practice through <c>any</c> rather than by being declared — <c>any</c> is a
/// discriminated union over the IDL types and this is the arm a JavaScript Symbol lands in. It is
/// also one of the two types, with <c>object</c>, that cannot be written as a constant, which is
/// why no well-known symbol key can be expressed in IDL at all.
/// </remarks>
internal sealed class JavaScriptSymbol : IdlType
{
    public static JavaScriptSymbol Instance { get; } = new();

    private JavaScriptSymbol()
    {
    }

    public override string ToString() => "symbol";
}
