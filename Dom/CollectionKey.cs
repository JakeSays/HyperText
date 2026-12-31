using System;

namespace HyperText.Dom;

// The key of a live collection among all those of a node
internal readonly struct CollectionKey : IEquatable<CollectionKey>
{
    private readonly CollectionKind _kind;
    private readonly string? _name;
    private readonly string? _namespaceUri;

    public CollectionKey(CollectionKind kind, string? name = null, string? namespaceUri = null)
    {
        _kind = kind;
        _name = name;
        _namespaceUri = namespaceUri;
    }

    public bool Equals(CollectionKey other)
    {
        return _kind == other._kind && _name == other._name && _namespaceUri == other._namespaceUri;
    }

    public override bool Equals(object? other)
    {
        return other is CollectionKey key && Equals(key);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(_kind, _name, _namespaceUri);
    }
}
