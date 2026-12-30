// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace HyperText.Idl.Semantics;

/// <summary>
/// The extended attributes written on one declaration, in source order, with the lookups everything
/// that reads them needs.
/// </summary>
/// <remarks>
/// A type rather than a bare array because looking one up by name is the only thing anyone ever
/// does with the collection, and every caller writing that search by hand gets it subtly different
/// — case, first-versus-last, whether the form matters.
///
/// Order is kept because it is how the source read, and duplicates are possible, so
/// <see cref="Find"/> takes the first.
/// </remarks>
internal sealed class ExtendedAttributeList : IEnumerable<ExtendedAttribute>
{
    public static ExtendedAttributeList Empty { get; } = new([]);

    public ImmutableArray<ExtendedAttribute> Attributes { get; }

    public int Count => Attributes.Length;

    public bool IsEmpty => Attributes.IsEmpty;

    public ExtendedAttributeList(ImmutableArray<ExtendedAttribute> attributes)
    {
        Attributes = attributes.IsDefault
            ? []
            : attributes;
    }

    /// <summary>
    /// Lets a builder hand over the array it already has. Total and allocation-only — there is no
    /// input this rejects, so nothing is hidden behind it.
    /// </summary>
    public static implicit operator ExtendedAttributeList(
        ImmutableArray<ExtendedAttribute> attributes) =>
        new(attributes);

    /// <summary>Whether one was written, whatever form it took.</summary>
    public bool Has(string name) => Find(name) is not null;

    /// <summary>Whether any of these was written.</summary>
    public bool HasAny(params ReadOnlySpan<string> names)
    {
        foreach (var name in names)
        {
            if (Has(name))
            {
                return true;
            }
        }

        return false;
    }

    public ExtendedAttribute? Find(string name)
    {
        foreach (var attribute in Attributes)
        {
            if (string.Equals(attribute.Name.Text, name, StringComparison.Ordinal))
            {
                return attribute;
            }
        }

        return null;
    }

    /// <summary>
    /// The one written in a particular form, or null. <c>[Reflect]</c> and <c>[Reflect=name]</c>
    /// are the same attribute in two forms, and a caller wanting the value wants only the second.
    /// </summary>
    public T? Find<T>(string name)
        where T : ExtendedAttribute =>
        Find(name) as T;

    /// <summary>
    /// The identifier assigned to it, as in <c>[ImplementedAs=foo]</c>, or null when it was not
    /// written or carried no identifier.
    /// </summary>
    public string? Identity(string name) => Find<ExtendedAttributeIdent>(name)?.Identity.Text;

    public IEnumerator<ExtendedAttribute> GetEnumerator() =>
        ((IEnumerable<ExtendedAttribute>)Attributes).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public override string ToString() => Count == 0
        ? "[]"
        : $"[{string.Join(", ", Attributes.Select(attribute => attribute.Name))}]";
}
