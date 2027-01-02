using System;
using System.Collections.Generic;
using HyperText.Dom;

namespace HyperText.Editing.History;

// Runs changes of a document, and can reverse and repeat them. The steps keep the nodes themselves,
// so a document has only one history.
internal sealed class EditHistory : IDisposable
{
    // Usual for a long message with a lot of typing. Images stay outside the document.
    public const long DefaultMaximumSize = 50_000_000;

    // After a longer pause, typing starts a new step.
    private static readonly TimeSpan TypingPause = TimeSpan.FromSeconds(3);

    private readonly Document _document;
    private readonly ChangeRecorder _recorder = new();
    private readonly TimeProvider _clock;
    private readonly long _maximumSize;
    private readonly HostHistory? _host;

    // The steps in their order, and the number of those that are not reversed at the moment
    private readonly List<EditStep> _steps = [];
    private int _position;

    // The position at which the host saved the message, or -1 if the user cannot go back there
    // anymore.
    private int _savedPosition;

    // Changes that never become a part of the history, for example a text that the user has not
    // confirmed yet
    private EditStep? _provisionalStep;

    private long _size;
    private int _depth;
    private bool _canJoin;
    private long _lastChangeTime;

    // The kind of the last step that the host was notified of
    private EditStepKind _lastKind;

    public bool CanUndo => _host?.CanUndo ?? _position > 0;

    public bool CanRedo => _host?.CanRedo ?? _position < _steps.Count;

    // Whether the document is different from the one that the host saved.
    public bool IsModified => _position != _savedPosition;

    // Whether a command is running.
    public bool IsRunning => _depth > 0;

    public bool HasProvisionalChanges => _provisionalStep is not null;

    // If the host has a history of its own, this one only notifies it of each step.
    public EditHistory(Document document, long maximumSize = DefaultMaximumSize, TimeProvider? clock = null, HostHistory? host = null)
    {
        _host = host;
        _document = document;
        _maximumSize = maximumSize;
        _clock = clock ?? TimeProvider.System;
        _recorder.ForeignChange += Clear;
        document.AddObserver(_recorder);
    }

    public void Dispose()
    {
        _document.RemoveObserver(_recorder);
    }

    // Runs an action as one step. If it fails, the document is the same as before. An action inside
    // another one belongs to it.
    public void Run(EditStepKind kind, Action action)
    {
        if (_depth > 0)
        {
            action();
            return;
        }

        RemoveProvisionalChanges();
        var isStep = kind is not EditStepKind.Preparation || _steps.Count > 0;
        if (Record(kind, action) is { Changes.Count: > 0 } step && isStep)
        {
            Add(step);
        }
    }

    // Runs an action whose changes stay until the next action or the next step. They replace the
    // previous ones of this kind.
    public void RunProvisionally(Action action)
    {
        RemoveProvisionalChanges();
        _provisionalStep = Record(EditStepKind.Command, action);
    }

    public void RemoveProvisionalChanges()
    {
        if (_provisionalStep is { } step)
        {
            _provisionalStep = null;
            Reverse(step);
        }
    }

    // Collects the changes of an action. If it fails, it does not change anything.
    private EditStep Record(EditStepKind kind, Action action)
    {
        var changes = new List<EditChange>();
        var before = SelectionState.Create(_document.Selection);
        _depth++;
        _recorder.Start(changes);
        var isComplete = false;
        try
        {
            action();
            isComplete = true;
        }
        finally
        {
            _depth--;
            _recorder.Stop();
            if (!isComplete)
            {
                Reverse(new EditStep(kind, changes, before, before));
            }
        }

        return new EditStep(kind, changes, before, SelectionState.Create(_document.Selection));
    }

    // The next change starts a step of its own, for example because the caret moved.
    public void EndStep()
    {
        _canJoin = false;
    }

    public void MarkSaved()
    {
        _savedPosition = _position;
        _canJoin = false;
    }

    public void Undo()
    {
        RemoveProvisionalChanges();
        if (!CanUndo || IsRunning)
        {
            return;
        }

        if (_host is not null)
        {
            _canJoin = false;
            _host.Undo();
        }
        else
        {
            _position--;
            _canJoin = false;
            Reverse(_steps[_position]);
        }
    }

    public void Redo()
    {
        RemoveProvisionalChanges();
        if (!CanRedo || IsRunning)
        {
            return;
        }

        if (_host is not null)
        {
            _canJoin = false;
            _host.Redo();
            return;
        }

        var step = _steps[_position];
        _position++;
        _canJoin = false;
        _recorder.IsPaused = true;
        try
        {
            step.Redo();
        }
        finally
        {
            _recorder.IsPaused = false;
        }

        step.SelectionAfter.Restore(_document.Selection);
    }

    public void Clear()
    {
        _provisionalStep = null;
        _steps.Clear();
        _savedPosition = IsModified
            ? -1
            : 0;
        _position = 0;
        _size = 0;
        _canJoin = false;
    }

    private void Reverse(EditStep step)
    {
        _recorder.IsPaused = true;
        try
        {
            step.Undo();
        }
        finally
        {
            _recorder.IsPaused = false;
        }

        step.SelectionBefore.Restore(_document.Selection);
    }

    private void Add(EditStep step)
    {
        if (_host is not null)
        {
            NotifyHost(step);
            return;
        }

        // The steps that were reversed do not fit anymore.
        for (var i = _position; i < _steps.Count; i++)
        {
            _size -= _steps[i].Size;
        }

        _steps.RemoveRange(_position, _steps.Count - _position);
        if (_savedPosition > _position)
        {
            _savedPosition = -1;
        }

        var isInTime = IsInTime();
        _size += step.Size;
        if (_canJoin && isInTime && _position > 0 && _steps[^1].Kind == step.Kind)
        {
            _steps[^1].Join(step);
        }
        else
        {
            _steps.Add(step);
            _position++;
        }

        _canJoin = CanBeJoined(step.Kind);
        RemoveOldSteps();
    }

    private void NotifyHost(EditStep step)
    {
        var joinsPrevious = IsInTime() && _canJoin && _lastKind == step.Kind;
        _canJoin = CanBeJoined(step.Kind);
        _lastKind = step.Kind;
        _host!.AddStep(joinsPrevious);
    }

    // Whether the last change was only a short time ago.
    private bool IsInTime()
    {
        var now = _clock.GetTimestamp();
        var isInTime = _clock.GetElapsedTime(_lastChangeTime, now) < TypingPause;
        _lastChangeTime = now;
        return isInTime;
    }

    private static bool CanBeJoined(EditStepKind kind)
    {
        return kind is EditStepKind.Typing or EditStepKind.DeletingBackward or EditStepKind.DeletingForward;
    }

    // The last step always stays, even if it is very large.
    private void RemoveOldSteps()
    {
        var count = 0;
        while (_size > _maximumSize && count < _steps.Count - 1)
        {
            _size -= _steps[count].Size;
            count++;
        }

        if (count > 0)
        {
            _steps.RemoveRange(0, count);
            _position -= count;
            _savedPosition = _savedPosition >= count
                ? _savedPosition - count
                : -1;
        }
    }
}
