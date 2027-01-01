using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using HyperText.Dom;
using HyperText.Ui.Avalonia.Fields;
using HyperText.Ui.Common.Fields;
using Xunit;
using InputElement = HyperText.Dom.Elements.InputElement;

namespace HyperText.Ui.Avalonia.Tests.Viewer;

// Choosing files and colors. The dialog box for files belongs to the system, so the tests start
// with its result.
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
            window.Viewer.Controller.ApplyFiles(field, [new HostFile("a.txt", "text/plain", "a"u8.ToArray()), new HostFile("b.txt", "text/plain", "b"u8.ToArray())]);
            Assert.Equal(["a.txt", "b.txt"], field.Files.Select(static file => file.Name));
            Assert.Equal(["input", "change"], events);

            // Closing the dialog box does not remove the files.
            window.Viewer.Controller.ApplyFiles(field, []);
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
        var labels = new FieldLabels();
        var filter = FileFilter.Create(accept, labels);
        Assert.Equal(name, filter?.Name);
        if (filter is not null)
        {
            var filters = FilePicker.CreateFileTypes(filter, labels);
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
    public Task TransparentColorHasFourthSlider()
    {
        return Run("<input id=a type=color alpha value='#10203040' style='margin: 0'>", static window =>
        {
            var field = FindField(window);
            window.Click(10, 10);
            var slider = Assert.IsType<Slider>(FindFocusedControl(window));
            var panel = slider.GetVisualAncestors().OfType<StackPanel>().Last();
            var sliders = panel.GetVisualDescendants().OfType<Slider>().ToList();
            Assert.Equal([0x10, 0x20, 0x30, 0x40], sliders.Select(static item => (int)item.Value));
            sliders[3].Value = 0x33;
            Assert.Equal("color(srgb 0.0627451 0.12549 0.188235 / 0.2)", field.Value);
            var code = panel.GetVisualDescendants().OfType<TextBox>().Single();
            Assert.Equal("#10203033", code.Text);

            // The user can also type the number, and leave out the digits for the opacity.
            ChangeText(code, "#00ff0066");
            Assert.Equal("color(srgb 0 1 0 / 0.4)", field.Value);
            Assert.Equal(0x66, sliders[3].Value);
            ChangeText(code, "0000ff");
            Assert.Equal("color(srgb 0 0 1)", field.Value);
            Assert.Equal(byte.MaxValue, sliders[3].Value);
            PressInPopup(slider, Key.Escape);
            Assert.Equal("color(srgb 0.0627451 0.12549 0.188235 / 0.25098)", field.Value);
        });
    }

    [Fact]
    public Task OpaqueFieldHasThreeSliders()
    {
        return Run("<input id=a type=color value='rgb(16 32 48 / 0.5)' style='margin: 0'>", static window =>
        {
            window.Click(10, 10);
            var panel = FindFocusedControl(window).GetVisualAncestors().OfType<StackPanel>().Last();
            Assert.Equal(3, panel.GetVisualDescendants().OfType<Slider>().Count());
            var code = panel.GetVisualDescendants().OfType<TextBox>().Single();
            Assert.Equal("#102030", code.Text);
            ChangeText(code, "#ff000080");
            Assert.Equal("#102030", FindField(window).Value);
            ChangeText(code, "#ff0000");
            Assert.Equal("#ff0000", FindField(window).Value);
        });
    }

    // A usual screen cannot display this color, but only the user can replace it.
    [Fact]
    public Task OpenPopupKeepsPreciseColor()
    {
        const string Value = "color(display-p3 0 1.2 0.123456)";
        return Run($"<input id=a type=color colorspace=display-p3 value='{Value}' style='margin: 0'>", static window =>
        {
            var events = new List<string>();
            var field = FindField(window);
            field.AddEventListener("input", _ => events.Add("input"));
            field.AddEventListener("change", _ => events.Add("change"));
            window.Click(10, 10);
            var slider = FindFocusedControl(window);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Value, field.Value);
            PressInPopup(slider, Key.Enter);
            Assert.Equal(Value, field.Value);
            Assert.Empty(events);
        });
    }

    // The attributes and the value can change while the field is visible.
    [Fact]
    public Task FieldShowsItsColor()
    {
        return Run("<input id=a type=color value=lime style='margin: 0'>", static window =>
        {
            const double X = 25;
            const double Y = 13;
            var field = FindField(window);
            Assert.Equal(Color.FromRgb(0, 0xFF, 0), window.FindPixel(X, Y));
            field.SetAttribute("value", "rgb(0 0 255 / 0)");
            ViewerWindow.DrawFrame();
            Assert.Equal(Color.FromRgb(0, 0, 0xFF), window.FindPixel(X, Y));
            field.AllowsTransparency = true;
            ViewerWindow.DrawFrame();
            Assert.Equal(window.FindPixel(X, 3), window.FindPixel(X, Y));
            field.AllowsTransparency = false;
            field.ColorSpace = "display-p3";
            field.Value = "color(display-p3 1 1 1)";
            ViewerWindow.DrawFrame();
            Assert.Equal(Color.FromRgb(0xFF, 0xFF, 0xFF), window.FindPixel(X, Y));
        });
    }

    [Fact]
    public Task SuggestedColorsReplacePalette()
    {
        const string Markup = "<input id=a type=color list=l style='margin: 0'><datalist id=l><option>#ff0000<option>other<option>LIME</datalist>";
        return Run(Markup, static window =>
        {
            window.Click(10, 10);
            var panel = FindFocusedControl(window).GetVisualAncestors().OfType<StackPanel>().Last();
            var swatches = panel.GetVisualDescendants().OfType<Button>().Where(static button => button.Content is Border).ToList();
            Assert.Equal(2, swatches.Count);
            swatches[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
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

    // The box reports a new text a little later.
    private static void ChangeText(TextBox box, string text)
    {
        box.Text = text;
        Dispatcher.UIThread.RunJobs();
    }

    // The popup can be a window of its own, so the key goes directly to the control.
    private static void PressInPopup(Control control, Key key)
    {
        control.RaiseEvent(new KeyEventArgs { RoutedEvent = Control.KeyDownEvent, Key = key });
        Dispatcher.UIThread.RunJobs();
    }
}
