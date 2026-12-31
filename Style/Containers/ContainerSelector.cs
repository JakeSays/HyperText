// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Css.Conditions;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Svg;
using HyperText.Style.Environment;

namespace HyperText.Style.Containers;

// Selects the element that a condition of "@container" relates to: the closest one with the right
// name and the right type
internal sealed class ContainerSelector
{
    private readonly string? _name;
    private readonly ContainerFeatures _features;

    // The condition, or null if the name alone is enough.
    public CssCondition? Condition { get; }

    // Whether any element can be the container.
    public bool SelectsAny => (_features & ContainerFeatures.Unknown) == 0 && (_name is not null || _features is not ContainerFeatures.None);

    public ContainerSelector(string? name, CssCondition? condition)
    {
        _name = name;
        Condition = condition;
        _features = condition is null
            ? ContainerFeatures.None
            : FindFeatures(condition);
    }

    public static ContainerTypes FindTypes(ComputedStyle style)
    {
        return FindTypes(style.Rare.ContainerType);
    }

    // The same for conditions and units. The sizes of shapes do not count, only that of a whole
    // drawing.
    public static ContainerTypes FindTypes(Element element, ComputedStyle style)
    {
        const ContainerTypes Sizes = ContainerTypes.InlineSize | ContainerTypes.BlockSize;
        var types = FindTypes(style);
        return element is SvgElement && !StyleAdjuster.IsOutermostSvg(element)
            ? types & ~Sizes
            : types;
    }

    public bool Matches(Element element, ComputedStyle style)
    {
        var types = FindRequiredTypes(style.Direction.IsHorizontal);
        return (types is ContainerTypes.None || (FindTypes(element, style) & types) == types)
            && (_name is null || HasName(style.Rare.ContainerName, _name));
    }

    private static ContainerFeatures FindFeatures(CssCondition condition)
    {
        var features = ContainerFeatures.None;

        // The result of each test is unknown here, so the evaluation visits all of them.
        ConditionEvaluator.Evaluate(
            condition,
            test =>
            {
                features |= FindFeature(test);
                return null;
            });
        return features;
    }

    private static ContainerFeatures FindFeature(CssCondition test)
    {
        return test switch
        {
            CssStyleTest or CssStyleRangeTest => ContainerFeatures.Style,
            CssFeatureTest feature => FindFeature(feature.Definition.Feature),
            _ => ContainerFeatures.Unknown,
        };
    }

    private static ContainerFeatures FindFeature(CssMediaFeature feature)
    {
        switch (feature)
        {
            case CssMediaFeature.Width:
                return ContainerFeatures.Width;
            case CssMediaFeature.Height:
                return ContainerFeatures.Height;
            case CssMediaFeature.InlineSize:
                return ContainerFeatures.InlineSize;
            case CssMediaFeature.BlockSize:
                return ContainerFeatures.BlockSize;
            case CssMediaFeature.AspectRatio:
            case CssMediaFeature.Orientation:
                return ContainerFeatures.Width | ContainerFeatures.Height;
            case CssMediaFeature.Stuck:
            case CssMediaFeature.Snapped:
            case CssMediaFeature.Scrollable:
            case CssMediaFeature.Scrolled:
                return ContainerFeatures.ScrollState;
            case CssMediaFeature.Fallback:
                return ContainerFeatures.Anchored;
            default:
                throw new ArgumentOutOfRangeException(nameof(feature), feature, "The feature is not one of a container.");
        }
    }

    private ContainerTypes FindRequiredTypes(bool isHorizontal)
    {
        var inlineFeature = isHorizontal
            ? ContainerFeatures.Width
            : ContainerFeatures.Height;
        var blockFeature = isHorizontal
            ? ContainerFeatures.Height
            : ContainerFeatures.Width;
        var types = ContainerTypes.None;
        if ((_features & (inlineFeature | ContainerFeatures.InlineSize)) != 0)
        {
            types |= ContainerTypes.InlineSize;
        }

        if ((_features & (blockFeature | ContainerFeatures.BlockSize)) != 0)
        {
            types |= ContainerTypes.BlockSize;
        }

        if ((_features & ContainerFeatures.ScrollState) != 0)
        {
            types |= ContainerTypes.ScrollState;
        }

        if ((_features & ContainerFeatures.Anchored) != 0)
        {
            types |= ContainerTypes.Anchored;
        }

        return types;
    }

    private static ContainerTypes FindTypes(CssValue value)
    {
        if (value is CssListValue list)
        {
            var types = ContainerTypes.None;
            foreach (var item in list.Values)
            {
                types |= FindTypes(item);
            }

            return types;
        }

        return (value as CssKeywordValue)?.Keyword switch
        {
            CssValueKeyword.Size => ContainerTypes.InlineSize | ContainerTypes.BlockSize,
            CssValueKeyword.InlineSize => ContainerTypes.InlineSize,
            CssValueKeyword.ScrollState => ContainerTypes.ScrollState,
            CssValueKeyword.Anchored => ContainerTypes.Anchored,
            _ => ContainerTypes.None,
        };
    }

    private static bool HasName(CssValue value, string name)
    {
        if (value is not CssListValue list)
        {
            return value is CssIdentifierValue identifier && identifier.Name == name;
        }

        foreach (var item in list.Values)
        {
            if (HasName(item, name))
            {
                return true;
            }
        }

        return false;
    }
}
