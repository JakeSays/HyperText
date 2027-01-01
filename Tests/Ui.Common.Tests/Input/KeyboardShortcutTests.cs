using System;
using HyperText.Ui.Common.Input;
using Xunit;

namespace HyperText.Ui.Common.Tests.Input;

public sealed class KeyboardShortcutTests
{
    // The enumerations are internal, so the parameters contain their names.
    [Theory]
    [InlineData(false, "Copy", "C", "Control", true)]
    [InlineData(false, "Copy", "Insert", "Control", true)]
    [InlineData(false, "Copy", "C", "Meta", false)]
    [InlineData(false, "Copy", "C", "Control, Shift", false)]
    [InlineData(false, "Redo", "Y", "Control", true)]
    [InlineData(false, "Redo", "Z", "Control, Shift", true)]
    [InlineData(false, "LineStart", "Home", "None", true)]
    [InlineData(false, "LineStart", "Left", "Control", false)]
    [InlineData(false, "DocumentEndWithSelection", "End", "Control, Shift", true)]
    [InlineData(true, "Copy", "C", "Meta", true)]
    [InlineData(true, "Copy", "C", "Control", false)]
    [InlineData(true, "Redo", "Z", "Meta, Shift", true)]
    [InlineData(true, "LineStart", "Left", "Meta", true)]
    [InlineData(true, "LineEndWithSelection", "Right", "Meta, Shift", true)]
    public void DefaultsDependOnSystem(bool isApple, string kind, string key, string modifiers, bool isExpected)
    {
        var input = new KeyInput(Enum.Parse<InputKey>(key), Enum.Parse<InputModifiers>(modifiers));
        Assert.Equal(isExpected, KeyboardShortcuts.CreateDefaults(isApple).Matches(Enum.Parse<ShortcutKind>(kind), input));
    }

    [Fact]
    public void EveryKindHasShortcut()
    {
        foreach (var kind in Enum.GetValues<ShortcutKind>())
        {
            Assert.NotNull(KeyboardShortcuts.CreateDefaults(false).FindFirst(kind));
            Assert.NotNull(KeyboardShortcuts.CreateDefaults(true).FindFirst(kind));
        }
    }

    [Fact]
    public void WordsHaveOwnKeyOnApple()
    {
        Assert.Equal(InputModifiers.Control, KeyboardShortcuts.CreateDefaults(false).WordModifiers);
        Assert.Equal(InputModifiers.Alt, KeyboardShortcuts.CreateDefaults(true).WordModifiers);
    }
}
