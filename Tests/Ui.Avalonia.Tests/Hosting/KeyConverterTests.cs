using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Input;
using HyperText.Ui.Avalonia.Hosting;
using HyperText.Ui.Common.Input;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Hosting;

public sealed class KeyConverterTests
{
    // The converter only copies the number.
    [Fact]
    public void KeysHaveSameNumbers()
    {
        foreach (var key in Enum.GetValues<InputKey>())
        {
            Assert.Equal((int)Enum.Parse<Key>(key.ToString()), (int)key);
        }
    }

    // Our own defaults are for toolkits that do not have such a list.
    [Fact]
    public Task DefaultShortcutsAreThoseOfAvalonia()
    {
        return TestApplication.Run(static () =>
        {
            var shortcuts = KeyConverter.Convert(Application.Current!.PlatformSettings!.HotkeyConfiguration);
            var defaults = KeyboardShortcuts.CreateDefaults();
            Assert.Equal(defaults.CommandModifiers, shortcuts.CommandModifiers);
            Assert.Equal(defaults.SelectionModifiers, shortcuts.SelectionModifiers);
            Assert.Equal(defaults.WordModifiers, shortcuts.WordModifiers);
            foreach (var kind in Enum.GetValues<ShortcutKind>())
            {
                Assert.Equal(defaults.FindFirst(kind), shortcuts.FindFirst(kind));
            }

            return Task.CompletedTask;
        });
    }

    // A menu displays the shortcut in the form of Avalonia.
    [Fact]
    public void GestureHasSameKey()
    {
        var gesture = KeyConverter.Convert(new KeyShortcut(InputKey.Insert, InputModifiers.Shift | InputModifiers.Control));
        Assert.Equal(new KeyGesture(Key.Insert, KeyModifiers.Shift | KeyModifiers.Control), gesture);
    }

    [Fact]
    public void ModifiersSurviveBothDirections()
    {
        const InputModifiers All = InputModifiers.Alt | InputModifiers.Control | InputModifiers.Shift | InputModifiers.Meta;
        for (var modifiers = InputModifiers.None; modifiers <= All; modifiers++)
        {
            Assert.Equal(modifiers, KeyConverter.Convert(KeyConverter.Convert(modifiers)));
        }
    }
}
