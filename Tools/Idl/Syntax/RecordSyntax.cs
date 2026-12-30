// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>record&lt;K, V&gt;</c>. The key admits neither <c>?</c> nor extended attributes.
/// </summary>
/// <remarks>
/// The grammar writes the key as a bare <c>StringType</c>, but the spec states the same rule in
/// prose — "K must be one of DOMString, USVString, or ByteString" — so it is enforced during
/// validation rather than here. Accepting a general type keeps the diagnostic useful and admits a
/// typedef of a string type, which the grammar turns down on a technicality despite it meaning
/// exactly the same thing.
/// </remarks>
internal sealed class RecordSyntax : TypeSyntax
{
    public required TypeSyntax KeyType { get; init; }

    public required TypeUseSyntax ValueType { get; init; }

    public bool Nullable { get; init; }

    public RecordSyntax()
    {
    }

    [SetsRequiredMembers]
    public RecordSyntax(SourceLocation location, TypeSyntax keyType, TypeUseSyntax valueType,
        bool nullable)
    {
        Location = location;
        KeyType = keyType;
        ValueType = valueType;
        Nullable = nullable;
    }
}
