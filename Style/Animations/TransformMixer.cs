using System;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style.Animations;

// Mixes transformations. Functions of the same kind are mixed one after the other, and everything
// after them as matrices.
internal static class TransformMixer
{
    private const double DegreeTolerance = 1e-4;

    private static readonly CssNumericValue ZeroLength = CssNumericValue.Create(0, CssUnit.Pixel);
    private static readonly CssNumericValue ZeroAngle = CssNumericValue.Create(0, CssUnit.Degree);
    private static readonly CssNumericValue One = CssNumericValue.Create(1, CssUnit.Number);

    // The value between two of the property "transform". The result is null if one of the matrices
    // makes everything flat. The lengths contain the zoom, but the numbers of a matrix do not.
    public static CssValue? Mix(CssValue first, CssValue second, ValueMixer mixer, float zoom)
    {
        var progress = mixer.Progress;
        var firstItems = TransformFunctions.FindItems(first);
        var secondItems = TransformFunctions.FindItems(second);
        var length = CountMatches(firstItems, secondItems);
        var output = ImmutableArray.CreateBuilder<CssValue>();
        for (var i = 0; i < length; i++)
        {
            var firstFunction = (CssFunctionValue?)firstItems.ElementAtOrNull(i);
            var secondFunction = (CssFunctionValue?)secondItems.ElementAtOrNull(i);
            var function = MixFunctions(
                firstFunction ?? CreateIdentity(secondFunction!),
                secondFunction ?? CreateIdentity(firstFunction!),
                mixer,
                (from, to) => MixRotations(from, to, progress));
            if (function is null)
            {
                return null;
            }

            output.Add(function);
        }

        if (length < int.Max(firstItems.Length, secondItems.Length))
        {
            var firstRest = new CssListValue(CssListSeparator.Space, firstItems[length..]);
            var secondRest = new CssListValue(CssListSeparator.Space, secondItems[length..]);
            if (MixRests(firstRest, secondRest, progress, zoom) is not { } rest)
            {
                return null;
            }

            output.Add(rest);
        }

        return output.Count == 0
            ? CssKeywordValue.Create(CssValueKeyword.None)
            : new CssListValue(CssListSeparator.Space, output.DrainToImmutable());
    }

    // The sum of two values of the property "transform". The result is null if one of the matrices
    // makes everything flat.
    public static CssValue? Accumulate(CssValue first, CssValue second, ValueMixer sum, float zoom)
    {
        var firstItems = TransformFunctions.FindItems(first);
        var secondItems = TransformFunctions.FindItems(second);
        var length = CountMatches(firstItems, secondItems);
        var output = ImmutableArray.CreateBuilder<CssValue>();
        for (var i = 0; i < length; i++)
        {
            var firstFunction = (CssFunctionValue?)firstItems.ElementAtOrNull(i);
            var secondFunction = (CssFunctionValue?)secondItems.ElementAtOrNull(i);
            var function = firstFunction is null || secondFunction is null
                ? firstFunction ?? secondFunction
                : MixFunctions(firstFunction, secondFunction, sum, AddRotations);
            if (function is null)
            {
                return null;
            }

            output.Add(function);
        }

        if (length < int.Max(firstItems.Length, secondItems.Length))
        {
            var firstMatrix = TransformFunctions.Create(firstItems.AsSpan(length..), Vector2.Zero, zoom);
            var secondMatrix = TransformFunctions.Create(secondItems.AsSpan(length..), Vector2.Zero, zoom);
            if (MatrixParts.Add(firstMatrix, secondMatrix) is not { } matrix)
            {
                return null;
            }

            output.Add(CreateMatrixFunction(matrix, zoom));
        }

        return output.Count == 0
            ? CssKeywordValue.Create(CssValueKeyword.None)
            : new CssListValue(CssListSeparator.Space, output.DrainToImmutable());
    }

    // The values of the property "rotate". The word "none" stands for an angle of zero.
    public static CssValue MixRotations(CssValue first, CssValue second, double progress)
    {
        var firstItems = TransformFunctions.FindItems(first);
        var secondItems = TransformFunctions.FindItems(second);
        return firstItems.IsEmpty && secondItems.IsEmpty
            ? first
            : CreateRotationList(MixRotations(CreateRotation(null, firstItems), CreateRotation(null, secondItems), progress));
    }

    public static CssValue AddRotations(CssValue first, CssValue second)
    {
        var firstItems = TransformFunctions.FindItems(first);
        var secondItems = TransformFunctions.FindItems(second);
        return firstItems.IsEmpty && secondItems.IsEmpty
            ? first
            : CreateRotationList(AddRotations(CreateRotation(null, firstItems), CreateRotation(null, secondItems)));
    }

    // The values of the property "translate" with all three directions
    public static ImmutableArray<CssValue> GetTranslation(CssValue value)
    {
        return Pad(TransformFunctions.FindItems(value), ZeroLength);
    }

    // The values of the property "scale" with all three directions. A single number is for both the
    // width and the height.
    public static ImmutableArray<CssValue> GetScale(CssValue value)
    {
        var items = TransformFunctions.FindItems(value);
        return items.Length == 1
            ? [ToPlainNumber(items[0]), ToPlainNumber(items[0]), One]
            : Pad(ImmutableArray.CreateRange(items, ToPlainNumber), One);
    }

    private static CssValue? ElementAtOrNull(this ImmutableArray<CssValue> values, int index)
    {
        return index < values.Length
            ? values[index]
            : null;
    }

    // How many functions at the start are of the same kind. If one list only contains the start of
    // the other one, all of them are.
    private static int CountMatches(ImmutableArray<CssValue> first, ImmutableArray<CssValue> second)
    {
        var length = int.Min(first.Length, second.Length);
        for (var i = 0; i < length; i++)
        {
            var isMatch = first[i] is CssFunctionValue firstFunction
                && second[i] is CssFunctionValue secondFunction
                && FindFamily(firstFunction) == FindFamily(secondFunction);
            if (!isMatch)
            {
                return i;
            }
        }

        var rest = first.Length > second.Length
            ? first
            : second;
        for (var i = length; i < rest.Length; i++)
        {
            if (rest[i] is not CssFunctionValue)
            {
                return i;
            }
        }

        return rest.Length;
    }

    // The most general function of the same kind
    private static CssValueKeyword FindFamily(CssFunctionValue function)
    {
        return function.Name switch
        {
            CssValueKeyword.Translate or
            CssValueKeyword.TranslateX or
            CssValueKeyword.TranslateY or
            CssValueKeyword.TranslateZ or
            CssValueKeyword.Translate3d => CssValueKeyword.Translate3d,
            CssValueKeyword.Scale or
            CssValueKeyword.ScaleX or
            CssValueKeyword.ScaleY or
            CssValueKeyword.ScaleZ or
            CssValueKeyword.Scale3d => CssValueKeyword.Scale3d,

            // A rotation around another point only exists in SVG.
            CssValueKeyword.Rotate when function.Arguments.Length == 3 => CssValueKeyword.Rotate,
            CssValueKeyword.Rotate or
            CssValueKeyword.RotateX or
            CssValueKeyword.RotateY or
            CssValueKeyword.RotateZ or
            CssValueKeyword.Rotate3d => CssValueKeyword.Rotate3d,
            var name => name,
        };
    }

    // The function of the same kind that does not change anything
    private static CssFunctionValue CreateIdentity(CssFunctionValue function)
    {
        switch (function.Name)
        {
            case CssValueKeyword.Scale:
            case CssValueKeyword.ScaleX:
            case CssValueKeyword.ScaleY:
            case CssValueKeyword.ScaleZ:
            case CssValueKeyword.Scale3d:
                return new CssFunctionValue(function.Name, ImmutableArray.CreateRange(function.Arguments, static _ => (CssValue)One));
            case CssValueKeyword.Translate:
            case CssValueKeyword.TranslateX:
            case CssValueKeyword.TranslateY:
            case CssValueKeyword.TranslateZ:
            case CssValueKeyword.Translate3d:
                return new CssFunctionValue(function.Name, ImmutableArray.CreateRange(function.Arguments, static _ => (CssValue)ZeroLength));
            case CssValueKeyword.Matrix:
                return new CssFunctionValue(function.Name, CreateNumbers([1, 0, 0, 1, 0, 0]));
            case CssValueKeyword.Matrix3d:
                return CreateMatrixFunction(Matrix4x4.Identity, 1);
            case CssValueKeyword.Perspective:
                return new CssFunctionValue(function.Name, [CssKeywordValue.Create(CssValueKeyword.None)]);
            default:
                // The axis or the center stays the same, and only the last or the first argument is
                // an angle. The arguments of a skew are only angles.
                var arguments = function.Name switch
                {
                    CssValueKeyword.Rotate3d => function.Arguments.SetItem(function.Arguments.Length - 1, ZeroAngle),
                    CssValueKeyword.Skew => ImmutableArray.CreateRange(function.Arguments, static _ => (CssValue)ZeroAngle),
                    _ => function.Arguments.SetItem(0, ZeroAngle),
                };
                return new CssFunctionValue(function.Name, arguments);
        }
    }

    // Both functions belong to the same family.
    private static CssFunctionValue? MixFunctions(
        CssFunctionValue first,
        CssFunctionValue second,
        ValueMixer mixer,
        Func<Rotation, Rotation, Rotation> mixRotations)
    {
        switch (FindFamily(first))
        {
            case CssValueKeyword.Translate3d:
                return first.Name == second.Name && first.Arguments.Length == second.Arguments.Length
                    ? mixer.Mix(first, second) as CssFunctionValue ?? first
                    : CreateFunction(CssValueKeyword.Translate3d, mixer.MixAll(GetTranslation(first), GetTranslation(second)));
            case CssValueKeyword.Scale3d:
                var sizes = mixer.MixAll(GetScale(first), GetScale(second));
                var isDeep = first.Name is CssValueKeyword.Scale3d or CssValueKeyword.ScaleZ || second.Name is CssValueKeyword.Scale3d or CssValueKeyword.ScaleZ;
                if (sizes is not { } scale)
                {
                    return null;
                }

                if (mixer.IsSum)
                {
                    scale = ImmutableArray.CreateRange(scale, static value => (CssValue)CssNumericValue.Create(TransformFunctions.ToNumber(value) - 1, CssUnit.Number));
                }

                return isDeep
                    ? new CssFunctionValue(CssValueKeyword.Scale3d, scale)
                    : new CssFunctionValue(CssValueKeyword.Scale, scale[..2]);
            case CssValueKeyword.Rotate3d:
                var rotation = mixRotations(CreateRotation(first.Name, first.Arguments), CreateRotation(second.Name, second.Arguments));
                return rotation.Axis == Vector3.UnitZ
                    ? new CssFunctionValue(CssValueKeyword.Rotate, [CssNumericValue.Create(rotation.Angle, CssUnit.Degree)])
                    : new CssFunctionValue(CssValueKeyword.Rotate3d, CreateArguments(rotation));
            case CssValueKeyword.Matrix:
            case CssValueKeyword.Matrix3d:
                // The numbers do not contain the zoom, so it does not matter here.
                var firstMatrix = TransformFunctions.Create([first], Vector2.Zero, 1);
                var secondMatrix = TransformFunctions.Create([second], Vector2.Zero, 1);
                var matrix = mixer.IsSum
                    ? MatrixParts.Add(firstMatrix, secondMatrix)
                    : MatrixParts.Mix(firstMatrix, secondMatrix, mixer.Progress);
                return matrix is { } result
                    ? CreateMatrixFunction(result, 1)
                    : null;
            case CssValueKeyword.Perspective:
                return MixPerspectives(first, second, mixer);
            case CssValueKeyword.Skew when first.Arguments.Length != second.Arguments.Length:
                return CreateFunction(CssValueKeyword.Skew, mixer.MixAll(Complete(first.Arguments), Complete(second.Arguments)));
            default:
                return mixer.Mix(first, second) as CssFunctionValue;
        }

        static ImmutableArray<CssValue> Complete(ImmutableArray<CssValue> angles)
        {
            return angles.Length == 1
                ? angles.Add(ZeroAngle)
                : angles;
        }
    }

    // The distance is in the denominator of the matrix, so its inverse changes evenly. An infinite
    // distance does not have an effect.
    private static CssFunctionValue MixPerspectives(CssFunctionValue first, CssFunctionValue second, ValueMixer mixer)
    {
        var inverse = mixer.Mix(FindInverse(first), FindInverse(second));
        var distance = inverse is CssNumericValue { Number: > 0 } number && double.IsNormal(number.Number)
            ? (CssValue)CssNumericValue.Create(1 / number.Number, CssUnit.Pixel)
            : CssKeywordValue.Create(CssValueKeyword.None);
        return new CssFunctionValue(CssValueKeyword.Perspective, [distance]);

        static CssNumericValue FindInverse(CssFunctionValue function)
        {
            var inverse = function.Arguments[0] is CssKeywordValue
                ? 0
                : 1.0 / MathF.Max(1, TransformFunctions.ToPixels(function.Arguments[0], 0));
            return CssNumericValue.Create(inverse, CssUnit.Number);
        }
    }

    private static CssValue? MixRests(CssListValue first, CssListValue second, double progress, float zoom)
    {
        // Percentages relate to the box, whose size is not known yet.
        if (DependsOnSize(first) || DependsOnSize(second))
        {
            return new TransformMixValue(first, second, progress);
        }

        var firstMatrix = TransformFunctions.Create(first, Vector2.Zero, zoom);
        var secondMatrix = TransformFunctions.Create(second, Vector2.Zero, zoom);
        return MatrixParts.Mix(firstMatrix, secondMatrix, progress) is { } matrix
            ? CreateMatrixFunction(matrix, zoom)
            : null;
    }

    private static bool DependsOnSize(CssListValue list)
    {
        foreach (var item in list.Values)
        {
            if (item is not CssFunctionValue function)
            {
                return true;
            }

            var isMovement = FindFamily(function) is CssValueKeyword.Translate3d;
            foreach (var argument in function.Arguments)
            {
                if (isMovement && StyleLength.Create(argument).HasPercentage)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static CssFunctionValue? CreateFunction(CssValueKeyword name, ImmutableArray<CssValue>? arguments)
    {
        return arguments is { } values
            ? new CssFunctionValue(name, values)
            : null;
    }

    private static CssFunctionValue CreateMatrixFunction(Matrix4x4 matrix, float zoom)
    {
        const int SideLength = 4;
        var plainMatrix = Matrix4x4.CreateScale(zoom) * matrix * Matrix4x4.CreateScale(1 / zoom);
        if (MatrixParts.IsFlat(plainMatrix))
        {
            return new CssFunctionValue(
                CssValueKeyword.Matrix,
                CreateNumbers([plainMatrix.M11, plainMatrix.M12, plainMatrix.M21, plainMatrix.M22, plainMatrix.M41, plainMatrix.M42]));
        }

        var numbers = new double[SideLength * SideLength];
        for (var i = 0; i < numbers.Length; i++)
        {
            numbers[i] = plainMatrix[i / SideLength, i % SideLength];
        }

        return new CssFunctionValue(CssValueKeyword.Matrix3d, CreateNumbers(numbers));
    }

    private static ImmutableArray<CssValue> CreateNumbers(ReadOnlySpan<double> numbers)
    {
        var output = ImmutableArray.CreateBuilder<CssValue>(numbers.Length);
        foreach (var number in numbers)
        {
            output.Add(CssNumericValue.Create(number, CssUnit.Number));
        }

        return output.MoveToImmutable();
    }

    private static CssValue ToPlainNumber(CssValue value)
    {
        return CssNumericValue.Create(TransformFunctions.ToNumber(value), CssUnit.Number);
    }

    private static ImmutableArray<CssValue> Pad(ImmutableArray<CssValue> values, CssValue missingValue)
    {
        const int DirectionCount = 3;
        while (values.Length < DirectionCount)
        {
            values = values.Add(missingValue);
        }

        return values;
    }

    private static ImmutableArray<CssValue> GetTranslation(CssFunctionValue function)
    {
        return function.Name switch
        {
            CssValueKeyword.TranslateY => [ZeroLength, function.Arguments[0], ZeroLength],
            CssValueKeyword.TranslateZ => [ZeroLength, ZeroLength, function.Arguments[0]],
            _ => Pad(function.Arguments, ZeroLength),
        };
    }

    private static ImmutableArray<CssValue> GetScale(CssFunctionValue function)
    {
        var first = ToPlainNumber(function.Arguments[0]);
        return function.Name switch
        {
            CssValueKeyword.ScaleX => [first, One, One],
            CssValueKeyword.ScaleY => [One, first, One],
            CssValueKeyword.ScaleZ => [One, One, first],
            _ when function.Arguments.Length == 1 => [first, first, One],
            _ => Pad(ImmutableArray.CreateRange(function.Arguments, ToPlainNumber), One),
        };
    }

    private static Rotation CreateRotation(CssValueKeyword? name, ImmutableArray<CssValue> arguments)
    {
        return arguments.IsEmpty
            ? default
            : new Rotation(TransformFunctions.FindAxis(name, arguments), TransformFunctions.ToDegrees(arguments[^1]));
    }

    // A single angle stands for a rotation in the plane of the element, and the other two
    // directions have a letter.
    private static CssValue CreateRotationList(Rotation rotation)
    {
        var angle = CssNumericValue.Create(rotation.Angle, CssUnit.Degree);
        if (rotation.Axis == Vector3.UnitZ)
        {
            return angle;
        }

        if (rotation.Axis == Vector3.UnitX)
        {
            return new CssListValue(CssListSeparator.Space, [CssKeywordValue.Create(CssValueKeyword.X), angle]);
        }

        return rotation.Axis == Vector3.UnitY
            ? new CssListValue(CssListSeparator.Space, [CssKeywordValue.Create(CssValueKeyword.Y), angle])
            : new CssListValue(CssListSeparator.Space, CreateArguments(rotation));
    }

    private static ImmutableArray<CssValue> CreateArguments(Rotation rotation)
    {
        return
        [
            CssNumericValue.Create(rotation.Axis.X, CssUnit.Number),
            CssNumericValue.Create(rotation.Axis.Y, CssUnit.Number),
            CssNumericValue.Create(rotation.Axis.Z, CssUnit.Number),
            CssNumericValue.Create(rotation.Angle, CssUnit.Degree),
        ];
    }

    // Around the same axis, more than one full turn is possible. Otherwise, the rotation follows
    // the shortest way.
    private static Rotation MixRotations(Rotation first, Rotation second, double progress)
    {
        return FindCommonAxis(first, second) is { } axis
            ? new Rotation(axis, double.Lerp(first.Angle, second.Angle, progress))
            : Rotation.Create(Quaternion.Slerp(first.ToQuaternion(), second.ToQuaternion(), (float)progress));
    }

    private static Rotation AddRotations(Rotation first, Rotation second)
    {
        if (FindCommonAxis(first, second) is { } axis)
        {
            return new Rotation(axis, first.Angle + second.Angle);
        }

        var sum = first.ToQuaternion() * second.ToQuaternion();
        if (sum.W < 0)
        {
            sum = -sum;
        }

        return Rotation.Create(sum);
    }

    private static Vector3? FindCommonAxis(Rotation first, Rotation second)
    {
        var hasZeroAxis = first.Axis == Vector3.Zero || second.Axis == Vector3.Zero;
        var isFirstZero = hasZeroAxis
            ? first.Axis == Vector3.Zero
            : double.Abs(first.Angle) < DegreeTolerance;
        var isSecondZero = hasZeroAxis
            ? second.Axis == Vector3.Zero
            : double.Abs(second.Angle) < DegreeTolerance;
        if (isFirstZero && isSecondZero)
        {
            return Vector3.UnitZ;
        }

        if (isFirstZero || isSecondZero)
        {
            var axis = isFirstZero
                ? second.Axis
                : first.Axis;
            return Vector3.Normalize(axis);
        }

        var product = Vector3.Dot(first.Axis, second.Axis);
        var error = MathF.Abs(1 - (product * product / (first.Axis.LengthSquared() * second.Axis.LengthSquared())));
        return product < 0 || error > DegreeTolerance
            ? null
            : Vector3.Normalize(first.Axis);
    }

    // An axis with an angle in degrees
    private readonly struct Rotation
    {
        public Vector3 Axis { get; }

        public double Angle { get; }

        public Rotation(Vector3 axis, double angle)
        {
            Axis = axis;
            Angle = angle;
        }

        public static Rotation Create(Quaternion quaternion)
        {
            var axis = new Vector3(quaternion.X, quaternion.Y, quaternion.Z);
            var usedAxis = axis == Vector3.Zero
                ? Vector3.UnitZ
                : Vector3.Normalize(axis);
            return new Rotation(usedAxis, double.RadiansToDegrees(2 * Math.Acos(double.Clamp(quaternion.W, -1, 1))));
        }

        public Quaternion ToQuaternion()
        {
            return Axis == Vector3.Zero
                ? Quaternion.Identity
                : Quaternion.CreateFromAxisAngle(Vector3.Normalize(Axis), (float)double.DegreesToRadians(Angle));
        }
    }
}
