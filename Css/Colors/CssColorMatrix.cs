// Copyright 2018 Google Inc.
//
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Numerics;

namespace HyperText.Css.Colors;

// A matrix with three rows and columns that converts between color spaces.
internal readonly struct CssColorMatrix
{
    // The white of the space that all conversions go through.
    private static readonly Vector3 WhiteD50 = new(0.96422f, 1, 0.82521f);

    // Bradford's method, which calculates how eyes adapt to another white.
    private static readonly CssColorMatrix XyzToCones = new(
        new Vector3(0.8951f, 0.2664f, -0.1614f),
        new Vector3(-0.7502f, 1.7135f, 0.0367f),
        new Vector3(0.0389f, -0.0685f, 1.0296f));

    private static readonly CssColorMatrix ConesToXyz = new(
        new Vector3(0.9869929f, -0.1470543f, 0.1599627f),
        new Vector3(0.4323053f, 0.5183603f, 0.0492912f),
        new Vector3(-0.0085287f, 0.0400428f, 0.9684867f));

    private readonly Vector3 _first;
    private readonly Vector3 _second;
    private readonly Vector3 _third;

    public CssColorMatrix(Vector3 first, Vector3 second, Vector3 third)
    {
        _first = first;
        _second = second;
        _third = third;
    }

    // Creates the matrix from a space with this white to the space with the white "D50".
    public static CssColorMatrix CreateAdaptation(Vector2 white)
    {
        var source = XyzToCones.Apply(GetXyz(white));
        var target = XyzToCones.Apply(WhiteD50);
        return ConesToXyz.Multiply(CreateDiagonal(target / source).Multiply(XyzToCones));
    }

    // Creates the matrix from a space with these primary colors. The coordinates are those of the
    // CIE 1931 diagram.
    public static CssColorMatrix CreateFromPrimaries(Vector2 red, Vector2 green, Vector2 blue, Vector2 white)
    {
        var primaries = new CssColorMatrix(
            new Vector3(red.X, green.X, blue.X),
            new Vector3(red.Y, green.Y, blue.Y),
            new Vector3(1 - red.X - red.Y, 1 - green.X - green.Y, 1 - blue.X - blue.Y));
        var scale = primaries.Invert().Apply(GetXyz(white));
        return CreateAdaptation(white).Multiply(primaries.Multiply(CreateDiagonal(scale)));
    }

    public Vector3 Apply(Vector3 vector)
    {
        return new Vector3(Vector3.Dot(_first, vector), Vector3.Dot(_second, vector), Vector3.Dot(_third, vector));
    }

    public CssColorMatrix Invert()
    {
        // The calculation needs a higher precision than the result.
        double m11 = _first.X;
        double m12 = _first.Y;
        double m13 = _first.Z;
        double m21 = _second.X;
        double m22 = _second.Y;
        double m23 = _second.Z;
        double m31 = _third.X;
        double m32 = _third.Y;
        double m33 = _third.Z;
        var c1 = (m22 * m33) - (m23 * m32);
        var c2 = (m23 * m31) - (m21 * m33);
        var c3 = (m21 * m32) - (m22 * m31);
        var factor = 1 / ((m11 * c1) + (m12 * c2) + (m13 * c3));
        return new CssColorMatrix(
            CreateVector(c1, (m13 * m32) - (m12 * m33), (m12 * m23) - (m13 * m22)),
            CreateVector(c2, (m11 * m33) - (m13 * m31), (m13 * m21) - (m11 * m23)),
            CreateVector(c3, (m12 * m31) - (m11 * m32), (m11 * m22) - (m12 * m21)));

        Vector3 CreateVector(double x, double y, double z)
        {
            return new Vector3((float)(x * factor), (float)(y * factor), (float)(z * factor));
        }
    }

    private static CssColorMatrix CreateDiagonal(Vector3 scale)
    {
        return new CssColorMatrix(
            new Vector3(scale.X, 0, 0),
            new Vector3(0, scale.Y, 0),
            new Vector3(0, 0, scale.Z));
    }

    private static Vector3 GetXyz(Vector2 white)
    {
        return new Vector3(white.X / white.Y, 1, (1 - white.X - white.Y) / white.Y);
    }

    private CssColorMatrix Multiply(CssColorMatrix other)
    {
        return new CssColorMatrix(MultiplyRow(_first), MultiplyRow(_second), MultiplyRow(_third));

        Vector3 MultiplyRow(Vector3 row)
        {
            return (row.X * other._first) + (row.Y * other._second) + (row.Z * other._third);
        }
    }
}
