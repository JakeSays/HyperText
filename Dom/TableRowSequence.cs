using HyperText.Dom.Elements;

namespace HyperText.Dom;

// The rows of a table in the order of the HTML Standard: those of the heads come first and those of
// the feet last, no matter where these are in the tree. Rows directly inside of the table are
// between them.
internal sealed class TableRowSequence : LiveSequence
{
    private const int HeadPhase = 0;
    private const int BodyPhase = 1;
    private const int FootPhase = 2;

    public TableRowSequence(TableElement table)
        : base(table)
    {
    }

    protected override Node? FindNext(Node? node)
    {
        if (node is null)
        {
            return FindForward(HeadPhase, Root.FirstChild);
        }

        if (node.Parent == Root)
        {
            return FindForward(BodyPhase, node.NextSibling);
        }

        var section = (TableSectionElement)node.Parent!;
        return FindRowForward(node.NextSibling) ?? FindForward(GetPhase(section), section.NextSibling);
    }

    protected override Node? FindPrevious(Node node)
    {
        if (node.Parent == Root)
        {
            return FindBackward(BodyPhase, node.PreviousSibling);
        }

        var section = (TableSectionElement)node.Parent!;
        return FindRowBackward(node.PreviousSibling) ?? FindBackward(GetPhase(section), section.PreviousSibling);
    }

    private static int GetPhase(TableSectionElement section)
    {
        return section.Tag switch
        {
            HtmlTag.Thead => HeadPhase,
            HtmlTag.Tfoot => FootPhase,
            _ => BodyPhase,
        };
    }

    private static Node? FindRowForward(Node? node)
    {
        while (node is not null and not TableRowElement)
        {
            node = node.NextSibling;
        }

        return node;
    }

    private static Node? FindRowBackward(Node? node)
    {
        while (node is not null and not TableRowElement)
        {
            node = node.PreviousSibling;
        }

        return node;
    }

    private Node? FindForward(int phase, Node? child)
    {
        while (true)
        {
            for (; child is not null; child = child.NextSibling)
            {
                if (child is TableRowElement && phase == BodyPhase)
                {
                    return child;
                }

                if (child is TableSectionElement section && GetPhase(section) == phase && FindRowForward(section.FirstChild) is { } row)
                {
                    return row;
                }
            }

            if (phase == FootPhase)
            {
                return null;
            }

            phase++;
            child = Root.FirstChild;
        }
    }

    private Node? FindBackward(int phase, Node? child)
    {
        while (true)
        {
            for (; child is not null; child = child.PreviousSibling)
            {
                if (child is TableRowElement && phase == BodyPhase)
                {
                    return child;
                }

                if (child is TableSectionElement section && GetPhase(section) == phase && FindRowBackward(section.LastChild) is { } row)
                {
                    return row;
                }
            }

            if (phase == HeadPhase)
            {
                return null;
            }

            phase--;
            child = Root.LastChild;
        }
    }
}
