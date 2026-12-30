// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>record&lt;K, V&gt;</c>: an ordered map. The key must be one of the concrete string types — not
/// any string type, so an enumeration will not do — which validation enforces, since the parser
/// accepts a general type there to keep the diagnostic useful.
/// </summary>
/// <remarks>
/// The key is a <see cref="TypeReference"/> rather than a <see cref="StringType"/> because it is
/// written as a name and names bind after the whole set is built. Storing the resolved type here
/// would mean reading a target during analysis, which for anything not yet bound reads
/// <see cref="Unresolved"/> and freezes that in.
/// </remarks>
internal sealed class Record : IdlType
{
    public required TypeReference KeyType { get; init; }

    public required TypeReference ValueType { get; init; }

    public Record()
    {
    }

    [SetsRequiredMembers]
    public Record(TypeReference keyType, TypeReference valueType)
    {
        KeyType = keyType;
        ValueType = valueType;
    }

    public override string ToString() => $"record<{KeyType}, {ValueType}>";
}
