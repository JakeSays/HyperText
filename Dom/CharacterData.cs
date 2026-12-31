using System;

namespace HyperText.Dom;

/// <summary>
/// A node whose content is a string: text, a comment or a processing instruction.
/// </summary>
public abstract class CharacterData : Node
{
    private string _data;

    /// <summary>The content, with character references already replaced.</summary>
    public string Data
    {
        get => _data;
        set => ReplaceText(0, Length, value);
    }

    /// <summary>The number of UTF-16 code units in <see cref="Data" />.</summary>
    public int Length => Data.Length;

    /// <summary>The same as <see cref="Data" />.</summary>
    public sealed override string? NodeValue
    {
        get => Data;
        set => Data = value ?? "";
    }

    private protected CharacterData(NodeKind kind, Document document, string data)
        : base(kind, document)
    {
        _data = data;
    }

    /// <summary>Returns the number of UTF-16 code units.</summary>
    /// <returns>The value of <see cref="Length" />.</returns>
    public sealed override int GetLength()
    {
        return Length;
    }

    /// <summary>Returns a part of the text.</summary>
    /// <param name="offset">Where the part starts.</param>
    /// <param name="count">
    /// The length of the part. A larger number stands for the rest of the text.
    /// </param>
    /// <returns>The part.</returns>
    /// <exception cref="DomException">The offset is after the end of the text.</exception>
    public string GetText(int offset, int count)
    {
        var length = GetPartLength(offset, count);
        return Data.Substring(offset, length);
    }

    /// <summary>Adds text at the end.</summary>
    /// <param name="text">The text.</param>
    public void AppendText(string text)
    {
        ReplaceText(Length, 0, text);
    }

    /// <summary>Inserts text.</summary>
    /// <param name="offset">Where to insert.</param>
    /// <param name="text">The text.</param>
    /// <exception cref="DomException">The offset is after the end of the text.</exception>
    public void InsertText(int offset, string text)
    {
        ReplaceText(offset, 0, text);
    }

    /// <summary>Removes a part of the text.</summary>
    /// <param name="offset">Where the part starts.</param>
    /// <param name="count">
    /// The length of the part. A larger number stands for the rest of the text.
    /// </param>
    /// <exception cref="DomException">The offset is after the end of the text.</exception>
    public void DeleteText(int offset, int count)
    {
        ReplaceText(offset, count, "");
    }

    /// <summary>
    /// Puts text in place of a part of the text. Live ranges after this part move along.
    /// </summary>
    /// <param name="offset">Where the part starts.</param>
    /// <param name="count">
    /// The length of the part. A larger number stands for the rest of the text.
    /// </param>
    /// <param name="text">The new text.</param>
    /// <exception cref="DomException">The offset is after the end of the text.</exception>
    public void ReplaceText(int offset, int count, string text)
    {
        Document.RequireChangeable();
        var length = GetPartLength(offset, count);
        var oldData = Data;
        SetDataUnchecked(string.Concat(oldData.AsSpan(0, offset), text, oldData.AsSpan(offset + length)));
        Document.Ranges.UpdateAfterTextChange(this, offset, length, text.Length);
        Document.CompleteTextChange(this, offset, oldData.Substring(offset, length), text.Length);
        if (Document.HasMutationObservers)
        {
            RegisteredObserver.RecordTextChange(this, oldData);
        }
    }

    // For the parser and for new nodes, which nothing observes.
    internal void SetDataUnchecked(string data)
    {
        _data = data;
    }

    private protected override bool HasEqualContent(Node other)
    {
        return base.HasEqualContent(other) && ((CharacterData)other).Data == Data;
    }

    private int GetPartLength(int offset, int count)
    {
        if (offset < 0 || offset > Length)
        {
            throw new DomException(DomErrorKind.IndexSize, $"The offset {offset} is outside of the text.");
        }

        // The standard treats a negative number as a very large one.
        var rest = Length - offset;
        return count < 0
            ? rest
            : Math.Min(count, rest);
    }
}
