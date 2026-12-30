using System.Collections;
using System.Collections.Generic;

namespace HyperText.Dom.Events;

/// <summary>The texts and files of a <see cref="DataTransfer" />.</summary>
public sealed class DataTransferItemList : IEnumerable<DataTransferItem>
{
    private readonly DataTransfer _owner;
    private readonly List<DataTransferItem> _items = [];

    /// <summary>The number of items.</summary>
    public int Count => _items.Count;

    /// <summary>Returns an item by its position.</summary>
    /// <param name="index">The position, starting at 0.</param>
    /// <returns>The item, or null if the position is outside of the list.</returns>
    public DataTransferItem? this[int index] => index >= 0 && index < _items.Count
        ? _items[index]
        : null;

    internal DataTransferItemList(DataTransfer owner)
    {
        _owner = owner;
    }

    /// <summary>Adds a text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="mediaType">Its format, such as <c>text/html</c>.</param>
    /// <returns>The new item, or null if the content cannot be changed anymore.</returns>
    /// <exception cref="DomException">The list already contains a text in this format.</exception>
    public DataTransferItem? Add(string text, string mediaType)
    {
        if (!_owner.IsChangeable)
        {
            return null;
        }

        var type = AsciiLetters.ToLower(mediaType);
        if (FindText(type) is not null)
        {
            throw new DomException(DomErrorKind.NotSupported, $"The list already contains a text with the type '{type}'.");
        }

        var item = new DataTransferItem(_owner, text, type);
        _items.Add(item);
        return item;
    }

    /// <summary>Adds a file.</summary>
    /// <param name="file">The file.</param>
    /// <returns>The new item, or null if the content cannot be changed anymore.</returns>
    public DataTransferItem? Add(HostFile file)
    {
        if (!_owner.IsChangeable)
        {
            return null;
        }

        var item = new DataTransferItem(_owner, file);
        _items.Add(item);
        return item;
    }

    /// <summary>Removes an item. If the position is outside of the list, nothing happens.</summary>
    /// <param name="index">The position, starting at 0.</param>
    /// <exception cref="DomException">The content cannot be changed anymore.</exception>
    public void RemoveAt(int index)
    {
        if (!_owner.IsChangeable)
        {
            throw new DomException(DomErrorKind.InvalidState, "The content cannot be changed anymore.");
        }

        if (index >= 0 && index < _items.Count)
        {
            _items.RemoveAt(index);
        }
    }

    /// <summary>Removes all items, if the content can still be changed.</summary>
    public void Clear()
    {
        if (_owner.IsChangeable)
        {
            _items.Clear();
        }
    }

    /// <summary>Lists the items.</summary>
    /// <returns>An enumerator.</returns>
    public IEnumerator<DataTransferItem> GetEnumerator()
    {
        return _items.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    internal DataTransferItem? FindText(string mediaType)
    {
        return _items.Find(item => item.Kind is DataTransferItemKind.Text && item.MediaType == mediaType);
    }

    // Null means all formats. Files stay.
    internal void RemoveTexts(string? mediaType)
    {
        _items.RemoveAll(item => item.Kind is DataTransferItemKind.Text && (mediaType is null || item.MediaType == mediaType));
    }
}
