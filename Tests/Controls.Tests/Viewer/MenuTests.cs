using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using HyperText.Controls.Menus;
using Xunit;

namespace HyperText.Controls.Tests.Viewer;

// The context menu of the viewer, which the menu key opens
public sealed class MenuTests
{
    [Fact]
    public Task MenuCopiesSelection()
    {
        return ViewerWindow.Run("<p>text</p>", static async window =>
        {
            var menu = await OpenMenu(window);
            Assert.Equal(["Copy", "Select all"], menu.Items.OfType<MenuItem>().Select(static item => item.Header));
            Assert.False(Find(menu, "Copy").IsEnabled);
            Click(menu, "Select all");
            Assert.Equal("text", window.Viewer.SelectedText);
            menu = await OpenMenu(window);
            Assert.True(Find(menu, "Copy").IsEnabled);
        });
    }

    [Fact]
    public Task LinkHasEntries()
    {
        return ViewerWindow.Run("<p><a href=\"https://a.example/\">text</a></p>", static async window =>
        {
            var address = "";
            window.Viewer.LinkActivated += (_, e) => address = e.Address;
            window.Viewer.Focus();
            window.Press(Key.Tab);
            var menu = await OpenMenu(window);
            Assert.Equal("a", menu.Element!.Name.LocalName);
            Click(menu, "Open link");
            Assert.Equal("https://a.example/", address);
        });
    }

    // The menu of a text field changes its text.
    [Fact]
    public Task TextFieldHasEntries()
    {
        return ViewerWindow.Run("<input id=a value=text>", static async window =>
        {
            window.Viewer.InputEnabled = true;
            window.Viewer.Focus();
            window.Press(Key.Tab);
            window.Press(Key.A, KeyModifiers.Control);
            var menu = await OpenMenu(window);
            Assert.Equal(["Cut", "Copy", "Paste", "Select all"], menu.Items.OfType<MenuItem>().Select(static item => item.Header));
            Click(menu, "Cut");
            for (var i = 0; i < 100 && window.Viewer.SelectedText.Length > 0; i++)
            {
                await Task.Delay(10, TestContext.Current.CancellationToken);
            }

            Assert.False(window.Viewer.HasSelection);
            menu = await OpenMenu(window);
            Assert.False(Find(menu, "Cut").IsEnabled);
            Assert.False(Find(menu, "Select all").IsEnabled);
        });
    }

    private static async Task<MenuOpeningEventArgs> OpenMenu(ViewerWindow window)
    {
        MenuOpeningEventArgs? menu = null;
        window.Viewer.MenuOpening += Remember;
        window.Viewer.RaiseEvent(new ContextRequestedEventArgs());
        for (var i = 0; i < 100 && menu is null; i++)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        window.Viewer.MenuOpening -= Remember;
        Assert.NotNull(menu);
        return menu;

        void Remember(object? sender, MenuOpeningEventArgs arguments)
        {
            menu = arguments;
            arguments.Cancel = true;
        }
    }

    private static MenuItem Find(MenuOpeningEventArgs menu, string name)
    {
        return menu.Items.OfType<MenuItem>().Single(item => name.Equals(item.Header));
    }

    private static void Click(MenuOpeningEventArgs menu, string name)
    {
        Find(menu, name).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
    }
}
