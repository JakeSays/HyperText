// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary>
/// Base of the semantic tree. Where a syntax node records what one file said, a symbol records what
/// the whole set of files means, so the two are not in correspondence: typedefs are resolved
/// through, mixins are folded in, partials are merged, and conditionals have been evaluated.
/// </summary>
/// <remarks>
/// Provenance is not here. Interned types — <c>long</c>, <c>sequence&lt;DOMString&gt;</c> — have no
/// one place they were written, so a <c>Syntax</c> member on this base would be empty for most of
/// the hierarchy. The nodes that were built from a specific piece of a specific file declare their
/// own <c>Syntax</c>, typed to the syntax node they actually came from, which saves every consumer
/// a downcast.
/// </remarks>
internal abstract class Symbol
{
}
