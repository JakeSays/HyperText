using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Input;
using HyperText.Ui.Avalonia.Hosting;
using HyperText.Ui.Common.Input;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Hosting;

// The connection between Avalonia and the controllers
public sealed class ToolkitConverterTests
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
            var shortcuts = ToolkitConverter.Convert(Application.Current!.PlatformSettings!.HotkeyConfiguration);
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
        var gesture = ToolkitConverter.Convert(new KeyShortcut(InputKey.Insert, InputModifiers.Shift | InputModifiers.Control));
        Assert.Equal(new KeyGesture(Key.Insert, KeyModifiers.Shift | KeyModifiers.Control), gesture);
    }

    [Fact]
    public Task EveryShapeHasPointer()
    {
        return TestApplication.Run(static () =>
        {
            var names = new HashSet<string>();
            foreach (var shape in Enum.GetValues<PointerShape>())
            {
                var cursor = PointerShapes.Find(shape);
                Assert.Same(cursor, PointerShapes.Find(shape));
                names.Add(cursor.ToString());
            }

            Assert.Contains("Hand", names);
            Assert.Contains("SizeWestEast", names);
            return Task.CompletedTask;
        });
    }
}
