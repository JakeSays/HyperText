using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace HyperText.Dom;

// Returns the same live collection for each request, so that its last position is still known in a loop such as
// "for (…) { element.ChildNodes[i] }". A collection lives as long as its node.
internal static class CollectionCache
{
    // A program that always searches for something new must not fill the memory.
    private const int MaximumCount = 64;

    private static readonly ConditionalWeakTable<Node, Dictionary<CollectionKey, object>> Collections = [];

    public static TCollection GetCollection<TCollection>(Node node, CollectionKey key, Func<TCollection> create)
        where TCollection : class
    {
        var collections = Collections.GetOrCreateValue(node);
        if (collections.TryGetValue(key, out var existing))
        {
            return (TCollection)existing;
        }

        if (collections.Count == MaximumCount)
        {
            collections.Clear();
        }

        var created = create();
        collections.Add(key, created);
        return created;
    }
}
