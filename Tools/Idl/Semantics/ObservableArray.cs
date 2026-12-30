// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;

namespace HyperText.Idl.Semantics;

/// <summary><c>ObservableArray&lt;T&gt;</c>: a mutable list whose changes the implementation
/// observes.</summary>
internal sealed class ObservableArray : IdlType
{
    public required TypeReference ElementType { get; init; }

    public ObservableArray()
    {
    }

    [SetsRequiredMembers]
    public ObservableArray(TypeReference elementType)
    {
        ElementType = elementType;
    }

    public override string ToString() => $"ObservableArray<{ElementType}>";
}
