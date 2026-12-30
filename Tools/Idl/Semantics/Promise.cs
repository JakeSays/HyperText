// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>Promise&lt;T&gt;</c>. Never nullable — the grammar gives it no <c>?</c>, and a promise that
/// might be null would defeat the point.
/// </summary>
internal sealed class Promise : IdlType
{
    public required TypeReference ResultType { get; init; }

    public Promise()
    {
    }

    [SetsRequiredMembers]
    public Promise(TypeReference resultType)
    {
        ResultType = resultType;
    }

    public override string ToString() => $"Promise<{ResultType}>";
}
