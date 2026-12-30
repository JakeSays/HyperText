// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary>
/// Anything usable as a type. Declarations double as types — an interface is one, and an
/// enumeration is a string type — so this sits between <see cref="Symbol"/> and both families
/// rather than beside them.
/// </summary>
/// <remarks>
/// The types with no structure — the primitives, the three strings, the fifteen buffers — are
/// **singletons**, reached through <c>Instance</c> and compared by reference. That works only
/// because nullability and use-site extended attributes live on <see cref="TypeReference"/> rather
/// than here.
///
/// The parameterized types are **not** shared. Interning <c>sequence&lt;T&gt;</c> by structure
/// would mean keying on the element's identity, which means forcing a
/// <see cref="TypeReference"/>'s target during analysis — the very thing deferring it avoids. So
/// two occurrences of <c>sequence&lt;long&gt;</c> are two objects, and comparing them means
/// comparing structure rather than references.
/// </remarks>
internal abstract class IdlType : Symbol
{
    /// <summary>The IDL spelling, for diagnostics.</summary>
    public abstract override string ToString();
}
