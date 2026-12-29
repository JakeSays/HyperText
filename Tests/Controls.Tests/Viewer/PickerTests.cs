using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Std.Html.Controls.Fields;
using Std.Html.Dom;
using Xunit;
using InputElement = Std.Html.Dom.Elements.InputElement;

namespace Std.Html.Controls.Tests.Viewer;

// Choosing files and colors. The dialog box for files belongs to the system, so the tests start with its result.
public sealed class PickerTests
{
    [Fact]
    public Task FilesReplaceEarlierOnes()
    {
        return Run("<form action='https://a.example/' method=post><input id=a type=file name=f multiple></form>", static window =>
        {
            var events = new List<string>();
            var field = FindField(window);
            field.AddEventListener("input", _ => events.Add("input"));
            field.AddEventListener("change", _ => events.Add("change"));
            field.AddEventListener("cancel", _ => events.Add("cancel"));
            window.Viewer.ApplyFiles(field, [new HostFile("a.txt", "text/plain", "a"u8.ToArray()), new HostFile("b.txt", "text/plain", "b"u8.ToArray())]);
            Assert.Equal(["a.txt", "b.txt"], field.Files.Select(static file => file.Name));
            Assert.Equal(["input", "change"], events);

            // Closing the dialog box does not remove the files.
            window.Viewer.ApplyFiles(field, []);
            Assert.Equal(2, field.Files.Length);
            Assert.Equal(["input", "change", "cancel"], events);
        });
    }

    [Theory]
    [InlineData("", null)]
    [InlineData("*/*", null)]
    [InlineData("unknown/type", null)]
    [InlineData("image/*", "Image files")]
    [InlineData("image/png, .PDF", "Accepted files")]
    [InlineData(".*", null)]
    public void FilterFollowsAcceptedTypes(string accept, string? name)
    {
        var filters = FileFilter.Create(accept, new FieldLabels());
        var firstName = filters.IsEmpty
            ? null
            : filters[0].Name;
        Assert.Equal(name, firstName);
        if (name is not null)
        {
            Assert.Equal(2, filters.Length);
            Assert.Contains("*.png", filters[0].Patterns!);
            Assert.Equal("All files", filters[1].Name);
        }
    }

    [Fact]
    public Task SlidersChangeColor()
    {
        return Run("<input id=a type=color value='#102030' style='margin: 0'>", static window =>
        {
            var events = new List<string>();
            var field = FindField(window);
            field.AddEventListener("input", _ => events.Add("input"));
            field.AddEventListener("change", _ => events.Add("change"));
            window.Click(10, 10);
            var slider = Assert.IsType<Slider>(FindFocusedControl(window));
            Assert.Equal(0x10, slider.Value);
            slider.Value = byte.MaxValue;
            Assert.Equal("#ff2030", field.Value);
            Assert.Equal(["input"], events);

            // The event for the whole change follows when the popup closes.
            PressInPopup(slider, Key.Enter);
            Assert.Equal(["input", "change"], events);
            Assert.True(window.Viewer.IsFocused);

            // The Escape key returns to the color from before.
            window.Press(Key.Enter);
            slider = Assert.IsType<Slider>(FindFocusedControl(window));
            slider.Value = 0;
            Assert.Equal("#002030", field.Value);
            PressInPopup(slider, Key.Escape);
            Assert.Equal("#ff2030", field.Value);
        });
    }

    [Fact]
    public Task SuggestedColorsReplacePalette()
    {
        const string Markup = "<input id=a type=color list=l style='margin: 0'><datalist id=l><option>#ff0000<option>red<option>#00FF00</datalist>";
        return Run(Markup, static window =>
        {
            window.Click(10, 10);
            var panel = FindFocusedControl(window).GetVisualAncestors().OfType<StackPanel>().Last();
            var swatches = panel.GetVisualDescendants().OfType<Button>().Where(static button => button.Content is Border).ToList();
            Assert.Equal(2, swatches.Count);
            swatches[1].RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("#00ff00", FindField(window).Value);
        });
    }

    private static Task Run(string markup, Action<ViewerWindow> test)
    {
        return ViewerWindow.Run(markup, window =>
        {
            window.Viewer.InputEnabled = true;
            test(window);
        });
    }

    private static InputElement FindField(ViewerWindow window)
    {
        return (InputElement)window.Viewer.Document!.FindElementById("a")!;
    }

    private static Control FindFocusedControl(ViewerWindow window)
    {
        return (Control)TopLevel.GetTopLevel(window.Viewer)!.FocusManager!.GetFocusedElement()!;
    }

    // The popup can be a window of its own, so the key goes directly to the control.
    private static void PressInPopup(Control control, Key key)
    {
        control.RaiseEvent(new KeyEventArgs { RoutedEvent = Avalonia.Input.InputElement.KeyDownEvent, Key = key });
        Dispatcher.UIThread.RunJobs();
    }
}
