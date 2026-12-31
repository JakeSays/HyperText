using System.Text;

namespace HyperText.Dom;

/// <summary>Text between tags.</summary>
public class Text : CharacterData
{
    /// <summary>Always <c>#text</c>, except for a <see cref="CDataSection" />.</summary>
    public override string NodeName => "#text";

    /// <summary>
    /// The text of this node together with that of all text nodes directly next to it.
    /// </summary>
    public string WholeText
    {
        get
        {
            Node first = this;
            while (first.PreviousSibling is Text previous)
            {
                first = previous;
            }

            var text = new StringBuilder();
            for (var node = first as Text; node is not null; node = node.NextSibling as Text)
            {
                text.Append(node.Data);
            }

            return text.ToString();
        }
    }

    internal Text(Document document, string data)
        : this(NodeKind.Text, document, data)
    {
    }

    private protected Text(NodeKind kind, Document document, string data)
        : base(kind, document, data)
    {
    }

    /// <summary>Splits the node in two. The second part becomes the next sibling.</summary>
    /// <param name="offset">Where the second part starts.</param>
    /// <returns>
    /// The second part. If this node lacks a parent, the second part lacks one too.
    /// </returns>
    /// <exception cref="DomException">The offset is after the end of the text.</exception>
    public Text SplitText(int offset)
    {
        Document.RequireChangeable();
        var oldData = Data;
        var secondData = GetText(offset, Length);
        var second = CreateSimilar(Document, secondData);
        SetDataUnchecked(oldData[..offset]);
        Document.CompleteTextChange(this, offset, secondData, 0);
        if (Document.HasMutationObservers)
        {
            RegisteredObserver.RecordTextChange(this, oldData);
        }

        if (Parent is not null)
        {
            Parent.InsertAllowed(second, NextSibling);
            Document.Ranges.UpdateAfterSplit(this, second, offset);
        }

        Document.Ranges.UpdateAfterTextChange(this, offset, secondData.Length, 0);
        return second;
    }

    private protected virtual Text CreateSimilar(Document document, string data)
    {
        return new Text(document, data);
    }

    private protected sealed override Node CloneAlone(Document document)
    {
        return CreateSimilar(document, Data);
    }
}
