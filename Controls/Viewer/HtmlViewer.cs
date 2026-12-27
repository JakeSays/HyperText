using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.VisualTree;
using Std.Html.Controls.Messages;
using Std.Html.Parsing;

namespace Std.Html.Controls.Viewer;

/// <summary>
/// Displays an HTML message. The control uses the width of its container and reports the height that it needs, so it usually is
/// inside of a <see cref="ScrollViewer" />.
/// </summary>
public sealed partial class HtmlViewer : MessageControl
{
    /// <summary>
    /// Displays a message. The work happens in the background, and the previous message stays visible until the new one is ready.
    /// </summary>
    /// <param name="markup">The HTML text.</param>
    /// <param name="address">The address of the message for relative links, or null.</param>
    /// <returns>Whether the control displays all of the message.</returns>
    public Task<LoadOutcome> Load(string markup, string? address = null)
    {
        return LoadMessage(_ => Task.FromResult(new MessageSource(markup)), address);
    }

    /// <summary>
    /// Displays a message. The work happens in the background, and the previous message stays visible until the new one is ready.
    /// </summary>
    /// <param name="content">The bytes of the HTML text. They must not change before the control has finished.</param>
    /// <param name="charset">
    /// The encoding from the header of the message, or null. If it is missing, the text itself decides.
    /// </param>
    /// <param name="address">The address of the message for relative links, or null.</param>
    /// <returns>Whether the control displays all of the message.</returns>
    public Task<LoadOutcome> Load(ReadOnlyMemory<byte> content, string? charset, string? address = null)
    {
        return LoadMessage(_ => Task.Run(() => new MessageSource(HtmlDecoder.Decode(content.Span, charset).Text)), address);
    }

    /// <summary>Removes the current message, and stops the preparation of another one.</summary>
    public void Clear()
    {
        RemoveMessage();
    }

    private protected override bool ProcessKey(KeyEventArgs e)
    {
        return base.ProcessKey(e) || ProcessSelectionKey(e) || ProcessLinkKey(e) || ProcessScrollKey(e);
    }

    // Moves the end of the selection. If nothing is selected, it starts where the user clicked.
    private bool ProcessSelectionKey(KeyEventArgs e)
    {
        if (this.GetPlatformSettings()?.HotkeyConfiguration is not { } shortcuts
            || Document?.Selection.Anchor is null
            || FindMovement(shortcuts, e, out var extendsSelection) is not { } movement
            || !extendsSelection)
        {
            return false;
        }

        MoveCaret(movement, true);
        return true;
    }

    private bool ProcessScrollKey(KeyEventArgs e)
    {
        return e.KeyModifiers switch
        {
            KeyModifiers.None => Scroll(e.Key, false),
            KeyModifiers.Shift => Scroll(e.Key, true),
            _ => false,
        };
    }

    private bool Scroll(Key key, bool isBackward)
    {
        var direction = key is Key.Left or Key.Right
            ? Orientation.Horizontal
            : Orientation.Vertical;
        if (FindScroller(direction) is not { } scroller)
        {
            return false;
        }

        Action? action = key switch
        {
            Key.Space when isBackward => scroller.PageUp,
            Key.Space => scroller.PageDown,
            _ when isBackward => null,
            Key.Up => scroller.LineUp,
            Key.Down => scroller.LineDown,
            Key.Left => scroller.LineLeft,
            Key.Right => scroller.LineRight,
            Key.PageUp => scroller.PageUp,
            Key.PageDown => scroller.PageDown,
            Key.Home => scroller.ScrollToHome,
            Key.End => scroller.ScrollToEnd,
            _ => null,
        };
        action?.Invoke();
        return action is not null;
    }
}
