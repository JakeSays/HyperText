using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Std.Html.Css;
using Std.Html.Css.Rules;
using Std.Html.Css.Values;

namespace Std.Html.Style.Rules;

// The rules of a document that do not apply to elements directly, such as fonts and the types of custom properties.
internal sealed class StyleDefinitions
{
    public static readonly StyleDefinitions Empty = new([], [], [], [], []);

    private readonly Dictionary<string, CssPropertyRule> _properties = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CssDescriptorRule> _counterStyles = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CssKeyframesRule> _animations = new(StringComparer.Ordinal);

    public ImmutableArray<CssDescriptorRule> Fonts { get; }

    public ImmutableArray<CssPageRule> Pages { get; }

    // The rules are in the order of their priority. The last one with a name wins.
    public StyleDefinitions(
        List<CssPropertyRule> properties,
        List<CssDescriptorRule> counterStyles,
        List<CssKeyframesRule> animations,
        List<CssDescriptorRule> fonts,
        List<CssPageRule> pages)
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
            _animations[rule.Name] = rule;
        }

        Fonts = [.. fonts];
        Pages = [.. pages];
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

    // A counter style needs enough symbols for its system. If it extends another one, it must not have any.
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
