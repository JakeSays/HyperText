using System;

namespace HyperText.Dom;

// The nodes of a live collection in their order. The last position is kept until the next change of the document, so a
// loop with an index does not start from the beginning each time.
internal abstract class LiveSequence
{
    private Document? _document;
    private long _changeCount;
    private Node? _current;
    private int _currentIndex;

    // -1 if the nodes have not been counted since the last change.
    private int _count;

    public ContainerNode Root { get; }

    public int Count
    {
        get
        {
            Refresh();
            if (_count < 0)
            {
                FindFromCurrent(int.MaxValue);
            }

            return _count;
        }
    }

    protected LiveSequence(ContainerNode root)
    {
        Root = root;
    }

    // The result is null if the index is outside of the collection.
    public Node? Find(int index)
    {
        Refresh();
        if (index < 0 || (_count >= 0 && index >= _count))
        {
            return null;
        }

        if (_current is not null && index < _currentIndex)
        {
            if (index < _currentIndex - index)
            {
                _current = null;
            }
            else
            {
                return FindBeforeCurrent(index);
            }
        }

        return FindFromCurrent(index);
    }

    // Null stands for the place before the first node.
    protected abstract Node? FindNext(Node? node);

    protected abstract Node? FindPrevious(Node node);

    private void Refresh()
    {
        if (_document == Root.Document && _changeCount == _document.ChangeCount)
        {
            return;
        }

        _document = Root.Document;
        _changeCount = _document.ChangeCount;
        _current = null;
        _count = -1;
    }

    private Node? FindFromCurrent(int index)
    {
        if (_current is null)
        {
            _current = FindNext(null);
            _currentIndex = 0;
            if (_current is null)
            {
                _count = 0;
                return null;
            }
        }

        while (_currentIndex < index)
        {
            var next = FindNext(_current);
            if (next is null)
            {
                _count = _currentIndex + 1;
                return null;
            }

            _current = next;
            _currentIndex++;
        }

        return _current;
    }

    private Node? FindBeforeCurrent(int index)
    {
        while (_currentIndex > index)
        {
            _current = FindPrevious(_current!) ?? throw new InvalidOperationException("A change of the collection was not reported.");
            _currentIndex--;
        }

        return _current;
    }
}
