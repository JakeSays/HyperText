using System.Collections.Generic;

namespace HyperText.Editing.Fields;

// The states of a text field that the user can return to
internal sealed class FieldHistory
{
    private readonly List<FieldState> _undoStates = [];
    private readonly Stack<FieldState> _redoStates = [];
    private readonly long _maximumSize;

    // The number of bytes of all states before the current one
    private long _size;

    public bool CanUndo => _undoStates.Count > 0;

    public bool CanRedo => _redoStates.Count > 0;

    public FieldHistory(long maximumSize)
    {
        _maximumSize = maximumSize;
    }

    // Remembers the state before a change. Beyond the limit, the oldest states disappear, but never
    // the last one.
    public void Add(FieldState state)
    {
        _redoStates.Clear();
        Push(state);
    }

    // Returns null if the user has undone all changes already.
    public FieldState? Undo(FieldState current)
    {
        if (!CanUndo)
        {
            return null;
        }

        var state = _undoStates[^1];
        _undoStates.RemoveAt(_undoStates.Count - 1);
        _size -= state.Size;
        _redoStates.Push(current);
        return state;
    }

    // Returns null if the user has not undone anything.
    public FieldState? Redo(FieldState current)
    {
        if (!_redoStates.TryPop(out var state))
        {
            return null;
        }

        Push(current);
        return state;
    }

    public void Clear()
    {
        _undoStates.Clear();
        _redoStates.Clear();
        _size = 0;
    }

    private void Push(FieldState state)
    {
        _undoStates.Add(state);
        _size += state.Size;
        while (_size > _maximumSize && _undoStates.Count > 1)
        {
            _size -= _undoStates[0].Size;
            _undoStates.RemoveAt(0);
        }
    }
}
