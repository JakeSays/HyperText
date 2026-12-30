// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>ByteString</c>, <c>DOMString</c> and <c>USVString</c>. Interned, one per kind.
/// </summary>
/// <remarks>
/// The spec's "string types" at index line 5691 also counts every enumeration type, because an
/// enumeration's values are strings and it converts like one. That is not modelled by inheritance
/// here: an <see cref="EnumDefinition"/> is a definition, not a string, and lives with the other
/// declared types. Code that needs the spec's wider grouping should ask for it directly.
/// </remarks>
internal abstract class StringType : IdlType
{
}
