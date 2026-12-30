// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using HyperText.Idl.Semantics;

namespace HyperText.Idl;

/// <summary>
/// Supplies types for names an IDL set never declares, so a consumer whose dialect has words WebIDL
/// does not can compile its own corpus without the compiler learning them.
/// </summary>
/// <remarks>
/// LibWeb is the case this exists for. <c>Utf16DOMString</c> and <c>Utf16USVString</c> are written
/// 1,349 times across its corpus and declared nowhere: they are the binding generator's vocabulary,
/// not the language's, and the spec index contains no occurrence of either. Building those two
/// names into the compiler would put one consumer's dialect inside it permanently; a resolver keeps
/// the compiler spelling only what the spec spells and hands the rest to whoever invented it.
///
/// A resolver is consulted only for names the set does not declare, so it can never shadow real
/// IDL — and a later typedef in the corpus would take over silently, which is the right direction
/// for a dialect that is on its way out.
/// </remarks>
internal interface ITypeResolver
{
    /// <summary>
    /// The type that name refers to, or null to leave it unresolved and let the compiler report it.
    /// </summary>
    /// <remarks>
    /// Asked at most once per name per compilation: the result is cached and handed to every later
    /// use of that name. Structureless types are compared by reference, so returning a fresh object
    /// each call would otherwise break that comparison quietly.
    /// </remarks>
    public IdlType? TryResolve(string name);
}
