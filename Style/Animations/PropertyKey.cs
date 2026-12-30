using System;
using HyperText.Css;

namespace HyperText.Style.Animations;

// A property that an animation can change, which can also be a custom one
internal readonly struct PropertyKey : IEquatable<PropertyKey>
{
    public CssPropertyId Property { get; }

    // The name with "--", or null for all other properties
    public string? CustomName { get; }

    public PropertyKey(CssPropertyId property)
    {
        Property = property;
    }

    public PropertyKey(string customName)
    {
        Property = CssPropertyId.Custom;
        CustomName = customName;
    }

    public bool Equals(PropertyKey other)
    {
        return Property == other.Property && CustomName == other.CustomName;
    }

    public override bool Equals(object? obj)
    {
        return obj is PropertyKey other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Property, CustomName);
    }

    public static bool operator ==(PropertyKey left, PropertyKey right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(PropertyKey left, PropertyKey right)
    {
        return !left.Equals(right);
    }
}
