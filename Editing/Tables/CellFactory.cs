using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;

namespace HyperText.Editing.Tables;

// Creates empty cells that look like others.
internal sealed class CellFactory
{
    private readonly EditSession _session;

    public CellFactory(EditSession session)
    {
        _session = session;
    }

    // The new cell covers as many rows and columns as the old one.
    public TableCellElement Create(GridCell model)
    {
        var cell = (TableCellElement)StructureEditor.CloneEmpty(model.Element);
        Node line = _session.Document.CreateElement(HtmlTag.Br);
        if (_session.Paragraphs.FindFirstIn(model.Element) is { } paragraph && _session.Tree.FindFrame(paragraph.Block) == model.Element)
        {
            var leaf = paragraph.Leaves.Count > 0
                ? paragraph.Leaves[0]
                : paragraph.Break;
            for (var element = leaf?.ParentElement; element is not null && element != model.Element; element = element.ParentElement)
            {
                if (IsLook(element))
                {
                    var wrapper = StructureEditor.CloneEmpty(element);
                    wrapper.AppendChild(line);
                    line = wrapper;
                }
            }
        }

        cell.AppendChild(line);
        return cell;
    }

    // Whether an element only decides about the look of the text in it.
    private bool IsLook(Element element)
    {
        return _session.Tree.Classify(element) is ContentKind.Inline
            ? element is not AnchorElement
            : element is DivElement or ParagraphElement or HeadingElement && !DocumentParts.IsPart(element);
    }
}
