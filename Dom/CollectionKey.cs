using System;

namespace HyperText.Dom;

// What tells the live collections of a node apart.
internal readonly struct CollectionKey : IEquatable<CollectionKey>
{
    private readonly CollectionKind _kind;
    private readonly string? _name;
    private readonly string? _namespaceAddress;

    public CollectionKey(CollectionKind kind, string? name = null, string? namespaceAddress = null)
    {
        _kind = kind;
        _name = name;
        _namespaceAddress = namespaceAddress;
    }

    public bool Equals(CollectionKey other)
    {
        return _kind == other._kind && _name == other._name && _namespaceAddress == other._namespaceAddress;
    }

    public override bool Equals(object? other)
    {
        return other is CollectionKey key && Equals(key);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(_kind, _name, _namespaceAddress);
    }
}
