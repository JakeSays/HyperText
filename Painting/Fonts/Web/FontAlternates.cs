// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HarfBuzzSharp;
using HyperText.Css;
using HyperText.Css.Rules;
using HyperText.Css.Values;

namespace HyperText.Painting.Fonts.Web;

// Translates the property "font-variant-alternates" to the features of a font file. The property contains words, and the numbers for them come
// from the rules "@font-feature-values", because each font has other ones.
internal sealed class FontAlternates
{
    public static readonly FontAlternates Empty = new([]);

    private readonly Dictionary<(string Family, string Group, string Name), ImmutableArray<int>> _numbers = [];

    public FontAlternates(ImmutableArray<CssFontFeatureValuesRule> rules)
    {
        foreach (var rule in rules)
        {
            foreach (var family in rule.Families)
            {
                foreach (var name in rule.Names)
                {
                    _numbers[(family.ToUpperInvariant(), name.Group, name.Name)] = name.Numbers;
                }
            }
        }
    }

    public ImmutableArray<Feature> FindFeatures(string family, CssValue alternates)
    {
        var items = alternates is CssListValue list
            ? list.Values
            : ImmutableArray.Create(alternates);
        var features = ImmutableArray.CreateBuilder<Feature>();
        foreach (var item in items)
        {
            if (item is CssKeywordValue { Keyword: CssValueKeyword.HistoricalForms })
            {
                Add(features, "hist", 1);
            }
            else if (item is CssFunctionValue function)
            {
                AddFunction(features, family, function);
            }
        }

        return features.DrainToImmutable();
    }

    private static void Add(ImmutableArray<Feature>.Builder features, string tag, int value)
    {
        features.Add(new Feature(Tag.Parse(tag), (uint)value));
    }

    // Adds a feature with a number in its name, such as "ss05". Larger numbers do not exist.
    private static void AddNumbered(ImmutableArray<Feature>.Builder features, string tag, int number, int value)
    {
        const int MaximumNumber = 99;
        if (number <= MaximumNumber)
        {
            Add(features, FormattableString.Invariant($"{tag}{number:00}"), value);
        }
    }

    private void AddFunction(ImmutableArray<Feature>.Builder features, string family, CssFunctionValue function)
    {
        var group = CssValueKeywords.GetText(function.Name);
        foreach (var argument in function.Arguments)
        {
            var isDefined = _numbers.TryGetValue((family.ToUpperInvariant(), group, ((CssIdentifierValue)argument).Name), out var numbers);
            if (!isDefined || numbers.IsEmpty)
            {
                continue;
            }

            switch (function.Name)
            {
                case CssValueKeyword.Stylistic:
                    Add(features, "salt", numbers[0]);
                    break;
                case CssValueKeyword.Styleset:
                    foreach (var number in numbers)
                    {
                        AddNumbered(features, "ss", number, 1);
                    }

                    break;
                case CssValueKeyword.CharacterVariant:
                    // The second number selects one of several forms.
                    var form = numbers.Length > 1
                        ? numbers[1]
                        : 1;
                    AddNumbered(features, "cv", numbers[0], form);
                    break;
                case CssValueKeyword.Swash:
                    Add(features, "swsh", numbers[0]);
                    Add(features, "cswh", numbers[0]);
                    break;
                case CssValueKeyword.Ornaments:
                    Add(features, "ornm", numbers[0]);
                    break;
                case CssValueKeyword.Annotation:
                    Add(features, "nalt", numbers[0]);
                    break;
                default:
                    throw new InvalidOperationException($"The function '{group}' is not a font feature.");
            }
        }
    }
}
