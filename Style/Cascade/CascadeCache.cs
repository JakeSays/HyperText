using System;
using System.Collections.Generic;
using HyperText.Css.Selectors;
using HyperText.Dom;

namespace HyperText.Style.Cascade;

// Remembers the results of the cascade. Elements with the same declarations and the same parent
// style have the same style, which covers the many equal cells and paragraphs of a newsletter.
internal sealed class CascadeCache
{
    private readonly Dictionary<Key, ComputedStyle> _styles = [];
    private readonly int _maximumCount;

    // A page with very many different styles would fill the memory. Beyond the limit, the cache
    // starts again.
    public CascadeCache(int maximumCount)
    {
        _maximumCount = maximumCount;
    }

    // For an element, the part is null. For a part of an element, the name is null.
    public ComputedStyle? Find(List<MatchedBlock> blocks, ElementName? name, CssPseudoElement? part, ComputedStyle parent, ComputedStyle layoutParent)
    {
        return _styles.GetValueOrDefault(new Key(blocks, name, part, parent, layoutParent));
    }

    public void Add(List<MatchedBlock> blocks, ElementName? name, CssPseudoElement? part, ComputedStyle parent, ComputedStyle layoutParent, ComputedStyle style)
    {
        if (_styles.Count >= _maximumCount)
        {
            _styles.Clear();
        }

        // The caller uses the list again for the next element.
        _styles[new Key([.. blocks], name, part, parent, layoutParent)] = style;
    }

    public void Clear()
    {
        _styles.Clear();
    }

    private readonly struct Key : IEquatable<Key>
    {
        private readonly List<MatchedBlock> _blocks;
        private readonly ElementName? _name;
        private readonly CssPseudoElement? _part;
        private readonly ComputedStyle _parent;
        private readonly ComputedStyle _layoutParent;

        public Key(List<MatchedBlock> blocks, ElementName? name, CssPseudoElement? part, ComputedStyle parent, ComputedStyle layoutParent)
        {
            _blocks = blocks;
            _name = name;
            _part = part;
            _parent = parent;
            _layoutParent = layoutParent;
        }

        public bool Equals(Key other)
        {
            var hasSameTarget = _parent == other._parent
                && _layoutParent == other._layoutParent
                && _part == other._part
                && Equals(_name, other._name);
            if (!hasSameTarget || _blocks.Count != other._blocks.Count)
            {
                return false;
            }

            for (var i = 0; i < _blocks.Count; i++)
            {
                if (_blocks[i] != other._blocks[i])
                {
                    return false;
                }
            }

            return true;
        }

        public override bool Equals(object? obj)
        {
            return obj is Key other && Equals(other);
        }

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(_name);
            hash.Add(_part);
            hash.Add(_parent);
            hash.Add(_layoutParent);
            foreach (var block in _blocks)
            {
                hash.Add(block);
            }

            return hash.ToHashCode();
        }
    }
}
