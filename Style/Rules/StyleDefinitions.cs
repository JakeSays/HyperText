using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Rules;
using HyperText.Css.Values;

namespace HyperText.Style.Rules;

// The rules of a document that do not apply to elements directly, such as fonts and the types of
// custom properties.
internal sealed class StyleDefinitions
{
    public static readonly StyleDefinitions Empty = new([], [], [], [], [], [], [], [], []);

    private readonly Dictionary<string, CssPropertyRule> _properties = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CssDescriptorRule> _counterStyles = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CssKeyframesRule> _animations = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CssFunctionRule> _functions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CssPositionTryRule> _positions = new(StringComparer.Ordinal);

    // The rules "@font-face" and "@font-palette-values". If several of them fit, the last one wins.
    public ImmutableArray<CssDescriptorRule> Fonts { get; }

    public ImmutableArray<CssDescriptorRule> FontPalettes { get; }

    // The names for font features. Later rules replace the names of earlier ones.
    public ImmutableArray<CssFontFeatureValuesRule> FontFeatures { get; }

    // The rules for printed pages, in the order of the style sheets
    public ImmutableArray<PageRule> Pages { get; }

    // The rules are in the order of their priority. The last one with a name wins.
    public StyleDefinitions(
        List<CssPropertyRule> properties,
        List<CssDescriptorRule> counterStyles,
        List<CssKeyframesRule> animations,
        List<CssFunctionRule> functions,
        List<CssPositionTryRule> positions,
        List<CssDescriptorRule> fonts,
        List<CssDescriptorRule> fontPalettes,
        List<CssFontFeatureValuesRule> fontFeatures,
        List<PageRule> pages)
    {
        foreach (var rule in properties)
        {
            _properties[rule.Name] = rule;
        }

        foreach (var rule in counterStyles)
        {
            if (HasValidSymbols(rule))
            {
                _counterStyles[rule.Name] = rule;
            }
        }

        foreach (var rule in animations)
        {
            // A rule with the old name never replaces one with the usual name, even if it is a
            // later one.
            var isReplaced = rule.HasOldName && _animations.TryGetValue(rule.Name, out var otherRule) && !otherRule.HasOldName;
            if (!isReplaced)
            {
                _animations[rule.Name] = rule;
            }
        }

        foreach (var rule in functions)
        {
            _functions[rule.Name] = rule;
        }

        foreach (var rule in positions)
        {
            _positions[rule.Name] = rule;
        }

        Fonts = [.. fonts];
        FontPalettes = [.. fontPalettes];
        FontFeatures = [.. fontFeatures];
        Pages = [.. pages];
    }

    // The rules of a document are stronger than those of the user with the same name.
    private StyleDefinitions(StyleDefinitions user, StyleDefinitions document)
    {
        foreach (var definitions in (ReadOnlySpan<StyleDefinitions>)[user, document])
        {
            foreach (var (name, rule) in definitions._properties)
            {
                _properties[name] = rule;
            }

            foreach (var (name, rule) in definitions._counterStyles)
            {
                _counterStyles[name] = rule;
            }

            foreach (var (name, rule) in definitions._animations)
            {
                _animations[name] = rule;
            }

            foreach (var (name, rule) in definitions._functions)
            {
                _functions[name] = rule;
            }

            foreach (var (name, rule) in definitions._positions)
            {
                _positions[name] = rule;
            }
        }

        Fonts = user.Fonts.AddRange(document.Fonts);
        FontPalettes = user.FontPalettes.AddRange(document.FontPalettes);
        FontFeatures = user.FontFeatures.AddRange(document.FontFeatures);
        Pages = document.Pages;
    }

    // Adds the rules from the style sheet of the user, except those for printed pages.
    public StyleDefinitions AddUserRules(StyleDefinitions user)
    {
        var isEmpty = user._properties.Count + user._counterStyles.Count + user._animations.Count + user._functions.Count + user._positions.Count == 0
            && user.Fonts.IsEmpty
            && user.FontPalettes.IsEmpty
            && user.FontFeatures.IsEmpty;
        return isEmpty
            ? this
            : new StyleDefinitions(user, this);
    }

    // The name starts with "--".
    public CssPropertyRule? FindProperty(string name)
    {
        return _properties.GetValueOrDefault(name);
    }

    public CssDescriptorRule? FindCounterStyle(string name)
    {
        return _counterStyles.GetValueOrDefault(name);
    }

    public CssKeyframesRule? FindAnimation(string name)
    {
        return _animations.GetValueOrDefault(name);
    }

    // The name starts with "--".
    public CssFunctionRule? FindFunction(string name)
    {
        return _functions.GetValueOrDefault(name);
    }

    // Finds an "@position-try" rule. The name starts with "--".
    public CssPositionTryRule? FindPosition(string name)
    {
        return _positions.GetValueOrDefault(name);
    }

    // A counter style needs enough symbols for its system. If it extends another one, it must not
    // have any.
    private static bool HasValidSymbols(CssDescriptorRule rule)
    {
        const int MinimumDigitCount = 2;
        var symbolCount = rule.Find(CssDescriptor.Symbols) is CssListValue symbols
            ? symbols.Values.Length
            : 0;
        return rule.Find(CssDescriptor.System) switch
        {
            CssPairValue { First: CssKeywordValue { Keyword: CssValueKeyword.Extends } } =>
                symbolCount == 0 && rule.Find(CssDescriptor.AdditiveSymbols) is null,
            CssKeywordValue { Keyword: CssValueKeyword.Additive } => rule.Find(CssDescriptor.AdditiveSymbols) is not null,
            CssKeywordValue { Keyword: CssValueKeyword.Alphabetic or CssValueKeyword.Numeric } => symbolCount >= MinimumDigitCount,
            _ => symbolCount > 0,
        };
    }
}
