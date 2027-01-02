using System;

namespace HyperText.Ui.Common.Input;

/// <summary>A key together with the keys that change its meaning.</summary>
public readonly struct KeyShortcut : IEquatable<KeyShortcut>
{
    /// <summary>The key.</summary>
    public InputKey Key { get; }

    /// <summary>The keys that the user holds down at the same time.</summary>
    public InputModifiers Modifiers { get; }

    /// <summary>Creates a shortcut.</summary>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The keys that the user holds down at the same time.</param>
    public KeyShortcut(InputKey key, InputModifiers modifiers = InputModifiers.None)
    {
        Key = key;
        Modifiers = modifiers;
    }

    /// <summary>Compares two shortcuts.</summary>
    /// <param name="left">The first shortcut.</param>
    /// <param name="right">The second shortcut.</param>
    /// <returns>True if both have the same keys.</returns>
    public static bool operator ==(KeyShortcut left, KeyShortcut right)
    {
        return left.Equals(right);
    }

    /// <summary>Compares two shortcuts.</summary>
    /// <param name="left">The first shortcut.</param>
    /// <param name="right">The second shortcut.</param>
    /// <returns>True if the keys are different.</returns>
    public static bool operator !=(KeyShortcut left, KeyShortcut right)
    {
        return !left.Equals(right);
    }

    /// <summary>
    /// Checks whether the user has pressed this shortcut. The signs on the number pad count as
    /// those beside the letters.
    /// </summary>
    /// <param name="input">The pressed key.</param>
    /// <returns>True if the key and all modifiers are equal.</returns>
    public bool Matches(KeyInput input)
    {
        return input.Modifiers == Modifiers && FindUsualKey(input.Key) == FindUsualKey(Key);
    }

    /// <summary>Compares this shortcut with another one.</summary>
    /// <param name="other">The other shortcut.</param>
    /// <returns>True if both have the same keys.</returns>
    public bool Equals(KeyShortcut other)
    {
        return Key == other.Key && Modifiers == other.Modifiers;
    }

    /// <summary>Compares this shortcut with another object.</summary>
    /// <param name="obj">The other object.</param>
    /// <returns>True if the object is a shortcut with the same keys.</returns>
    public override bool Equals(object? obj)
    {
        return obj is KeyShortcut other && Equals(other);
    }

    /// <summary>Calculates a hash code for the keys.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        return HashCode.Combine(Key, Modifiers);
    }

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
