using System.Collections.Generic;
using System.Collections.Immutable;
using HarfBuzzSharp;
using HyperText.Css;

namespace HyperText.Fonts;

// The features of a font for horizontal and for vertical lines. Some of them have two names in font
// files.
internal sealed class FeatureSet
{
    private readonly Feature[] _horizontal;
    private readonly Feature[] _vertical;
    private readonly Dictionary<(CssValueKeyword Capitals, bool IsHorizontal), Feature[]> _capitalFeatures = [];

    public FeatureSet(Feature[] horizontal, Feature[] vertical)
    {
        _horizontal = horizontal;
        _vertical = vertical;
    }

    // The second argument is the value of the property "font-variant-caps". Its features have the
    // lowest priority.
    public Feature[] GetFeatures(TextOrientation orientation, CssValueKeyword capitals)
    {
        var isHorizontal = orientation is TextOrientation.Horizontal;
        var features = isHorizontal
            ? _horizontal
            : _vertical;
        if (capitals is CssValueKeyword.Normal)
        {
            return features;
        }

        if (!_capitalFeatures.TryGetValue((capitals, isHorizontal), out var allFeatures))
        {
            allFeatures = [.. FontFeatures.CreateCapitals(capitals), .. features];
            _capitalFeatures.Add((capitals, isHorizontal), allFeatures);
        }

        return allFeatures;
    }

    // Adds the features that belong to the font itself, which have a lower priority.
    public FeatureSet WithFontFeatures(ImmutableArray<Feature> features)
    {
        return features.IsEmpty
            ? this
            : new FeatureSet([.. features, .. _horizontal], [.. features, .. _vertical]);
    }
}
