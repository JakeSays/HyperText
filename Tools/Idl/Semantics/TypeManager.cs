// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace HyperText.Idl.Semantics;

/// <summary>
/// Every named declaration in a compilation, and the place a <see cref="TypeReference"/> goes to
/// find its target.
/// </summary>
/// <remarks>
/// It holds more than types: mixins and namespaces are named but are not types, and an
/// <c>includes</c> statement has to find a mixin by name like anything else.
///
/// The analyzer fills it while building, which is what lets a reference be created before the thing
/// it names exists. <c>Node.ownerDocument</c> is a <c>Document</c> and <c>Document.firstChild</c>
/// is a <c>Node</c>, so no build order resolves both; deferring the lookup to first read does.
/// </remarks>
internal sealed class TypeManager
{
    private readonly Dictionary<string, Symbol> _declarations = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IdlType> _extensions = new(StringComparer.Ordinal);
    private readonly ITypeResolver? _resolver;

    public int Count => _declarations.Count;

    public IEnumerable<Symbol> Declarations => _declarations.Values;

    /// <summary>Types a resolver supplied, in the order they were first asked for.</summary>
    public IEnumerable<IdlType> Extensions => _extensions.Values;

    public TypeManager(ITypeResolver? resolver = null)
    {
        _resolver = resolver;
    }

    public bool Contains(string name) => _declarations.ContainsKey(name);

    public Symbol? Find(string name) => _declarations.GetValueOrDefault(name);

    public T? Find<T>(string name)
        where T : Symbol =>
        _declarations.GetValueOrDefault(name) as T;

    /// <summary>
    /// The type a name refers to. Declarations win, and a name the set never declares falls to the
    /// <see cref="ITypeResolver"/> this was built with, if there is one.
    /// </summary>
    /// <remarks>
    /// Kept apart from <see cref="Find{T}"/> because only a *type* may come from a resolver — an
    /// <c>includes</c> statement hunting for a mixin must not find something a consumer invented.
    ///
    /// The first result for a name is cached and reused, so a resolver is asked once however many
    /// times the name appears. That is not only for speed: structureless types are compared by
    /// reference, and a resolver building a fresh object per call would break that quietly.
    /// </remarks>
    public IdlType? FindType(string name)
    {
        if (_declarations.GetValueOrDefault(name) is IdlType declared)
        {
            return declared;
        }

        if (_resolver is null)
        {
            return null;
        }

        if (_extensions.TryGetValue(name, out var cached))
        {
            return cached;
        }

        var resolved = _resolver.TryResolve(name);

        if (resolved is not null)
        {
            _extensions.Add(name, resolved);
        }

        return resolved;
    }

    public ImmutableArray<string> Names => [.. _declarations.Keys];

    /// <summary>False when the name is already taken, which the analyzer reports.</summary>
    internal bool TryAdd(string name, Symbol declaration) =>
        _declarations.TryAdd(name, declaration);
}
