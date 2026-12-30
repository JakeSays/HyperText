using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using HyperText.Controls.Menus;
using Xunit;

namespace HyperText.Controls.Tests.Editor;

// The context menu of the editor. Each line is 20 pixels high, and the text starts at 8 pixels.
public sealed class MenuTests
{
    private const string Style = "style=\"margin: 0; font: 20px/20px Courier New\"";

    [Fact]
    public Task MenuDependsOnSelection()
    {
        return Run($"<p {Style}>abc</p>", static async (window, opening) =>
        {
            window.ClickRight(20, 18);
            var items = await opening.WaitForItems();
            Assert.Equal(["Cut -", "Copy -", "Paste", "Paste as plain text", "|", "Select all"], Describe(items));
            Click(items, "Select all");
            Assert.Equal("abc", window.Editor.SelectedText);

            // A click on the selection keeps it.
            window.ClickRight(20, 18);
            items = await opening.WaitForItems();
            Assert.Equal(["Cut", "Copy", "Paste", "Paste as plain text", "|", "Select all"], Describe(items));
            Click(items, "Cut");
            await EditorWindow.WaitFor(() => window.Editor.IsEmpty);
            Click(items, "Paste");
            await EditorWindow.WaitFor(() => window.Editor.GetPlainText().StartsWith("abc", StringComparison.Ordinal));
        });
    }

    // A click beside the selection moves the caret.
    [Fact]
    public Task ClickMovesCaret()
    {
        return Run($"<p {Style}>abc</p><p {Style}>def</p>", static async (window, opening) =>
        {
            window.Press(Key.End, KeyModifiers.Shift);
            window.ClickRight(20, 38);
            await opening.WaitForItems();
            Assert.False(window.Editor.HasSelection);
            window.Type("x");
            Assert.Contains(">dxef</p>", window.Markup, StringComparison.Ordinal);
        });
    }

    [Fact]
    public Task LinkHasEntries()
    {
        return Run($"<p {Style}><a href=\"https://a.example/b\">abc</a></p>", static async (window, opening) =>
        {
            var address = "";
            window.Editor.LinkActivated += (_, e) => address = e.Address;
            window.ClickRight(20, 18);
            var items = await opening.WaitForItems();
            Assert.Equal(["Open link", "Copy link address", "Remove link", "|", "Cut -"], Describe(items)[..5]);
            Click(items, "Open link");
            Assert.Equal("https://a.example/b", address);
            Click(items, "Copy link address");
            var clipboard = TopLevel.GetTopLevel(window.Editor)!.Clipboard!;
            Assert.Equal("https://a.example/b", await clipboard.TryGetTextAsync());
            Click(items, "Remove link");
            Assert.Equal($"<p {Style}>abc</p>", window.Markup);
        });
    }

    [Fact]
    public Task TableHasMenu()
    {
        return Run("<table><tbody><tr><td>a</td><td>b</td></tr></tbody></table>", static async (window, opening) =>
        {
            // The menu key works at the caret.
            window.Editor.RaiseEvent(new ContextRequestedEventArgs());
            window.Update();
            var items = await opening.WaitForItems();
            var table = items.OfType<MenuItem>().Single(static item => item.Header is "Table");
            Assert.Contains("Merge cells -", Describe(table.Items));
            Click(table.Items, "Insert row below");
            Assert.Equal("<table><tbody><tr><td>a</td><td>b</td></tr><tr><td><br></td><td><br></td></tr></tbody></table>", window.Markup);
            Click(table.Items, "Delete columns");
            Assert.Equal("<table><tbody><tr><td>b</td></tr><tr><td><br></td></tr></tbody></table>", window.Markup);
        });
    }

    // The host can translate the menu, change it, or replace it.
    [Fact]
    public Task HostDecidesAboutMenu()
    {
        return Run("<p>abc</p>", static async (window, opening) =>
        {
            window.Editor.MenuLabels.SelectAll = "Alles markieren";
            window.Editor.RaiseEvent(new ContextRequestedEventArgs());
            var arguments = await opening.Wait();
            Assert.Contains("Alles markieren", Describe(arguments.Items));
            Assert.Null(arguments.MisspelledWord);

            window.Editor.ContextMenu = new ContextMenu();
            window.Editor.RaiseEvent(new ContextRequestedEventArgs());
            window.Update();
            Assert.Null(opening.Arguments);
        });
    }

    private static Task Run(string markup, Func<EditorWindow, OpeningMenu, Task> test)
    {
        return EditorWindow.Run(markup, window =>
        {
            var opening = new OpeningMenu();
            window.Editor.MenuOpening += opening.Remember;
            return test(window, opening);
        });
    }

    // The names of the entries. A line separates groups, and "-" stands for an entry that the user cannot choose.
    private static string[] Describe(ItemCollection items)
    {
        return [.. items.Select(static item => item switch
        {
            MenuItem { IsEnabled: true } entry => (string)entry.Header!,
            MenuItem entry => $"{entry.Header} -",
            _ => "|",
        })];
    }

    private static void Click(IEnumerable<object?> items, string name)
    {
        items.OfType<MenuItem>().Single(item => name.Equals(item.Header)).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
    }

    // The menu that the editor has prepared. It does not appear on the screen.
    private sealed class OpeningMenu
    {
        public MenuOpeningEventArgs? Arguments { get; private set; }

        public void Remember(object? sender, MenuOpeningEventArgs arguments)
        {
            Arguments = arguments;
            arguments.Cancel = true;
        }

        public async Task<ItemCollection> WaitForItems()
        {
            return (await Wait()).Items;
        }

        // Each menu counts once.
        public async Task<MenuOpeningEventArgs> Wait()
        {
            await EditorWindow.WaitFor(() => Arguments is not null);
            var arguments = Arguments!;
            Arguments = null;
            return arguments;
        }
    }
}
