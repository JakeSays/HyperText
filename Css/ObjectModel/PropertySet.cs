using System;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Css.Properties;
using HyperText.Css.Rules;
using HyperText.Css.Values;

namespace HyperText.Css.ObjectModel;

// Everything that a name in a declaration stands for: one property, all parts of a shorthand, a
// variable or a descriptor
internal sealed class PropertySet
{
    // All places that the start and the end of lines and blocks can have
    private static readonly CssWritingDirection[] WritingDirections =
    [
        new(CssValueKeyword.HorizontalTb, false),
        new(CssValueKeyword.HorizontalTb, true),
        new(CssValueKeyword.VerticalRl, false),
        new(CssValueKeyword.VerticalRl, true),
        new(CssValueKeyword.VerticalLr, false),
        new(CssValueKeyword.VerticalLr, true),
    ];

    // The name of a variable or of a descriptor, or null for properties
    private readonly string? _name;

    // The property "all" stands for nearly all others.
    private readonly ImmutableArray<CssPropertyId> _properties;

    private PropertySet(string? name, ImmutableArray<CssPropertyId> properties)
    {
        _name = name;
        _properties = properties;
    }

    // The result is null for a property that does not exist.
    public static PropertySet? Find(string name, CssRuleKind block)
    {
        if (CssRuleKinds.HasDescriptors(block) || CssIdentifierRules.IsCustomProperty(name))
        {
            return new PropertySet(name, []);
        }

        if (CssDeclarationParser.FindProperty(name) is not { } property)
        {
            return null;
        }

        return property is not CssPropertyId.All && CssProperties.IsShorthand(property)
            ? new PropertySet(null, CssProperties.GetLonghands(property))
            : new PropertySet(null, [property]);
    }

    // The case only matters for variables.
    public static bool HasSameName(string first, string second)
    {
        return CssIdentifierRules.IsCustomProperty(first)
            ? first == second
            : first.Equals(second, StringComparison.OrdinalIgnoreCase);
    }

    // Whether the property "all" also sets this one.
    public static bool IsInAll(CssPropertyId property)
    {
        return property is not (CssPropertyId.Custom or CssPropertyId.Direction or CssPropertyId.UnicodeBidi);
    }

    public bool Contains(CssDeclaration declaration)
    {
        if (_name is not null)
        {
            return _name == declaration.CustomName;
        }

        return _properties is [CssPropertyId.All]
            ? IsInAll(declaration.Property)
            : _properties.Contains(declaration.Property);
    }

    // Whether the declaration does not define anything else.
    public bool ContainsAll(CssDeclarationSource source)
    {
        return source.DescriptorValue is null
            ? source.Properties.All(Contains)
            : _name is not null && HasSameName(source.Name, _name);
    }

    public bool ContainsAny(CssDeclarationSource source)
    {
        if (source.DescriptorValue is not null)
        {
            return ContainsAll(source);
        }

        return source.Properties.Any(Contains) || (source.Properties is [{ Property: CssPropertyId.All }] && _properties.Any(IsInAll));
    }

    // Whether the order of the declarations matters although they are for different properties:
    // "margin-inline-start" can be the same as "margin-left".
    public bool DependsOnOrder(CssDeclarationSource source)
    {
        return source.Properties.Any(declaration => _properties.Any(property => CanBeSame(property, declaration.Property)));
    }

    private static bool CanBeSame(CssPropertyId first, CssPropertyId second)
    {
        return CssLogicalProperties.FindSide(first) is { } firstSide
            && CssLogicalProperties.FindSide(second) is { } secondSide
            && firstSide != secondSide
            && Array.Exists(WritingDirections, direction => direction.Resolve(firstSide) == direction.Resolve(secondSide))
            && CssLogicalProperties.GetProperty(first, secondSide) == second;
    }
}
