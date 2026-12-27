using System;
using Avalonia;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Std.Html.Controls.Messages;
using Std.Html.Dom;
using Std.Html.Editing.Carets;
using Std.Html.Editing.Content;
using Std.Html.Layout.Positions;
using Std.Html.Painting.Display;
using Std.Html.Painting.Geometry;
using Std.Html.Painting.Pages;

namespace Std.Html.Controls.Editor;

// The caret
public sealed partial class HtmlEditor
{
    // Usual on all platforms
    private static readonly TimeSpan BlinkInterval = TimeSpan.FromMilliseconds(530);

    private DispatcherTimer? _blinkTimer;

    // The caret on the current page, or null if it is not visible or the selection is not empty.
    private DisplayList? _caretList;
    private Rect _caretBounds;

    // The caret at the place where the user would drop something, or null
    private DisplayList? _dropList;

    // After an edit, the new place of the caret is only known after the layout.
    private bool _showsCaretAfterLayout;

    private protected override DomPosition? FindSelectablePosition(Point point, bool isStart)
    {
        if (CreateMover() is not { } mover || FindHit(point)?.FindPosition() is not { } position)
        {
            return null;
        }

        var caret = mover.CreatePosition(position, FindPlace(point));
        RememberCaret(caret);
        return caret.Position;
    }

    // The control only displays an arrow where the user can click something.
    private protected override Cursor? FindCursor(PageHit hit, KeyModifiers modifiers)
    {
        return ActivatesLinks(modifiers)
            ? base.FindCursor(hit, modifiers)
            : PageCursors.Create(StandardCursorType.Ibeam);
    }

    private protected override ContentTree? FindContentTree()
    {
        return _editor?.Session.Tree;
    }

    // Finds the caret on the page, and draws it if the user should see it.
    private void UpdateCaret()
    {
        _caretList = null;
        if (CurrentPage is { } page && FindCaret() is { } caret && CreateFinder()?.Find(caret) is { } place)
        {
            var marks = new PageMarks();
            marks.SetCaret(place.Box.Node, place.Rect);
            var color = FindColor(page, place);
            _caretList = PaintMarks(page, marks, color);
            _caretBounds = FindBounds(place.PageRect);
        }

        UpdatePicture();
        ShowBlinkingCaret(true);
        _inputClient.ReportCaret();
    }

    // The caret has the color of the text around it, as it is on the screen.
    private static Color FindColor(RenderedPage page, CaretPlace place)
    {
        const float Maximum = 255;
        var style = place.Style;
        var center = PaintRect.FromExactRect(place.PageRect).Center;
        var channels = page.FindTextColor(PaintColor.Create(style.Resolve(style.Text.Color)), center).Channels;
        return Color.FromArgb(byte.MaxValue, ToByte(channels.X), ToByte(channels.Y), ToByte(channels.Z));

        static byte ToByte(float value)
        {
            return (byte)MathF.Round(Math.Clamp(value, 0, 1) * Maximum);
        }
    }

    private protected override void ShowCaret()
    {
        if (_caretList is not null)
        {
            BringCaretIntoView(_caretBounds);
        }
    }

    // After every action, the caret is visible at first, so that the user sees where it is.
    private void RestartBlinking()
    {
        UpdateCaret();
        if (!IsFocused)
        {
            StopBlinking();
            return;
        }

        if (_blinkTimer is null)
        {
            _blinkTimer = new DispatcherTimer { Interval = BlinkInterval };
            _blinkTimer.Tick += (_, _) => ShowBlinkingCaret(TopList is null);
        }

        _blinkTimer.Stop();
        _blinkTimer.Start();
    }

    private void StopBlinking()
    {
        _blinkTimer?.Stop();
        ShowBlinkingCaret(false);
    }

    private void ShowBlinkingCaret(bool isVisible)
    {
        if (_dropList is not null)
        {
            // The place for the dragged content is more important, and does not blink.
            TopList = _dropList;
            return;
        }

        var isCollapsed = Document?.Selection.IsCollapsed is true;
        TopList = isVisible && isCollapsed && IsFocused
            ? _caretList
            : null;
    }
}
