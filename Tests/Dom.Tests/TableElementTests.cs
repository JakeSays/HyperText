using System.Linq;
using HyperText.Dom.Elements;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class TableElementTests
{
    [Fact]
    public void TheRowsOfTheHeadComeFirst()
    {
        var page = new Page("<table id=x><tfoot><tr id=e></tfoot><tbody><tr id=c><tr id=d></tbody><thead><tr id=a></thead><thead><tr id=b></thead></table>");
        var table = page.FindElement<TableElement>();
        Assert.Equal(["a", "b", "c", "d", "e"], table.Rows.Select(row => row.Id));
        Assert.Equal(0, page.FindElement<TableRowElement>("a").RowIndex);
        Assert.Equal(3, page.FindElement<TableRowElement>("d").RowIndex);
        Assert.Equal(1, page.FindElement<TableRowElement>("d").SectionRowIndex);
        Assert.Single(table.Bodies);

        // A table inside of another one is separate.
        var inner = page.FindElement("c").AppendChild(page.Document.CreateElement(HtmlTag.Table));
        inner.AppendChild(page.FindElement("d"));
        Assert.Equal(4, table.Rows.Count);
        Assert.Equal(0, page.FindElement<TableRowElement>("d").RowIndex);
    }

    [Fact]
    public void ANewRowGetsIntoASection()
    {
        var page = new Page("<table id=x></table>");
        var table = page.FindElement<TableElement>();
        Assert.Throws<DomException>(() => table.InsertRow(1));
        Assert.Throws<DomException>(() => table.InsertRow(-2));
        var first = table.InsertRow();
        Assert.Same(table.Bodies[0], first.Parent);
        var last = table.InsertRow(1);
        var middle = table.InsertRow(1);
        Assert.Equal([first, middle, last], table.Rows);
        table.CreateFoot().InsertRow().Id = "f";
        Assert.Equal("f", table.Rows[3]!.Id);
        Assert.Same(table.Foot, table.InsertRow().Parent);
        table.DeleteRow(-1);
        table.DeleteRow(0);
        Assert.Equal(3, table.Rows.Count);
        Assert.Throws<DomException>(() => table.DeleteRow(3));
        Assert.Throws<DomException>(() => table.Foot!.DeleteRow(1));
        page.FindElement<TableElement>().ReplaceChildren();
        table.DeleteRow(-1);
        Assert.Throws<DomException>(() => table.DeleteRow(0));
    }

    [Fact]
    public void TheSectionsHaveTheirPlaces()
    {
        var page = new Page("<table id=x><colgroup></colgroup><tbody></tbody></table>");
        var table = page.FindElement<TableElement>();
        var caption = table.CreateCaption();
        Assert.Same(caption, table.CreateCaption());
        var head = table.CreateHead();
        Assert.Same(head, table.CreateHead());
        var foot = table.CreateFoot();
        var body = table.CreateBody();
        Assert.Equal<Element>([caption, table.ChildElements[1]!, head, table.Bodies[0]!, body, foot], table.ChildElements);
        Assert.Equal(HtmlTag.Colgroup, table.ChildElements[1]!.Tag);
        Assert.Throws<DomException>(() => table.Head = foot);
        table.Foot = null;
        table.Head = (TableSectionElement)page.Document.CreateElement(HtmlTag.Thead);
        Assert.Null(table.Foot);
        Assert.Null(head.Parent);
        Assert.Same(table.Head, table.Bodies[0]!.PreviousSibling);
        table.DeleteHead();
        table.DeleteHead();
        table.DeleteCaption();
        table.DeleteFoot();
        Assert.Equal(3, table.ChildElementCount);
    }

    [Fact]
    public void ARowHasCells()
    {
        var page = new Page("<table><tr id=x><td id=a><th id=b></table>");
        var row = page.FindElement<TableRowElement>();
        Assert.Equal(1, page.FindElement<TableCellElement>("b").CellIndex);
        var cell = row.InsertCell(1);
        Assert.Equal(HtmlTag.Td, cell.Tag);
        Assert.Equal(1, cell.CellIndex);
        Assert.Equal(2, page.FindElement<TableCellElement>("b").CellIndex);
        row.DeleteCell(-1);
        Assert.Equal(2, row.Cells.Count);
        Assert.Throws<DomException>(() => row.DeleteCell(2));
        Assert.Throws<DomException>(() => row.InsertCell(3));
        cell.Remove();
        Assert.Equal(-1, cell.CellIndex);
        row.Remove();
        Assert.Equal(-1, row.RowIndex);
        Assert.Equal(-1, row.SectionRowIndex);
    }
}
