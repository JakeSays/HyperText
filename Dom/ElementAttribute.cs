using System;

namespace HyperText.Dom;

/// <summary>One attribute of an element.</summary>
public readonly struct ElementAttribute : IEquatable<ElementAttribute>
{
    /// <summary>The name and namespace.</summary>
    public AttributeName Name { get; }

    /// <summary>The value, or an empty string if the markup only has the name.</summary>
    public string Value { get; }

    /// <summary>Creates an attribute for a new element.</summary>
    /// <param name="name">The name.</param>
    /// <param name="value">The value, which can be empty.</param>
    public ElementAttribute(AttributeName name, string value)
    {
        Name = name;
        Value = value;
    }

    /// <summary>Creates an attribute that HTML defines for a new element.</summary>
    /// <param name="attribute">Any value except <see cref="HtmlAttribute.Unknown" />.</param>
    /// <param name="value">The value, which can be empty.</param>
    public ElementAttribute(HtmlAttribute attribute, string value)
        : this(AttributeName.Create(attribute), value)
    {
    }

    /// <summary>Compares the name with its prefix, and the value.</summary>
    /// <param name="other">The attribute to compare with.</param>
    /// <returns>True if both are equal.</returns>
    public bool Equals(ElementAttribute other)
    {
        return Name.Equals(other.Name) && Value == other.Value && Name.Prefix == other.Name.Prefix;
    }

    /// <summary>Compares the name and the value.</summary>
    /// <param name="other">The object to compare with.</param>
    /// <returns>True if the object is an equal <see cref="ElementAttribute" />.</returns>
    public override bool Equals(object? other)
    {
        return other is ElementAttribute attribute && Equals(attribute);
    }

    /// <summary>Computes a hash code from the name and the value.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        return HashCode.Combine(Name, Value);
    }

    /// <summary>
    /// Describes the attribute for a debugger. The result is not safe to use as markup.
    /// </summary>
    /// <returns>The name and the value.</returns>
    public override string ToString()
    {
        return $"{Name}=\"{Value}\"";
    }
}
