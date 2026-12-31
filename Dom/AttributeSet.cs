using System;
using System.Collections.Immutable;

namespace HyperText.Dom;

/// <summary>
/// The attributes of an element. Elements with equal attributes share one object.
/// </summary>
public sealed class AttributeSet
{
    /// <summary>The set of every element that lacks attributes.</summary>
    public static AttributeSet Empty { get; } = new([]);

    /// <summary>The attributes in the order of the markup.</summary>
    public ImmutableArray<ElementAttribute> Entries { get; }

    // The id and the classes are prepared here, because selector matching reads them for every
    // element.

    /// <summary>The value of the id attribute, or null if it is missing or empty.</summary>
    public string? Id { get; }

    /// <summary>The words of the class attribute.</summary>
    public ImmutableArray<string> Classes { get; }

    internal AttributeSet(ImmutableArray<ElementAttribute> entries)
    {
        Entries = entries;
        var id = GetValue(HtmlAttribute.Id);
        Id = id is ""
            ? null
            : id;
        Classes = SplitClasses(GetValue(HtmlAttribute.Class));
    }

    /// <summary>Finds the value of an attribute that HTML defines.</summary>
    /// <param name="attribute">Any value except <see cref="HtmlAttribute.Unknown" />.</param>
    /// <returns>The value, or null if the attribute is missing.</returns>
    public string? GetValue(HtmlAttribute attribute)
    {
        if (attribute is HtmlAttribute.Unknown)
        {
            throw new ArgumentOutOfRangeException(nameof(attribute), attribute, "Search for an unknown attribute by its name object.");
        }

        foreach (var entry in Entries)
        {
            if (entry.Name.Attribute == attribute)
            {
                return entry.Value;
            }
        }

        return null;
    }

    /// <summary>Finds the value of an attribute by its name.</summary>
    /// <param name="name">
    /// The name, as <see cref="Document.GetAttributeName(ReadOnlySpan{char})" /> returns it.
    /// </param>
    /// <returns>The value, or null if the attribute is missing.</returns>
    public string? GetValue(AttributeName name)
    {
        var index = FindIndex(name);
        return index >= 0
            ? Entries[index].Value
            : null;
    }

    // Finds a name in the form that appears in markup. In XML, two attributes can look equal there,
    // and the first counts.
    internal AttributeName? FindName(ReadOnlySpan<char> qualifiedName)
    {
        foreach (var entry in Entries)
        {
            if (entry.Name.QualifiedName.AsSpan().SequenceEqual(qualifiedName))
            {
                return entry.Name;
            }
        }

        return null;
    }

    // An existing attribute keeps its place and its prefix.
    internal AttributeSet SetValue(AttributeName name, string value)
    {
        var index = FindIndex(name);
        var entries = index >= 0
            ? Entries.SetItem(index, new ElementAttribute(Entries[index].Name, value))
            : Entries.Add(new ElementAttribute(name, value));
        return new AttributeSet(entries);
    }

    // For an attribute node, which brings its own prefix along.
    internal AttributeSet Replace(AttributeName name, string value)
    {
        var entry = new ElementAttribute(name, value);
        var index = FindIndex(name);
        var entries = index >= 0
            ? Entries.SetItem(index, entry)
            : Entries.Add(entry);
        return new AttributeSet(entries);
    }

    internal AttributeSet Remove(AttributeName name)
    {
        var index = FindIndex(name);
        if (index < 0)
        {
            return this;
        }

        var entries = Entries.RemoveAt(index);
        return new AttributeSet(entries);
    }

    internal bool IsBefore(AttributeName first, AttributeName second)
    {
        return FindIndex(first) < FindIndex(second);
    }

    // The result is -1 if the attribute is missing.
    internal int FindIndex(AttributeName name)
    {
        for (var i = 0; i < Entries.Length; i++)
        {
            if (Entries[i].Name.Equals(name))
            {
                return i;
            }
        }

        return -1;
    }

    private static ImmutableArray<string> SplitClasses(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return [];
        }

        var classes = ImmutableArray.CreateBuilder<string>();
        foreach (var range in value.AsSpan().SplitAny(AsciiWhiteSpace.Characters))
        {
            var item = value[range];
            if (item is not "")
            {
                classes.Add(item);
            }
        }

        return classes.DrainToImmutable();
    }
}
