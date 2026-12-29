using System;
using Avalonia.Media;
using Avalonia.Threading;
using Std.Html.Css;
using Std.Html.Css.Colors;
using Std.Html.Css.Values;
using Std.Html.Editing.Carets;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Positions;
using Std.Html.Painting.Display;
using Std.Html.Painting.Geometry;
using Std.Html.Painting.Pages;
using Std.Html.Style;

namespace Std.Html.Controls.Messages;

// The caret of the editor or of a text field. It appears and disappears again and again.
internal sealed class BlinkingCaret
{
    // How much a caret with the size of a letter covers this letter, as in Chrome
    private const byte BlockAlpha = 128;

    // Usual on all platforms
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(530);

    private readonly DispatcherTimer _timer = new() { Interval = Interval };
    private readonly Action _update;

    // Whether the caret disappears for a moment again and again, which is usual.
    private bool _isBlinking = true;
    private bool _isShown;

    // The caret on the current page, or null if it is outside of it
    public DisplayList? List { get; private set; }

    // The same, but null while the caret is not visible for a moment
    public DisplayList? VisibleList => _isShown
        ? List
        : null;

    // The last place on the page. The window of an input method stays there if the caret is not on the page anymore.
    public PhysicalRect PageRect { get; private set; }

    // The block around the caret
    public LayoutNode? Node { get; private set; }

    // The action runs after each change.
    public BlinkingCaret(Action update)
    {
        _update = update;
        _timer.Tick += (_, _) => Show(!_isShown || !_isBlinking);
    }

    // The usual color of the caret is that of the text around it, as it is on the screen.
    public static Color FindColor(RenderedPage page, CaretPlace place)
    {
        const float Maximum = 255;
        var style = place.Style;
        var center = PaintRect.FromExactRect(place.PageRect).Center;
        var ownColor = HasOwnColor(style)
            ? CssColorComputer.FindColor(style.User.CaretColor, style.TextColor)
            : null;
        var color = page.FindTextColor(PaintColor.Create(ownColor ?? style.TextColor), center);
        var channels = color.Channels;
        return Color.FromArgb(ToByte(color.Alpha), ToByte(channels.X), ToByte(channels.Y), ToByte(channels.Z));

        static byte ToByte(float value)
        {
            return (byte)MathF.Round(Math.Clamp(value, 0, 1) * Maximum);
        }
    }

    // Draws the caret at another place, or removes it if the place is null.
    public void Move(RenderedPage? page, CaretPlace? place, bool isComposing)
    {
        List = null;
        if (page is not null && place is not null)
        {
            // While the user composes a letter, the usual caret does not hide any part of it.
            var user = place.Style.User;
            var shape = isComposing
                ? CssValueKeyword.Bar
                : user.CaretShape;
            var hasBlock = shape is CssValueKeyword.Block;
            var hasOwnColor = HasOwnColor(place.Style);
            var marks = new PageMarks();
            marks.SetCaret(place.Box.Node, CaretShapes.Find(place, shape), hasBlock && hasOwnColor);
            var color = FindColor(page, place);
            if (hasBlock && !hasOwnColor)
            {
                color = Color.FromArgb(BlockAlpha, color.R, color.G, color.B);
            }

            List = MessageControl.PaintMarks(page, marks, color);
            PageRect = place.PageRect;
            Node = place.Box.Node;
            _isBlinking = user.CaretAnimation is not CssValueKeyword.Manual;
        }

        Show(true);
    }

    // After every action, the caret is visible at first, so that the user sees where it is.
    public void Restart()
    {
        _timer.Stop();
        _timer.Start();
        Show(true);
    }

    public void Stop()
    {
        _timer.Stop();
        Show(false);
    }

    private static bool HasOwnColor(ComputedStyle style)
    {
        return style.User.CaretColor is not CssKeywordValue { Keyword: CssValueKeyword.Auto };
    }

    private void Show(bool isShown)
    {
        _isShown = isShown;
        _update();
    }
}
