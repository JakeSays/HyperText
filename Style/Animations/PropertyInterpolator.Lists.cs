using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style.Animations;

// Properties whose value is a list
internal sealed partial class PropertyInterpolator
{
    private static CssListValue? ToList(CssListSeparator separator, ImmutableArray<CssValue>? values)
    {
        return values is { } items
            ? new CssListValue(separator, items)
            : null;
    }

    private static CssValue Append(CssValue first, CssValue second, CssListSeparator separator)
    {
        var values = TransformFunctions.FindItems(first).AddRange(TransformFunctions.FindItems(second));
        return values.IsEmpty
            ? None
            : new CssListValue(separator, values);
    }

    // Whether the list of filters does not refer to one in SVG.
    private static bool HasOnlyFunctions(CssValue filters)
    {
        foreach (var filter in TransformFunctions.FindItems(filters))
        {
            if (filter is not CssFunctionValue)
            {
                return false;
            }
        }

        return true;
    }

    // A list with commas contains a value for each image of a background.
    private static ImmutableArray<CssValue> FindLayers(CssValue value)
    {
        return value is CssListValue { Separator: CssListSeparator.Comma } list
            ? list.Values
            : [value];
    }

    private static ImmutableArray<CssValue> Repeat(ImmutableArray<CssValue> values, int length)
    {
        var output = ImmutableArray.CreateBuilder<CssValue>(length);
        while (output.Count < length)
        {
            output.AddRange(values);
        }

        return output.MoveToImmutable();
    }

    private static int FindLeastCommonMultiple(int first, int second)
    {
        var larger = first;
        var smaller = second;
        while (smaller != 0)
        {
            (larger, smaller) = (smaller, larger % smaller);
        }

        return larger == 0
            ? 0
            : (int)long.Min((long)first * second / larger, int.MaxValue);
    }

    // Lists repeat until both have the same length.
    private CssListValue? MixRepeatedLists(CssValue first, CssValue second, ValueMixer mixer)
    {
        return IsNone(first) || IsNone(second)
            ? null
            : ToList(CssListSeparator.Comma, MixRepeatedItems(FindLayers(first), FindLayers(second), mixer));
    }

    private ImmutableArray<CssValue>? MixRepeatedItems(ImmutableArray<CssValue> first, ImmutableArray<CssValue> second, ValueMixer mixer)
    {
        var length = FindLeastCommonMultiple(first.Length, second.Length);
        return length == 0 || length > _maximumLength
            ? null
            : mixer.MixAll(Repeat(first, length), Repeat(second, length));
    }

    // The lines between columns or rows. A part of the list can repeat as often as there is space
    // for it, and both lists need it in the same place then.
    private CssListValue? MixGapLists(CssValue first, CssValue second, ValueMixer mixer)
    {
        if (ExpandRepetitions(FindLayers(first), out var firstIndex) is not { } firstItems || ExpandRepetitions(FindLayers(second), out var secondIndex) is not { } secondItems)
        {
            return null;
        }

        if (firstIndex is null && secondIndex is null)
        {
            return ToList(CssListSeparator.Comma, MixRepeatedItems(firstItems, secondItems, mixer));
        }

        if (firstIndex != secondIndex || firstItems.Length != secondItems.Length)
        {
            return null;
        }

        var output = ImmutableArray.CreateBuilder<CssValue>(firstItems.Length);
        for (var i = 0; i < firstItems.Length; i++)
        {
            if (MixGapItems(firstItems[i], secondItems[i], mixer) is not { } item)
            {
                return null;
            }

            output.Add(item);
        }

        return new CssListValue(CssListSeparator.Comma, output.MoveToImmutable());
    }

    private CssValue? MixGapItems(CssValue first, CssValue second, ValueMixer mixer)
    {
        if (first is not CssFunctionValue { Arguments: [var count, var firstPart] } || second is not CssFunctionValue { Arguments: [_, var secondPart] })
        {
            return mixer.Mix(first, second);
        }

        return MixRepeatedLists(firstPart, secondPart, mixer) is { } part
            ? new CssFunctionValue(CssValueKeyword.Repeat, [count, part])
            : null;
    }

    // Replaces "repeat(2, red, blue)" by its content. The index is that of a part with "auto"
    // instead of a number. The result is null if it would be too long.
    private ImmutableArray<CssValue>? ExpandRepetitions(ImmutableArray<CssValue> values, out int? automaticIndex)
    {
        automaticIndex = null;
        var output = ImmutableArray.CreateBuilder<CssValue>(values.Length);
        foreach (var value in values)
        {
            switch (value)
            {
                case CssFunctionValue { Name: CssValueKeyword.Repeat, Arguments: [CssNumericValue count, CssListValue part] }:
                    if (output.Count + (count.Number * part.Values.Length) > _maximumLength)
                    {
                        return null;
                    }

                    for (var i = 0; i < count.Number; i++)
                    {
                        output.AddRange(part.Values);
                    }

                    break;
                case CssFunctionValue { Name: CssValueKeyword.Repeat }:
                    automaticIndex = output.Count;
                    output.Add(value);
                    break;
                default:
                    output.Add(value);
                    break;
            }
        }

        return output.DrainToImmutable();
    }

    // The rows or columns of a grid. Each of them changes for itself, and one whose kind is another
    // one jumps in the middle. The names of the lines are those of the nearer value.
    private static CssListValue? MixTrackLists(CssValue first, CssValue second, ValueMixer mixer)
    {
        if (first is not CssListValue firstList || second is not CssListValue secondList)
        {
            return null;
        }

        var firstTracks = RemoveLineNames(firstList.Values);
        var secondTracks = RemoveLineNames(secondList.Values);
        if (firstTracks.Length != secondTracks.Length)
        {
            return null;
        }

        var tracks = ImmutableArray.CreateBuilder<CssValue>(firstTracks.Length);
        for (var i = 0; i < firstTracks.Length; i++)
        {
            if (MixTracks(firstTracks[i], secondTracks[i], mixer) is not { } track)
            {
                return null;
            }

            tracks.Add(track);
        }

        var nearerList = mixer.IsSum || mixer.Progress >= Middle
            ? secondList
            : firstList;
        var output = ImmutableArray.CreateBuilder<CssValue>();
        var index = 0;
        foreach (var value in nearerList.Values)
        {
            if (value is CssLineNamesValue)
            {
                output.Add(value);
            }
            else
            {
                output.Add(tracks[index]);
                index++;
            }
        }

        return new CssListValue(CssListSeparator.Space, output.DrainToImmutable());
    }

    private static ImmutableArray<CssValue> RemoveLineNames(ImmutableArray<CssValue> values)
    {
        return values.RemoveAll(static value => value is CssLineNamesValue);
    }

    // The result is null if the whole lists do not fit together.
    private static CssValue? MixTracks(CssValue first, CssValue second, ValueMixer mixer)
    {
        var firstRepeat = first as CssFunctionValue;
        var secondRepeat = second as CssFunctionValue;
        firstRepeat = firstRepeat?.Name is CssValueKeyword.Repeat
            ? firstRepeat
            : null;
        secondRepeat = secondRepeat?.Name is CssValueKeyword.Repeat
            ? secondRepeat
            : null;
        if (firstRepeat is null && secondRepeat is null)
        {
            return IsSubgrid(first) || IsSubgrid(second)
                ? null
                : MixTrackSizes(first, second, mixer);
        }

        // The number of repetitions has to be known, and the same.
        return firstRepeat is { Arguments: [CssNumericValue firstCount, var firstPart] }
            && secondRepeat is { Arguments: [CssNumericValue secondCount, var secondPart] }
            && firstCount.Number == secondCount.Number
            && MixTrackLists(firstPart, secondPart, mixer) is { } part
                ? new CssFunctionValue(CssValueKeyword.Repeat, [firstCount, part])
                : null;

        static bool IsSubgrid(CssValue value)
        {
            return value is CssKeywordValue { Keyword: CssValueKeyword.Subgrid };
        }
    }

    private static CssValue MixTrackSizes(CssValue first, CssValue second, ValueMixer mixer)
    {
        if (mixer.Mix(first, second) is { } size)
        {
            return size;
        }

        // The smallest and the largest size of a track are independent of each other.
        if (first is CssFunctionValue { Name: CssValueKeyword.Minmax } firstRange && second is CssFunctionValue { Name: CssValueKeyword.Minmax } secondRange)
        {
            var minimum = MixTrackSizes(firstRange.Arguments[0], secondRange.Arguments[0], mixer);
            var maximum = MixTrackSizes(firstRange.Arguments[1], secondRange.Arguments[1], mixer);
            return new CssFunctionValue(CssValueKeyword.Minmax, [minimum, maximum], firstRange.Separator);
        }

        return mixer.IsSum || mixer.Progress >= Middle
            ? second
            : first;
    }

    // A missing shadow counts as a transparent one with the size zero.
    private static CssValue? MixShadows(CssValue first, CssValue second, ValueMixer mixer)
    {
        var firstShadows = TransformFunctions.FindItems(first);
        var secondShadows = TransformFunctions.FindItems(second);
        var length = int.Max(firstShadows.Length, secondShadows.Length);
        if (length == 0)
        {
            return first;
        }

        var output = ImmutableArray.CreateBuilder<CssValue>(length);
        for (var i = 0; i < length; i++)
        {
            var firstShadow = i < firstShadows.Length
                ? firstShadows[i]
                : CreateEmptyShadow(secondShadows[i]);
            var secondShadow = i < secondShadows.Length
                ? secondShadows[i]
                : CreateEmptyShadow(firstShadows[i]);
            if (mixer.Mix(firstShadow, secondShadow) is not { } shadow)
            {
                return null;
            }

            output.Add(shadow);
        }

        return new CssListValue(CssListSeparator.Comma, output.MoveToImmutable());
    }

    private static CssShadowValue CreateEmptyShadow(CssValue otherShadow)
    {
        var other = otherShadow as CssShadowValue;
        var transparent = new CssColorValue(CssColor.CreateFromBytes(0));
        return new CssShadowValue(transparent, ZeroLength, ZeroLength, ZeroLength, null, other?.IsInset is true, other?.IsBoxShadow is true);
    }

    private CssValue? MixImages(CssValue first, CssValue second, double progress)
    {
        if (_property is not CssPropertyId.BackgroundImage)
        {
            return MixSingleImages(first, second, progress);
        }

        var firstImages = FindLayers(first);
        var secondImages = FindLayers(second);
        var length = FindLeastCommonMultiple(firstImages.Length, secondImages.Length);
        if (length == 0 || length > _maximumLength)
        {
            return null;
        }

        var output = ImmutableArray.CreateBuilder<CssValue>(length);
        for (var i = 0; i < length; i++)
        {
            if (MixSingleImages(firstImages[i % firstImages.Length], secondImages[i % secondImages.Length], progress) is not { } image)
            {
                return null;
            }

            output.Add(image);
        }

        return new CssListValue(CssListSeparator.Comma, output.MoveToImmutable());
    }
}
