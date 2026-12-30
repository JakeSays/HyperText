using System.IO;
using System.Linq;
using HyperText.Dom.Events;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class DataTransferTests
{
    private readonly DataTransfer _transfer = new();

    [Fact]
    public void ATextHasOneFormat()
    {
        _transfer.SetData("Text", "a");
        _transfer.SetData("text/HTML", "<b>");
        _transfer.SetData("text/plain", "b");
        Assert.Equal(["text/html", "text/plain"], _transfer.Types);
        Assert.Equal("b", _transfer.GetData("text"));
        Assert.Equal("<b>", _transfer.GetData("text/html"));
        Assert.Equal("", _transfer.GetData("x"));
        Assert.Equal(DomErrorKind.NotSupported, Assert.Throws<DomException>(() => _transfer.Items.Add("c", "TEXT/plain")).Kind);

        _transfer.ClearData("text");
        Assert.Equal(["text/html"], _transfer.Types);
        _transfer.ClearData();
        Assert.Empty(_transfer.Types);
    }

    [Fact]
    public void AnAddressComesFromAList()
    {
        _transfer.SetData("text/uri-list", "# comment\r\n\r\n https://a.example/ \r\nhttps://b.example/");
        Assert.Equal("https://a.example/", _transfer.GetData("URL"));
        _transfer.SetData("url", "https://c.example/");
        Assert.Equal("https://c.example/", _transfer.GetData("text/uri-list"));
        _transfer.SetData("url", "#x");
        Assert.Equal("", _transfer.GetData("url"));
    }

    [Fact]
    public void FilesAreSeparateFromTexts()
    {
        var file = new HostFile("a.txt", "Text/Plain", new byte[] { 1, 2, 3 });
        _transfer.Items.Add(file);
        _transfer.SetData("text", "a");
        Assert.Equal(["text/plain", "Files"], _transfer.Types);
        Assert.Equal([file], _transfer.Files);
        Assert.Equal("text/plain", file.MediaType);
        Assert.Equal(3, file.Size);
        using var stream = file.OpenRead();
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        Assert.Equal([1, 2, 3], copy.ToArray());

        _transfer.ClearData();
        Assert.Single(_transfer.Items);
        Assert.Equal(DataTransferItemKind.File, _transfer.Items[0]!.Kind);
        Assert.Null(_transfer.Items[0]!.GetText());
        Assert.Null(_transfer.Items[1]);
        _transfer.Items.RemoveAt(5);
        _transfer.Items.RemoveAt(0);
        Assert.Empty(_transfer.Items);
        Assert.Equal("", new HostFile("a", "é", new byte[0]).MediaType);
    }

    [Fact]
    public void AfterTheStartOnlyReadingIsPossible()
    {
        _transfer.SetData("text", "a");
        _transfer.AllowedEffects = AllowedDropEffects.Copy;
        _transfer.Access = DataTransferAccess.ReadOnly;
        _transfer.SetData("text", "b");
        _transfer.ClearData();
        _transfer.Items.Clear();
        _transfer.AllowedEffects = AllowedDropEffects.All;
        _transfer.SetDragImage(new Document().CreateElement("p"), 1, 2);
        Assert.Null(_transfer.Items.Add("c", "text/html"));
        Assert.Null(_transfer.Items.Add(new HostFile("a", "", new byte[1])));
        Assert.Equal(DomErrorKind.InvalidState, Assert.Throws<DomException>(() => _transfer.Items.RemoveAt(0)).Kind);
        Assert.Equal("a", _transfer.GetData("text"));
        Assert.Equal(AllowedDropEffects.Copy, _transfer.AllowedEffects);
        Assert.Null(_transfer.DragImage);

        // On the way over the document, only the formats are visible.
        _transfer.Access = DataTransferAccess.Protected;
        Assert.Equal("", _transfer.GetData("text"));
        Assert.Null(_transfer.Items.First().GetText());
        Assert.Equal(["text/plain"], _transfer.Types);
    }
}
