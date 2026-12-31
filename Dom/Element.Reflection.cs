using System;
using System.Collections.Immutable;

namespace HyperText.Dom;

// The rules of the HTML Standard for properties that show an attribute. The generated classes call
// these methods.
public partial class Element
{
    // Keywords are the same in upper and lower case. The result is in lower case, or null if the
    // attribute is missing.
    internal string? GetKeyword(HtmlAttribute attribute)
    {
        return GetAttribute(attribute) is { } text
            ? AsciiLetters.ToLower(text)
            : null;
    }

    private protected void SetOptionalAttribute(HtmlAttribute attribute, string? value)
    {
        if (value is null)
        {
            RemoveAttribute(attribute);
        }
        else
        {
            SetAttribute(attribute, value);
        }
    }

    private protected void SetFlag(HtmlAttribute attribute, bool isPresent)
    {
        var value = isPresent
            ? ""
            : null;
        SetOptionalAttribute(attribute, value);
    }

    // A text that is not a URI stays as it is.
    private protected string GetUri(HtmlAttribute attribute)
    {
        return GetAttribute(attribute) is { } text
            ? Document.ResolveUri(text)?.Href ?? text
            : "";
    }

    private protected int GetInteger(HtmlAttribute attribute, int defaultValue)
    {
        return NumberRules.ParseInteger(GetAttribute(attribute)) is { } number and >= int.MinValue and <= int.MaxValue
            ? (int)number
            : defaultValue;
    }

    private protected void SetInteger(HtmlAttribute attribute, int value)
    {
        SetAttribute(attribute, NumberRules.Format(value));
    }

    private protected int GetNonNegativeInteger(HtmlAttribute attribute, int defaultValue)
    {
        return NumberRules.ParseNonNegativeInteger(GetAttribute(attribute)) is { } number and <= int.MaxValue
            ? (int)number
            : defaultValue;
    }

    // As in browsers, a value outside of the range does not cause an error here.
    private protected void SetNonNegativeInteger(HtmlAttribute attribute, int value, int defaultValue)
    {
        var validValue = value < 0
            ? defaultValue
            : value;
        SetInteger(attribute, validValue);
    }

    private protected int GetClampedInteger(HtmlAttribute attribute, int defaultValue, int minimum, int maximum)
    {
        return NumberRules.ParseNonNegativeInteger(GetAttribute(attribute)) is { } number
            ? (int)long.Clamp(number, minimum, maximum)
            : defaultValue;
    }

    private protected int GetPositiveInteger(HtmlAttribute attribute, int defaultValue)
    {
        var number = GetNonNegativeInteger(attribute, defaultValue);
        return number > 0
            ? number
            : defaultValue;
    }

    private protected void SetPositiveInteger(HtmlAttribute attribute, int value, int defaultValue)
    {
        var validValue = value <= 0
            ? defaultValue
            : value;
        SetInteger(attribute, validValue);
    }

    // For the size of a text field, which cannot be zero.
    private protected void SetSize(HtmlAttribute attribute, int value)
    {
        if (value <= 0)
        {
            throw new DomException(DomErrorKind.IndexSize, "A size must be positive.");
        }

        SetInteger(attribute, value);
    }

    // For the attributes that limit the length of a text.
    private protected void SetLength(HtmlAttribute attribute, int value)
    {
        if (value < 0)
        {
            throw new DomException(DomErrorKind.IndexSize, "A length must not be negative.");
        }

        SetInteger(attribute, value);
    }

    private protected double GetNumber(HtmlAttribute attribute, double defaultValue)
    {
        return NumberRules.ParseNumber(GetAttribute(attribute)) ?? defaultValue;
    }

    private protected void SetNumber(HtmlAttribute attribute, double value)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "The number must be finite.");
        }

        SetAttribute(attribute, NumberRules.Format(value));
    }

    private protected double GetPositiveNumber(HtmlAttribute attribute, double defaultValue)
    {
        return NumberRules.ParseNumber(GetAttribute(attribute)) is { } number and > 0
            ? number
            : defaultValue;
    }

    // As in browsers, nothing happens if the value is not positive.
    private protected void SetPositiveNumber(HtmlAttribute attribute, double value)
    {
        if (value is not <= 0)
        {
            SetNumber(attribute, value);
        }
    }

    private protected Element? GetReference(HtmlAttribute attribute)
    {
        if (_extras?.References?.GetReferencedElements(this, attribute) is { IsDefault: false } targets)
        {
            return targets.IsEmpty
                ? null
                : targets[0];
        }

        return GetAttribute(attribute) is { } id
            ? FindReferencedElement(id)
            : null;
    }

    private protected void SetReference(HtmlAttribute attribute, Element? target)
    {
        if (target is null)
        {
            RemoveAttribute(attribute);
            return;
        }

        SetReferenceTargets(attribute, [target]);
    }

    private protected ImmutableArray<Element>? GetReferences(HtmlAttribute attribute)
    {
        if (_extras?.References?.GetReferencedElements(this, attribute) is { IsDefault: false } targets)
        {
            return targets;
        }

        if (GetAttribute(attribute) is not { } ids)
        {
            return null;
        }

        var elements = ImmutableArray.CreateBuilder<Element>();
        foreach (var range in ids.AsSpan().SplitAny(AsciiWhiteSpace.Characters))
        {
            if (FindReferencedElement(ids[range]) is { } element)
            {
                elements.Add(element);
            }
        }

        return elements.DrainToImmutable();
    }

    private protected void SetReferences(HtmlAttribute attribute, ImmutableArray<Element>? targets)
    {
        if (targets is not { } elements)
        {
            RemoveAttribute(attribute);
            return;
        }

        SetReferenceTargets(attribute, elements.AsSpan());
    }

    // The attribute itself is empty then. Its next change ends the connection.
    private void SetReferenceTargets(HtmlAttribute attribute, ReadOnlySpan<Element> targets)
    {
        SetAttribute(attribute, "");
        _extras ??= new ElementExtras();
        _extras.References ??= new ElementReferences();
        _extras.References.Set(attribute, targets);
    }

    // Finds an element with this ID in the same tree. An element of a shadow tree does not see
    // those outside of it.
    internal Element? FindReferencedElement(string id)
    {
        if (id is "" || GetRoot() is not ContainerNode root)
        {
            return null;
        }

        // Outside of a document, the root can be an element itself.
        return root is Element element && element.Attributes.Id == id
            ? element
            : root.FindById(id);
    }
}
