using System.Collections.Generic;

namespace HyperText.Style.Animations;

// Everything that changes an element or a part of it at the current time. The cascade applies it
// after all declarations.
internal sealed class AnimationEffects
{
    private readonly Dictionary<PropertyKey, List<PropertyEffect>> _effects = [];

    public Dictionary<PropertyKey, List<PropertyEffect>>.KeyCollection Properties => _effects.Keys;

    public bool IsEmpty => _effects.Count == 0;

    // Each effect is applied to the result of the one before it.
    public void Add(PropertyKey property, PropertyEffect effect)
    {
        if (!_effects.TryGetValue(property, out var effects))
        {
            effects = [];
            _effects.Add(property, effects);
        }

        effects.Add(effect);
    }

    public bool Contains(PropertyKey property)
    {
        return _effects.ContainsKey(property);
    }

    // The result is null if nothing changes the property.
    public List<PropertyEffect>? Find(PropertyKey property)
    {
        return _effects.GetValueOrDefault(property);
    }
}
