using System;
using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Painting.Loading;
using HyperText.Parsing;
using HyperText.Ui.Common.Fields;
using HyperText.Ui.Common.Hosting;
using HyperText.Ui.Common.Html;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Viewer;

// The behavior of a control that displays an HTML document, together with its form fields
internal sealed partial class ViewerController : HtmlController
{
    public ViewerController(ControllerHost host)
        : base(host)
    {
        _problemMessage = new ProblemMessage(host);
        _fieldCaret = new BlinkingCaret(host, UpdateTopList);
        _fieldDragTimer = host.CreateTimer(DragInterval);
        _fieldDragTimer.Tick += ContinueTextDragOutside;
        _stepTimer = host.CreateTimer();
        _stepTimer.Tick += RepeatStep;
        _dropScroller = new EdgeScroller(host);
        _dropScroller.Scrolled += UpdateDropPlace;
    }

    public Task<LoadOutcome> Load(string markup, string? uri = null)
    {
        return LoadDocument(_ => Task.FromResult(new DocumentSource(markup)), uri);
    }

    public Task<LoadOutcome> Load(ReadOnlyMemory<byte> content, string? encoding, string? uri = null)
    {
        return LoadDocument(_ => Task.Run(() => new DocumentSource(HtmlDecoder.Decode(content.Span, encoding))), uri);
    }

    public Task<LoadOutcome> Load(Document document, string? uri = null, bool keepsFiles = false)
    {
        return LoadHostDocument(document, uri, keepsFiles);
    }

    public void Clear()
    {
        RemoveDocument();
    }

    protected override bool ProcessKey(KeyInput keyInput)
    {
        if (CurrentField is not null && Document is { IsFocusVisible: false } document)
        {
            document.ShowFocus();
            UpdatePage();
        }

        if (_fieldEditor is { } editor)
        {
            if (_listPopup is { } suggestions && ProcessSuggestionKey(suggestions, keyInput))
            {
                return true;
            }

            // All other keys produce text, or belong to the input method.
            var leavesText = keyInput.Key is InputKey.Tab or InputKey.PageUp or InputKey.PageDown && editor.CompositionStart is null;
            return ProcessTextKey(editor, keyInput) || (leavesText && (ProcessFocusKey(keyInput) || ProcessScrollKey(keyInput)));
        }

        if (_dateEditor is { } dateEditor && ProcessDateKey(dateEditor, keyInput))
        {
            return true;
        }

        if (CurrentField is SelectElement select)
        {
            if (_listPopup is { } popup)
            {
                return ProcessPopupKey(popup, select, keyInput);
            }

            if (ProcessListKey(select, keyInput))
            {
                return true;
            }

            if (keyInput.Key is InputKey.Space)
            {
                // Within a word, the space arrives later as text. In all other cases, it must not
                // scroll the message.
                return !_typeAhead.IsActive;
            }
        }

        return ProcessFieldKey(keyInput)
            || base.ProcessKey(keyInput)
            || ProcessSelectionKey(keyInput)
            || ProcessFocusKey(keyInput)
            || ProcessScrollKey(keyInput);
    }

    // Moves the end of the selection. If nothing is selected, it starts where the user clicked.
    private bool ProcessSelectionKey(KeyInput keyInput)
    {
        if (Document?.Selection.Anchor is null
            || FindMovement(Host.Shortcuts, keyInput, out var extendsSelection) is not { } movement
            || !extendsSelection)
        {
            return false;
        }

        MoveCaret(movement, true);
        return true;
    }

    private bool ProcessScrollKey(KeyInput keyInput)
    {
        return keyInput.Modifiers switch
        {
            InputModifiers.None => Scroll(keyInput.Key, false),
            InputModifiers.Shift => Scroll(keyInput.Key, true),
            _ => false,
        };
    }

    // A box in the message comes first if the focus is in it, or if the user has clicked it.
    private bool Scroll(InputKey key, bool isBackward)
    {
        if (FindScrollStart() is { } start && ScrollBoxWithKey(start, key, isBackward))
        {
            return true;
        }

        var axis = key is InputKey.Left or InputKey.Right
            ? ScrollAxis.Horizontal
            : ScrollAxis.Vertical;
        ScrollStep? step = key switch
        {
            InputKey.Space when isBackward => ScrollStep.PageUp,
            InputKey.Space => ScrollStep.PageDown,
            _ when isBackward => null,
            InputKey.Up => ScrollStep.LineUp,
            InputKey.Down => ScrollStep.LineDown,
            InputKey.Left => ScrollStep.LineLeft,
            InputKey.Right => ScrollStep.LineRight,
            InputKey.PageUp => ScrollStep.PageUp,
            InputKey.PageDown => ScrollStep.PageDown,
            InputKey.Home => ScrollStep.Start,
            InputKey.End => ScrollStep.End,
            _ => null,
        };
        if (step is not { } movement || Host.FindScrollArea(axis) is not { } scroller)
        {
            return false;
        }

        scroller.Move(movement);
        return true;
    }
}
