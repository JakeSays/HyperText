using System.Collections.Generic;
using System.Linq;
using HyperText.Css.ObjectModel;
using HyperText.Css.Properties;
using HyperText.Css.Rules;
using HyperText.Css.Values;

namespace HyperText.Css.Changes;

// The values of the declarations in a block. If there are several for a property, the one with the
// most weight counts.
internal sealed class DeclaredValues : CssShorthandSource
{
    private readonly List<CssDeclarationSource> _sources;

    public override bool OmitsInitialValues => true;

    public DeclaredValues(List<CssDeclarationSource> sources)
    {
        _sources = sources;
    }

    // The value of a property, a shorthand, a variable or a descriptor. The result is null if the
    // block does not define it, or if the values of its parts do not fit into a shorthand.
    public string? FindText(string name)
    {
        if (FindDescriptor(name) is { } descriptor)
        {
            return descriptor.DescriptorValue!.ToString();
        }

        if (CssIdentifierRules.IsCustomProperty(name))
        {
            return FindDeclaration(CssPropertyId.Custom, name)?.Value.ToString();
        }

        return CssDeclarationParser.FindProperty(name) is { } property
            ? FindText(property)
            : null;
    }

    public string? FindText(CssPropertyId property)
    {
        if (property is CssPropertyId.All)
        {
            return FindCommonText();
        }

        if (!CssProperties.IsShorthand(property))
        {
            // A part of a shorthand with "var()" and a font of the system do not have a text of
            // their own.
            return FindDeclaration(property) is { } declaration && !IsPartOfWhole(declaration)
                ? declaration.Value.ToString()
                : null;
        }

        return FindParts(property) is { } parts
            ? FindShorthandText(property, parts)
            : null;
    }

    // Whether the value of a property has the word "!important". For a shorthand, all of its parts
    // must have it.
    public bool IsImportant(string name)
    {
        if (CssIdentifierRules.IsCustomProperty(name))
        {
            return FindDeclaration(CssPropertyId.Custom, name) is { IsImportant: true };
        }

        if (CssDeclarationParser.FindProperty(name) is not { } property)
        {
            return false;
        }

        return property is not CssPropertyId.All && CssProperties.IsShorthand(property)
            ? FindParts(property) is [{ IsImportant: true }, ..]
            : FindDeclaration(property) is { IsImportant: true };
    }

    public override CssValue GetValue(CssPropertyId property)
    {
        return FindDeclaration(property)?.Value ?? CssInitialValues.GetValue(property);
    }

    public override CssValue GetOriginalValue(CssPropertyId property)
    {
        return GetValue(property);
    }

    public override CssValue GetInitialValue(CssPropertyId property)
    {
        return CssInitialValues.GetValue(property);
    }

    // Describes a single declaration of the text.
    public static Declaration Describe(string text, CssDeclarationSource source)
    {
        var value = new DeclaredValues([source]).FindText(source.Name) ?? TextScanner.GetValueText(text, source.Range, source.IsImportant);
        return new Declaration(source.Name, value, source.IsImportant);
    }

    private string? FindShorthandText(CssPropertyId shorthand, List<CssDeclaration> parts)
    {
        // A function such as "var()" applies to the whole shorthand.
        if (parts[0].Value is CssPendingValue pendingValue)
        {
            return pendingValue.Shorthand == shorthand && parts.TrueForAll(part => ReferenceEquals(part.Value, pendingValue))
                ? pendingValue.Value.ToString()
                : null;
        }

        if (parts[0].Value is CssSystemFontValue { Font: var font })
        {
            var isWholeFont = shorthand is CssPropertyId.Font && parts.TrueForAll(part => part.Value is CssSystemFontValue { Font: var other } && other == font);
            return isWholeFont
                ? CssValueKeywords.GetText(font)
                : null;
        }

        // The words that every property has cannot be a part of a shorthand.
        if (parts.Exists(static part => IsUniversal(part.Value)))
        {
            var text = parts[0].Value.ToString();
            return parts.TrueForAll(part => IsUniversal(part.Value) && part.Value.ToString() == text)
                ? text
                : null;
        }

        // The result of a function is only known for a certain element, so it could be something
        // that is not possible in the shorthand.
        return parts.Exists(static part => IsPartOfWhole(part) || part.Value is CssUnparsedValue)
            ? null
            : new CssShorthandBuilder(this).Build(shorthand)?.ToString();
    }

    // The value of "all" if every property has it.
    private string? FindCommonText()
    {
        if (FindDeclaration(CssPropertyId.All) is not { } common)
        {
            return null;
        }

        var text = common.Value.ToString();
        var hasOtherValue = _sources.Exists(source => source.Properties.Any(declaration => PropertySet.IsInAll(declaration.Property)
            && FindDeclaration(declaration.Property) is { } used
            && (used.IsImportant != common.IsImportant || used.Value.ToString() != text)));
        return hasOtherValue
            ? null
            : text;
    }

    private CssDeclarationSource? FindDescriptor(string name)
    {
        for (var i = _sources.Count; i >= 1; i--)
        {
            if (_sources[i - 1].DescriptorValue is not null && PropertySet.HasSameName(_sources[i - 1].Name, name))
            {
                return _sources[i - 1];
            }
        }

        return null;
    }

    private CssDeclaration? FindDeclaration(CssPropertyId property, string? customName = null)
    {
        CssDeclaration? result = null;
        foreach (var source in _sources)
        {
            foreach (var declaration in source.Properties)
            {
                var isSame = (declaration.Property == property && declaration.CustomName == customName)
                    || (declaration.Property is CssPropertyId.All && PropertySet.IsInAll(property));
                if (isSame && (declaration.IsImportant || result is not { IsImportant: true }))
                {
                    result = declaration;
                }
            }
        }

        return result;
    }

    // The declarations for all parts of a shorthand, or null if one is missing or if only some of
    // them are important
    private List<CssDeclaration>? FindParts(CssPropertyId shorthand)
    {
        var properties = CssProperties.GetLonghands(shorthand);
        var parts = new List<CssDeclaration>(properties.Length);
        foreach (var property in properties)
        {
            if (FindDeclaration(property) is not { } part || (parts.Count > 0 && part.IsImportant != parts[0].IsImportant))
            {
                return null;
            }

            parts.Add(part);
        }

        return parts;
    }

    // Whether only a shorthand has a text for the value.
    private static bool IsPartOfWhole(CssDeclaration declaration)
    {
        return declaration.Value is CssPendingValue or CssSystemFontValue
            || declaration is { Property: CssPropertyId.All, Value: CssUnparsedValue };
    }

    private static bool IsUniversal(CssValue value)
    {
        return value is CssKeywordValue && CssIdentifierRules.IsUniversalKeyword(value.ToString());
    }
}
