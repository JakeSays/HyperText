using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.VisualTree;
using HyperText.Controls.Html;
using HyperText.Dom.Elements;
using HyperText.Painting.Loading;
using HyperText.Parsing;

namespace HyperText.Controls.Viewer;

/// <summary>
/// Displays an HTML message. The control uses the width of its container and reports the height
/// that it needs, so it usually is inside of a <see cref="ScrollViewer" />.
/// </summary>
public sealed partial class HtmlViewer : HtmlControl
{
    /// <summary>
    /// Displays a message. The work happens in the background, and the previous message stays
    /// visible until the new one is ready.
    /// </summary>
    /// <param name="markup">The HTML text.</param>
    /// <param name="uri">The URI of the message for relative links, or null.</param>
    /// <returns>Whether the control displays all of the message.</returns>
    public Task<LoadOutcome> Load(string markup, string? uri = null)
    {
        return LoadDocument(_ => Task.FromResult(new DocumentSource(markup)), uri);
    }

    /// <summary>
    /// Displays a message. The work happens in the background, and the previous message stays
    /// visible until the new one is ready.
    /// </summary>
    /// <param name="content">
    /// The bytes of the HTML text. They must not change before the control has finished.
    /// </param>
    /// <param name="encoding">
    /// The encoding from the header of the message, or null. If it is missing, the text itself
    /// decides.
    /// </param>
    /// <param name="uri">The URI of the message for relative links, or null.</param>
    /// <returns>Whether the control displays all of the message.</returns>
    public Task<LoadOutcome> Load(ReadOnlyMemory<byte> content, string? encoding, string? uri = null)
    {
        return LoadDocument(_ => Task.Run(() => new DocumentSource(HtmlDecoder.Decode(content.Span, encoding))), uri);
    }

    /// <summary>Removes the current message, and stops the preparation of another one.</summary>
    public void Clear()
    {
        RemoveDocument();
    }

    private protected override bool ProcessKey(KeyEventArgs e)
    {
        if (CurrentField is not null && Document is { IsFocusVisible: false } document)
        {
            document.ShowFocus();
            UpdatePage();
        }

        if (_fieldEditor is { } editor)
        {
            if (_listPopup is { } suggestions && ProcessSuggestionKey(suggestions, e))
            {
                return true;
            }

            // All other keys produce text, or belong to the input method.
            var leavesText = e.Key is Key.Tab or Key.PageUp or Key.PageDown && editor.CompositionStart is null;
            return ProcessTextKey(editor, e) || (leavesText && (ProcessFocusKey(e) || ProcessScrollKey(e)));
        }

        if (_dateEditor is { } dateEditor && ProcessDateKey(dateEditor, e))
        {
            return true;
        }

        if (CurrentField is SelectElement select)
        {
            if (_listPopup is { } popup)
            {
                return ProcessPopupKey(popup, select, e);
            }

            if (ProcessListKey(select, e))
            {
                return true;
            }

            if (e.Key is Key.Space)
            {
                // Within a word, the space arrives later as text. In all other cases, it must not
                // scroll the message.
                return !_typeAhead.IsActive;
            }
        }

        return ProcessFieldKey(e) || base.ProcessKey(e) || ProcessSelectionKey(e) || ProcessFocusKey(e) || ProcessScrollKey(e);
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

    // A box in the message comes first if the focus is in it, or if the user has clicked it.
    private bool Scroll(Key key, bool isBackward)
    {
        if (FindScrollStart() is { } start && ScrollBoxWithKey(start, key, isBackward))
        {
            return true;
        }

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
