// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HarfBuzzSharp;
using HyperText.Css;

namespace HyperText.Fonts;

// How a font displays the property "font-variant-caps" for a script. Many fonts lack the glyphs for
// it. The features for a similar value then replace them, or else usual capital letters in a
// smaller size.
internal sealed class SmallCapitals
{
    private readonly CssValueKeyword _value;
    private readonly bool _allowsSynthesis;

    // Whether the font has all features for the value, or those for a similar one.
    private readonly bool _isComplete;
    private readonly bool _isSimilar;

    // Which characters change if the font lacks the features. The second group also contains
    // digits, spaces and signs.
    private readonly bool _changesLowercase;
    private readonly bool _changesOthers;

    // Whether letters with a capital form have to be separate from all other characters.
    public bool SplitsCases => !_isComplete && _allowsSynthesis && _value is not CssValueKeyword.TitlingCaps;

    public SmallCapitals(FontFace face, Script script, CssValueKeyword value, bool allowsSynthesis)
    {
        _value = value;
        _allowsSynthesis = allowsSynthesis;
        switch (value)
        {
            case CssValueKeyword.SmallCaps:
                _isComplete = face.HasFeature(script, "smcp");
                _changesLowercase = true;
                break;
            case CssValueKeyword.AllSmallCaps:
                _isComplete = face.HasFeature(script, "smcp") && face.HasFeature(script, "c2sc");
                _changesLowercase = true;
                _changesOthers = true;
                break;
            case CssValueKeyword.PetiteCaps:
                _isComplete = face.HasFeature(script, "pcap");
                _isSimilar = !_isComplete && face.HasFeature(script, "smcp");
                _changesLowercase = !_isSimilar;
                break;
            case CssValueKeyword.AllPetiteCaps:
                _isComplete = face.HasFeature(script, "pcap") && face.HasFeature(script, "c2pc");
                _isSimilar = !_isComplete && face.HasFeature(script, "smcp") && face.HasFeature(script, "c2sc");
                _changesLowercase = !_isSimilar;
                _changesOthers = !_isSimilar;
                break;
            case CssValueKeyword.Unicase:
                _isComplete = face.HasFeature(script, "unic");
                _isSimilar = !_isComplete && face.HasFeature(script, "smcp");
                _changesOthers = true;
                break;
            case CssValueKeyword.TitlingCaps:
                _isComplete = face.HasFeature(script, "titl");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(value), value, "The value of the property \"font-variant-caps\" is not defined.");
        }
    }

    // Whether the characters need the font in a smaller size.
    public bool IsSmall(bool hasCapital)
    {
        var isChanged = hasCapital
            ? _changesLowercase
            : _changesOthers;
        return SplitsCases && !_isSimilar && isChanged;
    }

    public LetterCase FindCase(bool hasCapital)
    {
        if (!SplitsCases)
        {
            return LetterCase.Unchanged;
        }

        if (hasCapital)
        {
            return _changesLowercase
                ? LetterCase.Upper
                : LetterCase.Unchanged;
        }

        // The small capital forms of a font belong to its lowercase letters.
        return _changesOthers && _isSimilar
            ? LetterCase.Lower
            : LetterCase.Unchanged;
    }

    // The value of the property whose features the characters need
    public CssValueKeyword FindFeatures(bool hasCapital)
    {
        if (_isComplete)
        {
            return _value;
        }

        if (!_isSimilar)
        {
            return CssValueKeyword.Normal;
        }

        return _value switch
        {
            CssValueKeyword.AllPetiteCaps => CssValueKeyword.AllSmallCaps,
            CssValueKeyword.PetiteCaps => CssValueKeyword.SmallCaps,
            CssValueKeyword.Unicase when !hasCapital => CssValueKeyword.SmallCaps,
            CssValueKeyword.Unicase => CssValueKeyword.Normal,
            _ => throw new InvalidOperationException($"The value {_value} does not have a similar one."),
        };
    }
}
