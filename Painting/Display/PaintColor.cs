// Copyright (C) 2003, 2004, 2005, 2006, 2010 Apple Inc. All rights reserved.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using HyperText.Css.Colors;

namespace HyperText.Painting.Display;

// A color for the screen. The channels are usually from 0 to 1. Other numbers stand for colors that
// only some screens can show.
internal readonly struct PaintColor : IEquatable<PaintColor>
{
    public static readonly PaintColor Black = new(Vector3.Zero, 1);
    public static readonly PaintColor White = new(Vector3.One, 1);

    // How much lighter or darker the sides of a three-dimensional border are
    private const float ShadeDistance = 0.33f;
    private const float MaximumByte = 255;

    public Vector3 Channels { get; }

    public float Alpha { get; }

    public bool IsOpaque => Alpha >= 1;

    public bool IsTransparent => Alpha <= 0;

    public PaintColor(Vector3 channels, float alpha)
    {
        Channels = channels;
        Alpha = alpha;
    }

    public static PaintColor Create(CssColor color)
    {
        return new PaintColor(color.ToSrgb(), color.Alpha);
    }

    // The channels are proportional to the light.
    public static PaintColor CreateFromLinear(Vector3 channels, float alpha)
    {
        return new PaintColor(new Vector3(FromLinear(channels.X), FromLinear(channels.Y), FromLinear(channels.Z)), alpha);
    }

    public Vector3 ToLinear()
    {
        return new Vector3(ToLinear(Channels.X), ToLinear(Channels.Y), ToLinear(Channels.Z));
    }

    public PaintColor WithAlpha(float alpha)
    {
        return new PaintColor(Channels, alpha);
    }

    public PaintColor Lighten()
    {
        var lightenedBlack = new Vector3(84 / MaximumByte);
        var maximum = FindMaximum();
        return maximum == 0
            ? new PaintColor(lightenedBlack, Alpha)
            : Shade(MathF.Min(1, maximum + ShadeDistance) / maximum);
    }

    public PaintColor Darken()
    {
        if (this == White)
        {
            return new PaintColor(new Vector3(171 / MaximumByte), 1);
        }

        var maximum = FindMaximum();
        var factor = maximum == 0
            ? 0
            : MathF.Max(0, (maximum - ShadeDistance) / maximum);
        return Shade(factor);
    }

    // The brightness for the eye, from 0 to 1
    public float GetLuminance()
    {
        return (0.2126f * ToLinear(Channels.X)) + (0.7152f * ToLinear(Channels.Y)) + (0.0722f * ToLinear(Channels.Z));
    }

    public bool Equals(PaintColor other)
    {
        return Channels == other.Channels && Alpha == other.Alpha;
    }

    public override bool Equals(object? obj)
    {
        return obj is PaintColor other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Channels, Alpha);
    }

    public override string ToString()
    {
        return $"{Channels} {Alpha}";
    }

    public static bool operator ==(PaintColor left, PaintColor right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(PaintColor left, PaintColor right)
    {
        return !left.Equals(right);
    }

    private static float ToLinear(float channel)
    {
        return channel <= 0.04045f
            ? channel / 12.92f
            : MathF.Pow((channel + 0.055f) / 1.055f, 2.4f);
    }

    private static float FromLinear(float channel)
    {
        return channel <= 0.0031308f
            ? channel * 12.92f
            : (1.055f * MathF.Pow(channel, 1 / 2.4f)) - 0.055f;
    }

    private float FindMaximum()
    {
        return MathF.Max(Channels.X, MathF.Max(Channels.Y, Channels.Z));
    }

    // The result has the precision of a byte, as in Chromium.
    private PaintColor Shade(float factor)
    {
        var bytes = Vector3.Round(Channels * factor * MaximumByte);
        return new PaintColor(Vector3.Clamp(bytes, Vector3.Zero, new Vector3(MaximumByte)) / MaximumByte, Alpha);
    }
}
