// Copyright 2019 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Runtime.CompilerServices;

namespace HyperText.Css.Math;

// The type of a calculation as CSS Values and Units defines it: each base type has a power, so that
// "1px * 1px / 1px" is a length again. The default value is the type of a number.
//
// A percentage hint is the base type that the percentages of the calculation belong to.
internal readonly struct CssMathType : IEquatable<CssMathType>
{
    private const int BaseTypeCount = (int)BaseType.Percentage + 1;

    private readonly Powers _powers;
    private readonly BaseType? _hint;
    private readonly bool _isInvalid;

    public bool IsValid => !_isInvalid;

    public CssMathCategory Category => FindCategory();

    public bool IsIntermediate => IsValid && Category is CssMathCategory.Intermediate;

    // Whether percentages and other units occur together, as in "100% / 10px". Only the layout
    // knows the result then.
    public bool MixesPercentages => _powers[(int)BaseType.Percentage] != 0 && ((ReadOnlySpan<sbyte>)_powers)[..(int)BaseType.Percentage].ContainsAnyExcept((sbyte)0);

    private CssMathType(Powers powers, BaseType? hint, bool isInvalid = false)
    {
        _powers = powers;
        _hint = hint;
        _isInvalid = isInvalid;
    }

    public static CssMathType CreateInvalid()
    {
        return new CssMathType(default, null, true);
    }

    public static CssMathType Create(CssMathCategory category)
    {
        if (category is CssMathCategory.Number)
        {
            return default;
        }

        Powers powers = default;
        powers[(int)GetBaseType(category)] = 1;
        BaseType? hint = category switch
        {
            CssMathCategory.LengthPercentage => BaseType.Length,
            CssMathCategory.AnglePercentage => BaseType.Angle,
            CssMathCategory.Number
                or CssMathCategory.Length
                or CssMathCategory.Percentage
                or CssMathCategory.Angle
                or CssMathCategory.Time
                or CssMathCategory.Frequency
                or CssMathCategory.Resolution
                or CssMathCategory.Intermediate
                or CssMathCategory.Identifier
                or CssMathCategory.Other => null,
            _ => throw new ArgumentOutOfRangeException(nameof(category), category, "The category is not defined."),
        };
        return new CssMathType(powers, hint);
    }

    // The type of a function that returns a number, such as "sign()", with arguments of the other
    // type.
    public CssMathType WithArgumentHint(CssMathType arguments)
    {
        return arguments.IsValid
            ? new CssMathType(_powers, arguments.GuessHint())
            : this;
    }

    public CssMathType Add(CssMathType other)
    {
        if (!ShareHint(this, other, out var first, out var second))
        {
            return CreateInvalid();
        }

        if (first.HasSamePowers(second))
        {
            return first;
        }

        // If the hint is missing, "10% + 1px" is a length. Any base type can be the one that makes
        // both types equal.
        var hasPercentage = first._powers[(int)BaseType.Percentage] != 0 || second._powers[(int)BaseType.Percentage] != 0;
        if (hasPercentage && (first.HasOtherThanPercentage() || second.HasOtherThanPercentage()))
        {
            for (var i = 0; i < (int)BaseType.Percentage; i++)
            {
                var firstWithHint = first.ApplyHint((BaseType)i);
                var secondWithHint = second.ApplyHint((BaseType)i);
                if (firstWithHint.Equals(secondWithHint))
                {
                    return firstWithHint;
                }
            }
        }

        return CreateInvalid();
    }

    public CssMathType Multiply(CssMathType other)
    {
        if (!ShareHint(this, other, out var first, out var second))
        {
            return CreateInvalid();
        }

        var powers = first._powers;
        for (var i = 0; i < BaseTypeCount; i++)
        {
            powers[i] += second._powers[i];
        }

        return new CssMathType(powers, first._hint);
    }

    public CssMathType Invert()
    {
        var powers = _powers;
        for (var i = 0; i < BaseTypeCount; i++)
        {
            powers[i] = (sbyte)-powers[i];
        }

        return new CssMathType(powers, _hint);
    }

    public bool Equals(CssMathType other)
    {
        return _isInvalid == other._isInvalid && _hint == other._hint && HasSamePowers(other);
    }

    public override bool Equals(object? other)
    {
        return other is CssMathType type && Equals(type);
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(_isInvalid);
        hash.Add(_hint);
        foreach (var power in (ReadOnlySpan<sbyte>)_powers)
        {
            hash.Add(power);
        }

        return hash.ToHashCode();
    }

    private static BaseType GetBaseType(CssMathCategory category)
    {
        return category switch
        {
            CssMathCategory.Length or CssMathCategory.LengthPercentage => BaseType.Length,
            CssMathCategory.Percentage => BaseType.Percentage,
            CssMathCategory.Angle or CssMathCategory.AnglePercentage => BaseType.Angle,
            CssMathCategory.Time => BaseType.Time,
            CssMathCategory.Frequency => BaseType.Frequency,
            CssMathCategory.Resolution => BaseType.Resolution,
            _ => throw new ArgumentOutOfRangeException(nameof(category), category, "The category does not have a base type."),
        };
    }

    private static CssMathCategory GetCategory(BaseType type)
    {
        return type switch
        {
            BaseType.Length => CssMathCategory.Length,
            BaseType.Angle => CssMathCategory.Angle,
            BaseType.Time => CssMathCategory.Time,
            BaseType.Frequency => CssMathCategory.Frequency,
            BaseType.Resolution => CssMathCategory.Resolution,
            BaseType.Percentage => CssMathCategory.Percentage,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "The base type is not defined."),
        };
    }

    // A hint of one type also applies to the other. The result is false if the hints are different.
    private static bool ShareHint(CssMathType first, CssMathType second, out CssMathType firstResult, out CssMathType secondResult)
    {
        firstResult = second._hint is { } secondHint
            ? first.ApplyHint(secondHint)
            : first;
        secondResult = first._hint is { } firstHint
            ? second.ApplyHint(firstHint)
            : second;
        return firstResult._hint == secondResult._hint;
    }

    // From now on, percentages count as this base type. A type that already has a hint stays as it
    // is.
    private CssMathType ApplyHint(BaseType hint)
    {
        if (_hint is not null)
        {
            return this;
        }

        var powers = _powers;
        powers[(int)hint] += powers[(int)BaseType.Percentage];
        powers[(int)BaseType.Percentage] = 0;
        return new CssMathType(powers, hint);
    }

    // If the hint is missing, a percentage belongs to the only other base type of the calculation.
    private BaseType? GuessHint()
    {
        if (_hint is not null || _powers[(int)BaseType.Percentage] == 0)
        {
            return _hint;
        }

        BaseType? hint = null;
        for (var i = 0; i < (int)BaseType.Percentage; i++)
        {
            if (_powers[i] == 0)
            {
                continue;
            }

            if (hint is not null)
            {
                return null;
            }

            hint = (BaseType)i;
        }

        return hint;
    }

    private bool HasSamePowers(CssMathType other)
    {
        return ((ReadOnlySpan<sbyte>)_powers).SequenceEqual(other._powers);
    }

    private bool HasOtherThanPercentage()
    {
        var sum = 0;
        for (var i = 0; i < (int)BaseType.Percentage; i++)
        {
            sum += _powers[i];
        }

        return sum != 0;
    }

    private CssMathCategory FindCategory()
    {
        if (_isInvalid)
        {
            return CssMathCategory.Other;
        }

        BaseType? type = null;
        var sum = 0;
        for (var i = 0; i < BaseTypeCount; i++)
        {
            if (_powers[i] == 0)
            {
                continue;
            }

            // In "1% * 1% / 1px", the percentages count as lengths although a hint is missing. The
            // base type for percentages is the last one, so that the other type is known here.
            if (sum != 0 && (BaseType)i is not BaseType.Percentage)
            {
                return CssMathCategory.Intermediate;
            }

            if (sum == 0)
            {
                type = (BaseType)i;
            }

            sum += _powers[i];
        }

        if (sum == 0 || type is null)
        {
            return CssMathCategory.Number;
        }

        if (sum != 1)
        {
            return CssMathCategory.Intermediate;
        }

        if (_hint is null)
        {
            return GetCategory(type.Value);
        }

        if (_powers[(int)BaseType.Length] != 0)
        {
            return CssMathCategory.LengthPercentage;
        }

        return _powers[(int)BaseType.Angle] != 0
            ? CssMathCategory.AnglePercentage
            : CssMathCategory.Other;
    }

    private enum BaseType : byte
    {
        Length,
        Angle,
        Time,
        Frequency,
        Resolution,
        Percentage,
    }

    [InlineArray(BaseTypeCount)]
    private struct Powers
    {
        private sbyte _first;
    }
}
