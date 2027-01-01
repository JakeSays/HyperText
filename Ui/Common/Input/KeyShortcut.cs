using System;

namespace HyperText.Ui.Common.Input;

// A key together with the keys that change its meaning
internal readonly struct KeyShortcut : IEquatable<KeyShortcut>
{
    public InputKey Key { get; }

    public InputModifiers Modifiers { get; }

    public KeyShortcut(InputKey key, InputModifiers modifiers = InputModifiers.None)
    {
        Key = key;
        Modifiers = modifiers;
    }

    public static bool operator ==(KeyShortcut left, KeyShortcut right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(KeyShortcut left, KeyShortcut right)
    {
        return !left.Equals(right);
    }

    public bool Matches(KeyInput input)
    {
        return input.Modifiers == Modifiers && FindUsualKey(input.Key) == FindUsualKey(Key);
    }

    public bool Equals(KeyShortcut other)
    {
        return Key == other.Key && Modifiers == other.Modifiers;
    }

    public override bool Equals(object? obj)
    {
        return obj is KeyShortcut other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Key, Modifiers);
    }

    // The signs on the number pad work like those beside the letters.
    private static InputKey FindUsualKey(InputKey key)
    {
        return key switch
        {
            InputKey.Add => InputKey.OemPlus,
            InputKey.Subtract => InputKey.OemMinus,
            InputKey.Decimal => InputKey.OemPeriod,
            _ => key,
        };
    }
}
