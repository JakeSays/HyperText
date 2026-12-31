using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace HyperText.Dom;

/// <summary>
/// A live view of all attributes whose name starts with <c>data-</c>. The name
/// <c>data-item-count</c> is <c>itemCount</c> here.
/// </summary>
public sealed class DataSet : IEnumerable<KeyValuePair<string, string>>
{
    private const string AttributePrefix = "data-";

    private readonly Element _element;

    /// <summary>
    /// The value of an attribute, or null if it is missing. Setting null removes the attribute.
    /// </summary>
    /// <param name="name">The name in the form of this class, such as <c>itemCount</c>.</param>
    /// <exception cref="DomException">
    /// The name has a hyphen in front of a small letter, or it is not valid.
    /// </exception>
    public string? this[string name]
    {
        get => HasHyphenedLetter(name)
            ? null
            : _element.Attributes.GetValue(GetAttributeName(name));
        set
        {
            if (value is null)
            {
                Remove(name);
                return;
            }

            if (HasHyphenedLetter(name))
            {
                throw new DomException(DomErrorKind.Syntax, $"The name '{name}' has a hyphen in front of a small letter.");
            }

            var attribute = GetAttributeName(name);
            if (!NameRules.IsAttributeLocalName(attribute.LocalName))
            {
                throw new DomException(DomErrorKind.InvalidCharacter, $"The name '{name}' is not valid.");
            }

            _element.SetAttribute(attribute, value);
        }
    }

    internal DataSet(Element element)
    {
        _element = element;
    }

    /// <summary>Removes an attribute.</summary>
    /// <param name="name">The name in the form of this class, such as <c>itemCount</c>.</param>
    /// <returns>True if the attribute was there.</returns>
    public bool Remove(string name)
    {
        var isThere = this[name] is not null;
        if (isThere)
        {
            _element.RemoveAttribute(GetAttributeName(name));
        }

        return isThere;
    }

    /// <summary>Lists the names in the form of this class together with their values.</summary>
    /// <returns>An enumerator over the attributes as they are at this moment.</returns>
    public IEnumerator<KeyValuePair<string, string>> GetEnumerator()
    {
        foreach (var attribute in _element.Attributes.Entries)
        {
            var name = attribute.Name;
            var isIncluded = name.Namespace is MarkupNamespace.None
                && name.LocalName.StartsWith(AttributePrefix, StringComparison.Ordinal)
                && !name.LocalName.AsSpan(AttributePrefix.Length).ContainsAnyInRange('A', 'Z');
            if (isIncluded)
            {
                yield return KeyValuePair.Create(RemoveHyphens(name.LocalName.AsSpan(AttributePrefix.Length)), attribute.Value);
            }
        }
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    private static string RemoveHyphens(ReadOnlySpan<char> name)
    {
        var result = new StringBuilder(name.Length);
        for (var i = 0; i < name.Length; i++)
        {
            var isEscaped = name[i] is '-' && i + 1 < name.Length && char.IsAsciiLetterLower(name[i + 1]);
            if (isEscaped)
            {
                i++;
            }

            var letter = isEscaped
                ? char.ToUpperInvariant(name[i])
                : name[i];
            result.Append(letter);
        }

        return result.ToString();
    }

    // Such a name would be the same attribute as one with a capital letter.
    private static bool HasHyphenedLetter(string name)
    {
        for (var i = 1; i < name.Length; i++)
        {
            if (name[i - 1] is '-' && char.IsAsciiLetterLower(name[i]))
            {
                return true;
            }
        }

        return false;
    }

    private AttributeName GetAttributeName(string name)
    {
        var result = new StringBuilder(AttributePrefix, AttributePrefix.Length + name.Length);
        foreach (var character in name)
        {
            if (char.IsAsciiLetterUpper(character))
            {
                result.Append('-').Append(char.ToLowerInvariant(character));
            }
            else
            {
                result.Append(character);
            }
        }

        return _element.Document.GetAttributeName(result.ToString());
    }
}
