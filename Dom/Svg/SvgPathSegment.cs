using System;
using System.Collections.Immutable;

namespace HyperText.Dom.Svg;

/// <summary>One command of a path, for example <c>L 10 20</c>. An instance never changes.</summary>
public sealed class SvgPathSegment : IEquatable<SvgPathSegment>
{
    /// <summary>
    /// The letter of the command. A lowercase one means that the coordinates are relative to the
    /// end of the previous command.
    /// </summary>
    /// <remarks>
    /// <c>M</c> starts a new part of the path, <c>L</c> is a line, <c>H</c> and <c>V</c> are
    /// horizontal and vertical lines, <c>C</c> and <c>S</c> are cubic curves, <c>Q</c> and <c>T</c>
    /// are quadratic ones, <c>A</c> is an arc of an ellipse, and <c>Z</c> is a line back to the
    /// start.
    /// </remarks>
    public char Command { get; }

    /// <summary>The numbers after the letter. The two flags of an arc are 0 or 1.</summary>
    public ImmutableArray<double> Values { get; }

    /// <summary>Whether the coordinates are relative to the end of the previous command.</summary>
    public bool IsRelative => char.IsAsciiLetterLower(Command);

    // The letter of the command with absolute coordinates.
    internal char Kind => char.ToUpperInvariant(Command);

    /// <summary>Creates a command.</summary>
    /// <param name="command">The letter.</param>
    /// <param name="values">
    /// The numbers: 2 for <c>M</c>, <c>L</c> and <c>T</c>, 1 for <c>H</c> and <c>V</c>, 4 for
    /// <c>S</c> and <c>Q</c>, 6 for <c>C</c>, 7 for <c>A</c>, and an empty list for <c>Z</c>.
    /// </param>
    /// <exception cref="ArgumentException">
    /// The letter is unknown, or the numbers do not fit the command.
    /// </exception>
    public SvgPathSegment(char command, ImmutableArray<double> values)
    {
        if (GetValueCount(command) is not { } count)
        {
            throw new ArgumentException($"The command '{command}' does not exist.", nameof(command));
        }

        if (values.IsDefault || values.Length != count)
        {
            throw new ArgumentException($"The command '{command}' needs {count} numbers.", nameof(values));
        }

        foreach (var value in values)
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentException("The numbers must be finite.", nameof(values));
            }
        }

        Command = command;
        Values = char.ToUpperInvariant(command) is 'A'
            ? NormalizeFlags(values)
            : values;
    }

    /// <summary>Checks whether two commands are equal.</summary>
    /// <param name="left">The first command, or null.</param>
    /// <param name="right">The second command, or null.</param>
    /// <returns>True if they have the same letter and numbers, or if both are null.</returns>
    public static bool operator ==(SvgPathSegment? left, SvgPathSegment? right)
    {
        return left is null
            ? right is null
            : left.Equals(right);
    }

    /// <summary>Checks whether two commands are different.</summary>
    /// <param name="left">The first command, or null.</param>
    /// <param name="right">The second command, or null.</param>
    /// <returns>
    /// True if the letter or a number is different, or if only one of them is null.
    /// </returns>
    public static bool operator !=(SvgPathSegment? left, SvgPathSegment? right)
    {
        return !(left == right);
    }

    /// <summary>Reads the value of a <c>d</c> attribute.</summary>
    /// <param name="text">The text, for example <c>M 0 0 H 10 V 10 Z</c>.</param>
    /// <returns>All commands in front of the first error.</returns>
    public static ImmutableArray<SvgPathSegment> ParseList(string text)
    {
        ParseList(text, out var segments);
        return segments;
    }

    // Returns whether the text does not contain errors.
    internal static bool ParseList(string text, out ImmutableArray<SvgPathSegment> segments)
    {
        var output = ImmutableArray.CreateBuilder<SvgPathSegment>();
        var reader = new SvgReader(text);
        reader.SkipSpaces();
        var isValid = true;
        while (isValid && !reader.IsAtEnd)
        {
            var command = reader.Next;
            if (GetValueCount(command) is not { } count || (output.Count == 0 && command is not ('M' or 'm')))
            {
                isValid = false;
                break;
            }

            reader.SkipCharacter(command);
            reader.SkipSpaces();
            isValid = ReadSegments(ref reader, command, count, output);
        }

        segments = output.DrainToImmutable();
        return isValid;
    }

    // Adds the numbers of two commands with a weight for each of them. The result is null if the
    // commands are different ones.
    internal SvgPathSegment? Mix(SvgPathSegment other, double weight, double otherWeight)
    {
        if (Command != other.Command)
        {
            return null;
        }

        var values = ImmutableArray.CreateBuilder<double>(Values.Length);
        for (var i = 0; i < Values.Length; i++)
        {
            const double Middle = 0.5;
            var value = (Values[i] * weight) + (other.Values[i] * otherWeight);

            // The flags of an arc do not have values between 0 and 1.
            if (Kind is 'A' && i is 3 or 4)
            {
                value = value >= Middle
                    ? 1
                    : 0;
            }

            values.Add(double.Clamp(value, double.MinValue, double.MaxValue));
        }

        return new SvgPathSegment(Command, values.MoveToImmutable());
    }

    /// <summary>Compares the letter and the numbers.</summary>
    /// <param name="other">The command to compare with.</param>
    /// <returns>True if they are equal.</returns>
    public bool Equals(SvgPathSegment? other)
    {
        return other is not null && Command == other.Command && Values.AsSpan().SequenceEqual(other.Values.AsSpan());
    }

    /// <summary>Compares the letter and the numbers.</summary>
    /// <param name="other">The object to compare with.</param>
    /// <returns>True if the object is an equal command.</returns>
    public override bool Equals(object? other)
    {
        return Equals(other as SvgPathSegment);
    }

    /// <summary>Computes a hash code from the letter and the numbers.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        var code = new HashCode();
        code.Add(Command);
        foreach (var value in Values)
        {
            code.Add(value);
        }

        return code.ToHashCode();
    }

    /// <summary>Returns the form of the command in markup.</summary>
    /// <returns>The text, for example <c>L 10 20</c>.</returns>
    public override string ToString()
    {
        // The case of this letter does not have a meaning.
        return Kind is 'Z'
            ? "Z"
            : $"{Command} {SvgValues.Join(Values)}";
    }

    private static int? GetValueCount(char command)
    {
        return command switch
        {
            'M' or 'm' or 'L' or 'l' or 'T' or 't' => 2,
            'H' or 'h' or 'V' or 'v' => 1,
            'S' or 's' or 'Q' or 'q' => 4,
            'C' or 'c' => 6,
            'A' or 'a' => 7,
            'Z' or 'z' => 0,
            _ => null,
        };
    }

    // More numbers after the first ones repeat the command. After a start, they are lines.
    private static bool ReadSegments(ref SvgReader reader, char command, int count, ImmutableArray<SvgPathSegment>.Builder segments)
    {
        if (count == 0)
        {
            segments.Add(new SvgPathSegment(command, []));
            return true;
        }

        var nextCommand = command;
        do
        {
            if (!ReadValues(ref reader, nextCommand, count, out var values))
            {
                return false;
            }

            segments.Add(new SvgPathSegment(nextCommand, values));
            nextCommand = nextCommand switch
            {
                'M' => 'L',
                'm' => 'l',
                _ => nextCommand,
            };
        }
        while (reader.SkipSeparator() || reader.Next is '+' or '-' or '.' || char.IsAsciiDigit(reader.Next));

        return true;
    }

    private static bool ReadValues(ref SvgReader reader, char command, int count, out ImmutableArray<double> values)
    {
        var result = ImmutableArray.CreateBuilder<double>(count);
        values = [];
        for (var i = 0; i < count; i++)
        {
            if (i > 0)
            {
                reader.SkipSeparator();
            }

            var isFlag = command is 'A' or 'a' && i is 3 or 4;
            var isValid = isFlag
                ? reader.ReadFlag(out var value)
                : reader.ReadNumber(out value);
            if (!isValid)
            {
                return false;
            }

            result.Add(value);
        }

        values = result.MoveToImmutable();
        return true;
    }

    // Every number except for 0 means that the flag is on.
    private static ImmutableArray<double> NormalizeFlags(ImmutableArray<double> values)
    {
        return
        [
            .. values[..3],
            GetFlag(values[3]),
            GetFlag(values[4]),
            .. values[5..],
        ];
    }

    private static double GetFlag(double value)
    {
        return value == 0
            ? 0
            : 1;
    }
}
