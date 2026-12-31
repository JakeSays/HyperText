using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using HyperText.Controls.Fields;
using Xunit;
using Calendar = Avalonia.Controls.Calendar;
using InputElement = HyperText.Dom.Elements.InputElement;

namespace HyperText.Controls.Tests.Viewer;

// Filling out dates and times. The first part of an American date is the month.
public sealed class DateFieldTests
{
    private const string Style = "<style>form { margin: 0 } input { margin: 0; border: 0; padding: 0; vertical-align: top; outline: 0; height: 20px }</style>";

    [Fact]
    public Task DigitsFillParts()
    {
        return Run("<input id=a type=date>", static window =>
        {
            var changeCount = 0;
            FindField(window).AddEventListener("change", _ => changeCount++);
            Select(window);

            // The next part follows as soon as another digit is impossible.
            Type(window, "2");
            Type(window, "14");
            Type(window, "202");
            Assert.Equal("0202-02-14", FindField(window).Value);
            Type(window, "6");
            Assert.Equal("2026-02-14", FindField(window).Value);
            Assert.Equal(4, changeCount);
        });
    }

    [Fact]
    public Task IncompleteDateIsNotValid()
    {
        return Run("<form><input id=a type=date name=a></form>", static window =>
        {
            var submissionCount = 0;
            window.Viewer.FormSubmitted += (_, _) => submissionCount++;
            Select(window);
            Type(window, "0231");
            Assert.Equal("", FindField(window).Value);
            window.Press(Key.Enter);
            Assert.Equal(0, submissionCount);

            // February does not have so many days.
            Type(window, "2026");
            Assert.False(FindField(window).CheckValidity());
            window.Press(Key.Left);
            Type(window, "28");
            Assert.Equal("2026-02-28", FindField(window).Value);
            window.Press(Key.Enter);
            Assert.Equal(1, submissionCount);
            window.Press(Key.Back);
            Assert.Equal("", FindField(window).Value);
            Assert.False(FindField(window).CheckValidity());
        });
    }

    [Fact]
    public Task ArrowsChangeParts()
    {
        return Run("<input id=a type=date value='2026-12-31' min='2025-01-01' max='2027-12-31'>", static window =>
        {
            Select(window);

            // Each part goes on at its other end, and the others stay as they are.
            window.Press(Key.Up);
            Assert.Equal("2026-01-31", FindField(window).Value);
            window.Press(Key.Right);
            window.Press(Key.Down);
            Assert.Equal("2026-01-30", FindField(window).Value);
            window.Press(Key.Right);
            window.Press(Key.Up);
            window.Press(Key.Up);
            Assert.Equal("2025-01-30", FindField(window).Value);
            window.Press(Key.Left);
            window.Press(Key.Left);
            window.Press(Key.Left);
            window.Press(Key.Down);
            Assert.Equal("2025-12-30", FindField(window).Value);
        });
    }

    [Fact]
    public Task TabKeyVisitsParts()
    {
        return Run("<input id=a type=date value='2026-12-31'><input id=b>", static window =>
        {
            Select(window);
            window.Press(Key.Tab);
            window.Press(Key.Tab);
            Type(window, "2030");
            Assert.Equal("2030-12-31", FindField(window).Value);
            window.Press(Key.Tab);
            Assert.Equal("b", window.Viewer.Document!.FocusedElement!.Id);

            // Backward, the last part comes first.
            window.Press(Key.Tab, KeyModifiers.Shift);
            window.Press(Key.Up);
            Assert.Equal("2031-12-31", FindField(window).Value);
            window.Press(Key.Tab, KeyModifiers.Shift);
            window.Press(Key.Down);
            Assert.Equal("2031-12-30", FindField(window).Value);
        });
    }

    [Fact]
    public Task MouseChoosesPart()
    {
        return Run("<input id=a type=date value='2026-12-31' style='font: 20px/20px \"Courier New\", monospace'>", static window =>
        {
            // The month is about 26 pixels wide, and the sign after it 12.
            window.Click(50, 10);
            window.Press(Key.Down);
            Assert.Equal("2026-12-30", FindField(window).Value);
            Assert.NotEqual(Colors.White, window.FindPixel(40, 2));
            Assert.Equal(Colors.White, window.FindPixel(4, 2));
            window.Click(10, 10);
            window.Press(Key.Down);
            Assert.Equal("2026-11-30", FindField(window).Value);
            Assert.Equal(Colors.White, window.FindPixel(40, 2));
        });
    }

    [Fact]
    public Task TimesHaveHalves()
    {
        return Run("<input id=a type=time step=900>", static window =>
        {
            Select(window);
            Type(window, "12");
            window.Press(Key.Up);
            window.Press(Key.Up);
            Assert.Equal("", FindField(window).Value);
            window.Press(Key.Right);
            Type(window, "a");
            Assert.Equal("00:15", FindField(window).Value);
            Type(window, "p");
            Assert.Equal("12:15", FindField(window).Value);
            window.Press(Key.Up);
            Assert.Equal("00:15", FindField(window).Value);
        });
    }

    // The field displays the seconds because of its value, so they must stay when the user changes
    // them to zero.
    [Fact]
    public Task SecondsStay()
    {
        return Run("<input id=a type=time value='10:30:15'>", static window =>
        {
            Select(window);
            window.Press(Key.Right);
            window.Press(Key.Right);
            Type(window, "0");
            Assert.Equal("10:30", FindField(window).Value);
            Type(window, "7");
            Assert.Equal("10:30:07", FindField(window).Value);
        });
    }

    [Fact]
    public Task MonthsHaveNames()
    {
        return Run("<input id=a type=month><input id=b type=week>", static window =>
        {
            Select(window);
            Type(window, "ju");
            window.Press(Key.Right);
            Type(window, "2026");
            Assert.Equal("2026-06", FindField(window).Value);
            window.Press(Key.Left);
            Type(window, "j");
            Assert.Equal("2026-07", FindField(window).Value);
            window.Press(Key.Tab);
            window.Press(Key.Tab);
            Type(window, "9");
            Type(window, "2026");
            Assert.Equal("2026-W09", FindField(window, "b").Value);
        });
    }

    [Fact]
    public Task CalendarChoosesDate()
    {
        return Run("<input id=a type=date value='2026-12-10'>", static window =>
        {
            Select(window);
            window.Press(Key.Space);
            var calendar = FindInPopup<Calendar>(window);
            Assert.Equal(new DateTime(2026, 12, 10), calendar.SelectedDate);
            calendar.SelectedDate = new DateTime(2026, 12, 24);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("2026-12-24", FindField(window).Value);

            // The Escape key returns to the date from before.
            PressInPopup(calendar, Key.Escape);
            Assert.Equal("2026-12-10", FindField(window).Value);
            Assert.True(window.Viewer.IsFocused);
        });
    }

    [Fact]
    public Task CalendarRemovesDate()
    {
        return Run("<input id=a type=date value='2026-12-10'>", static window =>
        {
            Select(window);
            window.Press(Key.F4);
            var panel = FindInPopup<Calendar>(window).GetVisualAncestors().OfType<StackPanel>().Last();
            var button = panel.GetVisualDescendants().OfType<Button>().Single(static button => button.Content is "Clear");
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("", FindField(window).Value);
        });
    }

    // The attribute "step" only allows one day of each week, and the arrow keys skip all others.
    [Theory]
    [InlineData("type=date value='2026-12-10' min='2026-12-03' step=7", "2026-12-17", "2026-12-24")]
    [InlineData("type=date value='2026-12-10' min='2026-12-03' max='2026-12-20' step=7", "2026-12-17", "2026-12-17")]
    [InlineData("type=datetime-local value='2026-12-10T08:00' min='2026-12-03T08:00' step=604800", "2026-12-17T08:00", "2026-12-24T08:00")]
    [InlineData("type=week value='2026-W50' min='2026-W48' step=2", "2026-W52", "2027-W01")]
    public Task CalendarExcludesDays(string attributes, string next, string second)
    {
        return Run($"<input id=a {attributes}>", window =>
        {
            Select(window);
            window.Press(Key.F4);
            var calendar = FindInPopup<Calendar>(window);
            Assert.False(calendar.BlackoutDates.Contains(new DateTime(2026, 12, 10)));
            Assert.Equal(!attributes.Contains("week", StringComparison.Ordinal), calendar.BlackoutDates.Contains(new DateTime(2026, 12, 11)));
            Assert.True(calendar.BlackoutDates.Contains(new DateTime(2026, 12, 14)));
            var key = attributes.Contains("week", StringComparison.Ordinal)
                ? Key.Down
                : Key.Right;
            PressInPopup(calendar, key);
            Assert.Equal(next, FindField(window).Value);
            if (key is Key.Right)
            {
                PressInPopup(calendar, Key.Down);
                Assert.Equal(second, FindField(window).Value);
            }

            PressInPopup(calendar, Key.Escape);
            Assert.True(window.Viewer.IsFocused);
        });
    }

    [Fact]
    public Task CalendarExcludesMonths()
    {
        return Run("<input id=a type=month value='2026-01' min='2026-01' step=3>", static window =>
        {
            Select(window);
            window.Press(Key.F4);
            var calendar = FindInPopup<Calendar>(window);
            var months = calendar.GetVisualDescendants()
                .OfType<CalendarButton>()
                .Where(static button => button.IsEnabled)
                .Select(static button => ((DateTime)button.DataContext!).Month);
            Assert.Equal([1, 4, 7, 10], months);

            // The Enter key does not choose an excluded month either.
            PressInPopup(calendar, Key.Right);
            PressInPopup(calendar, Key.Enter);
            Assert.Equal(CalendarMode.Year, calendar.DisplayMode);
            Assert.Equal("2026-01", FindField(window).Value);
            PressInPopup(calendar, Key.Right);
            PressInPopup(calendar, Key.Right);
            PressInPopup(calendar, Key.Enter);
            Assert.Equal("2026-04", FindField(window).Value);
        });
    }

    // The style of the current part follows the keys, and ends with the focus.
    [Fact]
    public Task CurrentPartHasFocus()
    {
        const string Markup = "<style>input::-webkit-datetime-edit-month-field:focus, input::-webkit-datetime-edit-day-field:focus { background: #0f0 }</style>"
            + "<input id=a type=date value='2026-12-31' style='font: 20px/20px \"Courier New\", monospace'><input>";
        return Run(Markup, static window =>
        {
            const int Month = 10;
            const int Day = 45;
            var color = Color.FromRgb(0, byte.MaxValue, 0);
            Assert.Equal(Colors.White, window.FindPixel(Month, 1));
            Select(window);
            Assert.Equal(color, window.FindPixel(Month, 1));
            Assert.Equal(Colors.White, window.FindPixel(Day, 1));
            window.Press(Key.Right);
            Assert.Equal(Colors.White, window.FindPixel(Month, 1));
            Assert.Equal(color, window.FindPixel(Day, 1));
            window.Press(Key.Right);
            window.Press(Key.Tab);
            Assert.Equal(Colors.White, window.FindPixel(Day, 1));
        });
    }

    [Fact]
    public Task ListsChooseTime()
    {
        return Run("<input id=a type=time step=1800 min='08:00' max='17:30'>", static window =>
        {
            Select(window);
            window.Press(Key.Down, KeyModifiers.Alt);
            var hours = FindInPopup<ListBox>(window);
            var lists = hours.GetVisualAncestors().OfType<StackPanel>().First(static panel => panel.Children.OfType<ListBox>().Any()).Children.OfType<ListBox>().ToList();
            Assert.Equal(["08", "09", "10"], lists[0].Items.Take(3).Select(static item => ((string)item!).Replace(" AM", "").PadLeft(2, '0')));
            Assert.Equal(["00", "30"], lists[1].Items);
            lists[1].SelectedIndex = 1;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("08:30", FindField(window).Value);
            lists[0].SelectedIndex = 9;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("17:30", FindField(window).Value);
        });
    }

    // The order of the parts belongs to the culture that the host chooses.
    [Fact]
    public Task HostChoosesOrder()
    {
        return ViewerWindow.Run("", static async window =>
        {
            window.Viewer.InputEnabled = true;
            window.Viewer.FieldLabels = new FieldLabels { Culture = CultureInfo.GetCultureInfo("de-DE") };
            await window.Viewer.Load(Style + "<input id=a type=date>");
            Dispatcher.UIThread.RunJobs();
            Select(window);
            Type(window, "24.12.2026");
            Assert.Equal("2026-12-24", FindField(window).Value);
        });
    }

    private static Task Run(string markup, Action<ViewerWindow> test)
    {
        return ViewerWindow.Run("", async window =>
        {
            window.Viewer.InputEnabled = true;
            window.Viewer.FieldLabels = new FieldLabels { Culture = CultureInfo.GetCultureInfo("en-US") };
            await window.Viewer.Load("<!DOCTYPE html><style>body { margin: 0 }</style>" + Style + markup);
            Dispatcher.UIThread.RunJobs();
            test(window);
        });
    }

    // Goes to the first field.
    private static void Select(ViewerWindow window)
    {
        window.Viewer.Focus();
        window.Press(Key.Tab);
    }

    // Each letter is an event of its own, as with a keyboard.
    private static void Type(ViewerWindow window, string text)
    {
        foreach (var letter in text)
        {
            window.Type(letter.ToString());
        }
    }

    private static InputElement FindField(ViewerWindow window, string id = "a")
    {
        return (InputElement)window.Viewer.Document!.FindElementById(id)!;
    }

    // The popup has the focus.
    private static TControl FindInPopup<TControl>(ViewerWindow window)
        where TControl : Control
    {
        var focused = (Control)TopLevel.GetTopLevel(window.Viewer)!.FocusManager!.GetFocusedElement()!;
        return focused.GetSelfAndVisualAncestors().OfType<TControl>().First();
    }

    private static void PressInPopup(Control control, Key key)
    {
        control.RaiseEvent(new KeyEventArgs { RoutedEvent = Avalonia.Input.InputElement.KeyDownEvent, Key = key });
        Dispatcher.UIThread.RunJobs();
    }
}
