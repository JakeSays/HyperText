// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Numerics;

namespace HyperText.Css.Colors;

// Converts the channels of a color space to an amount of light. Near zero the function is a line,
// and then a power: "scale * x + offset" up to the limit, "(factor * x + shift) ^ exponent + lift"
// after it.
internal readonly struct CssTransferFunction
{
    // In this space, the channels already are amounts of light.
    public static readonly CssTransferFunction Linear = new(1);

    private readonly float _exponent;
    private readonly float _factor;
    private readonly float _shift;
    private readonly float _lift;
    private readonly float _scale;
    private readonly float _offset;
    private readonly float _limit;

    public CssTransferFunction(
        float exponent,
        float factor = 1,
        float shift = 0,
        float scale = 0,
        float limit = 0,
        float lift = 0,
        float offset = 0)
    {
        _exponent = exponent;
        _factor = factor;
        _shift = shift;
        _scale = scale;
        _limit = limit;
        _lift = lift;
        _offset = offset;
    }

    public Vector3 Apply(Vector3 channels)
    {
        return new Vector3(Apply(channels.X), Apply(channels.Y), Apply(channels.Z));
    }

    public CssTransferFunction Invert()
    {
        var limit = (_scale * _limit) + _offset;
        var scale = 0f;
        var offset = 0f;
        if (limit > 0)
        {
            scale = 1 / _scale;
            offset = -_offset / _scale;
        }

        var factor = float.Pow(_factor, -_exponent);
        var shift = -factor * _lift;
        if ((factor * limit) + shift < 0)
        {
            shift = -factor * limit;
        }

        // The number 1 has to stay exactly the same in both directions.
        var exponent = 1 / _exponent;
        var one = Apply(1);
        var lift = 1 - float.Pow((factor * one) + shift, exponent);
        return new CssTransferFunction(exponent, factor, shift, scale, limit, lift, offset);
    }

    private float Apply(float channel)
    {
        var amount = float.Abs(channel);
        float result;
        if (amount <= _limit)
        {
            result = (_scale * amount) + _offset;
        }
        else
        {
            var power = float.Max((_factor * amount) + _shift, 0);
            result = _exponent == 1
                ? power + _lift
                : float.Pow(power, _exponent) + _lift;
        }

        return channel < 0
            ? -result
            : result;
    }
}
