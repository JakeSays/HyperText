// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;

namespace HyperText.Style.Animations;

// The movement, the size, the rotation and so on that a matrix consists of. The values between two
// matrices look natural only if each of these parts changes by itself.
internal sealed class MatrixParts
{
    private readonly Vector3 _translation;
    private readonly Vector3 _scale;

    // How much y depends on x, z on x, and z on y
    private readonly Vector3 _skew;
    private readonly Vector4 _perspective;
    private readonly Quaternion _rotation;

    private MatrixParts(Vector3 translation, Vector3 scale, Vector3 skew, Vector4 perspective, Quaternion rotation)
    {
        _translation = translation;
        _scale = scale;
        _skew = skew;
        _perspective = perspective;
        _rotation = rotation;
    }

    // The matrix between two others. The result is null if one of them makes everything flat,
    // because its parts are unknown then.
    public static Matrix4x4? Mix(Matrix4x4 first, Matrix4x4 second, double progress)
    {
        if (Create(first) is not { } firstParts || Create(second) is not { } secondParts)
        {
            return null;
        }

        var position = (float)progress;
        var parts = new MatrixParts(
            Vector3.Lerp(firstParts._translation, secondParts._translation, position),
            Vector3.Lerp(firstParts._scale, secondParts._scale, position),
            Vector3.Lerp(firstParts._skew, secondParts._skew, position),
            Vector4.Lerp(firstParts._perspective, secondParts._perspective, position),
            Quaternion.Slerp(firstParts._rotation, secondParts._rotation, position));
        return parts.ToMatrix();
    }

    // Both transformations together, with the sum of each part
    public static Matrix4x4? Add(Matrix4x4 first, Matrix4x4 second)
    {
        if (Create(first) is not { } firstParts || Create(second) is not { } secondParts)
        {
            return null;
        }

        var parts = new MatrixParts(
            firstParts._translation + secondParts._translation,
            firstParts._scale + secondParts._scale - Vector3.One,
            firstParts._skew + secondParts._skew,
            firstParts._perspective + secondParts._perspective - Vector4.UnitW,
            firstParts._rotation * secondParts._rotation);
        return parts.ToMatrix();
    }

    // Whether the matrix is one for two dimensions.
    public static bool IsFlat(Matrix4x4 matrix)
    {
        return matrix is { M13: 0, M14: 0, M23: 0, M24: 0, M31: 0, M32: 0, M33: 1, M34: 0, M43: 0, M44: 1 };
    }

    private static MatrixParts? Create(Matrix4x4 matrix)
    {
        return IsFlat(matrix)
            ? CreateFlat(matrix)
            : CreateDeep(matrix);
    }

    // The part of the standard for two dimensions. In contrast to the one for three, it only
    // mirrors a single axis.
    private static MatrixParts? CreateFlat(Matrix4x4 matrix)
    {
        var first = new Vector2(matrix.M11, matrix.M12);
        var second = new Vector2(matrix.M21, matrix.M22);
        var determinant = (first.X * second.Y) - (first.Y * second.X);
        if (determinant == 0 || !float.IsFinite(determinant))
        {
            return null;
        }

        var scaleX = first.Length();
        var signY = 1;
        if (determinant < 0)
        {
            if (first.X < second.Y)
            {
                scaleX = -scaleX;
            }
            else
            {
                signY = -1;
            }
        }

        first /= scaleX;
        var scaledSkew = Vector2.Dot(first, second);
        second -= first * scaledSkew;
        var scaleY = signY * second.Length();
        var halfAngle = MathF.Atan2(first.Y, first.X) / 2;
        return new MatrixParts(
            new Vector3(matrix.M41, matrix.M42, 0),
            new Vector3(scaleX, scaleY, 1),
            new Vector3(scaledSkew / scaleY, 0, 0),
            Vector4.UnitW,
            new Quaternion(0, 0, MathF.Sin(halfAngle), MathF.Cos(halfAngle)));
    }

    private static MatrixParts? CreateDeep(Matrix4x4 matrix)
    {
        if (!float.IsNormal(matrix.M44))
        {
            return null;
        }

        matrix *= 1 / matrix.M44;
        var perspective = new Vector4(matrix.M14, matrix.M24, matrix.M34, 1);
        matrix.M14 = 0;
        matrix.M24 = 0;
        matrix.M34 = 0;
        matrix.M44 = 1;
        if (!Matrix4x4.Invert(matrix, out var inverse))
        {
            return null;
        }

        if (perspective != Vector4.UnitW)
        {
            perspective = Vector4.Transform(perspective, Matrix4x4.Transpose(inverse));
        }

        var first = new Vector3(matrix.M11, matrix.M12, matrix.M13);
        var second = new Vector3(matrix.M21, matrix.M22, matrix.M23);
        var third = new Vector3(matrix.M31, matrix.M32, matrix.M33);
        Vector3 scale;
        Vector3 skew;
        scale.X = first.Length();
        first /= scale.X;
        skew.X = RemoveNoise(Vector3.Dot(first, second));
        second -= first * skew.X;
        scale.Y = second.Length();
        second /= scale.Y;
        skew.X /= scale.Y;
        skew.Y = RemoveNoise(Vector3.Dot(first, third));
        third -= first * skew.Y;
        skew.Z = RemoveNoise(Vector3.Dot(second, third));
        third -= second * skew.Z;
        scale.Z = third.Length();
        third /= scale.Z;
        skew.Y /= scale.Z;
        skew.Z /= scale.Z;
        if (!float.IsNormal(scale.X) || !float.IsNormal(scale.Y) || !float.IsNormal(scale.Z))
        {
            return null;
        }

        // A mirrored coordinate system is one with negative sizes.
        if (Vector3.Dot(first, Vector3.Cross(second, third)) < 0)
        {
            scale = -scale;
            first = -first;
            second = -second;
            third = -third;
        }

        var turn = Matrix4x4.Identity;
        turn.M11 = first.X;
        turn.M12 = first.Y;
        turn.M13 = first.Z;
        turn.M21 = second.X;
        turn.M22 = second.Y;
        turn.M23 = second.Z;
        turn.M31 = third.X;
        turn.M32 = third.Y;
        turn.M33 = third.Z;
        return new MatrixParts(matrix.Translation, scale, skew, perspective, Quaternion.CreateFromRotationMatrix(turn));
    }

    private static float RemoveNoise(float number)
    {
        const float Tolerance = 1.1920929e-7f;
        return MathF.Abs(number) < Tolerance
            ? 0
            : number;
    }

    private Matrix4x4 ToMatrix()
    {
        var perspective = Matrix4x4.Identity;
        perspective.M14 = _perspective.X;
        perspective.M24 = _perspective.Y;
        perspective.M34 = _perspective.Z;
        perspective.M44 = _perspective.W;
        var skew = Matrix4x4.Identity;
        skew.M21 = _skew.X;
        skew.M31 = _skew.Y;
        skew.M32 = _skew.Z;
        return Matrix4x4.CreateScale(_scale)
            * skew
            * Matrix4x4.CreateFromQuaternion(_rotation)
            * Matrix4x4.CreateTranslation(_translation)
            * perspective;
    }
}
