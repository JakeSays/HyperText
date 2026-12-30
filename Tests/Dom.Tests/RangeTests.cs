using System;
using Xunit;

namespace HyperText.Dom.Tests;

public sealed class RangeTests
{
    private const string Sample = "div(p('ab' b('cd')) 'ef' p('gh'))";

    [Theory]
    [InlineData("p('a{bc}d')", "p('a{}d')", "#('bc')")]
    [InlineData("p('a{}d')", "p('a{}d')", "#")]
    [InlineData("div({ p('a') b } i)", "div({ } i)", "#(p('a') b)")]
    [InlineData("div(p('a{b') p('c}d'))", "div(p('a') { } p('d'))", "#(p('b') p('c'))")]
    [InlineData("div(p('a{b') i !x! p('c}d'))", "div(p('a') { } p('d'))", "#(p('b') i !x! p('c'))")]
    [InlineData("div(p('a{b' i) 'c}d')", "div(p('a') { } 'd')", "#(p('b' i) 'c')")]
    [InlineData("div('a{b' p(i 'c}d'))", "div('a' { } p('d'))", "#('b' p(i 'c'))")]
    [InlineData("div(p('a{b' u('x}y') 'z'))", "div(p('a' { } u('y') 'z'))", "#('b' u('x'))")]
    [InlineData("div(p(b({ 'a') i) p(u('c' } 'd')))", "div(p(b) { } p(u('d')))", "#(p(b('a') i) p(u('c')))")]
    [InlineData("div(p { p('a' } 'b'))", "div(p { } p('b'))", "#(p('a'))")]
    [InlineData("p(!a{bc}d!)", "p(!a{}d!)", "#(!bc!)")]
    public void ContentIsDeletedExtractedAndCopied(string notation, string expectedTree, string expectedContent)
    {
        var deleted = new TreeSample(notation);
        deleted.Range.DeleteContents();
        Assert.Equal(expectedTree, deleted.Describe());

        var extracted = new TreeSample(notation);
        var content = extracted.Range.ExtractContents();
        Assert.Equal(expectedTree, extracted.Describe());
        Assert.Equal(expectedContent, TreeSample.Describe(content));

        var copied = new TreeSample(notation);
        content = copied.Range.CloneContents();
        Assert.Equal(new TreeSample(notation).Describe(), copied.Describe());
        Assert.Equal(expectedContent, TreeSample.Describe(content));
    }

    [Theory]
    [InlineData("p('a{}b')", "p('a{' i } 'b')")]
    [InlineData("p({ } b)", "p({ i } b)")]
    [InlineData("p('a{b' u('c}d'))", "p('a{' i 'b' u('c}d'))")]
    [InlineData("p(b { u } s)", "p(b { i u } s)")]
    public void ANodeIsInsertedAtTheStart(string notation, string expected)
    {
        var sample = new TreeSample(notation);
        sample.Range.InsertNode(sample.Document.CreateElement("i"));
        Assert.Equal(expected, sample.Describe());
    }

    [Theory]
    [InlineData("p('a{bc}d')", "p('a' { i('bc') } 'd')")]
    [InlineData("p({ b u } s)", "p({ i(b u) } s)")]
    public void AnElementIsPutAroundTheContent(string notation, string expected)
    {
        var sample = new TreeSample(notation);
        var element = sample.Document.CreateElement("i");
        element.AppendChild(sample.Document.CreateText("old"));
        sample.Range.SurroundContents(element);
        Assert.Equal(expected, sample.Describe());
    }

    [Fact]
    public void AnElementCannotSurroundHalfOfAnotherOne()
    {
        var sample = new TreeSample("p('a{b' u('c}d'))");
        var error = Assert.Throws<DomException>(() => sample.Range.SurroundContents(sample.Document.CreateElement("i")));
        Assert.Equal(DomErrorKind.InvalidState, error.Kind);
        Assert.Equal("p('a{b' u('c}d'))", sample.Describe());

        sample.Range.SelectContents(sample.Root);
        error = Assert.Throws<DomException>(() => sample.Range.SurroundContents(sample.Document.CreateFragment()));
        Assert.Equal(DomErrorKind.InvalidNodeType, error.Kind);
    }

    [Theory]
    [InlineData("div({ p } b)", "div({ i p } b)")]
    [InlineData("div(p { b })", "div(i p { b })")]
    [InlineData("div({ } p)", "div({ } i p)")]
    [InlineData("div(p { })", "div(i p { })")]
    public void AnInsertionMovesTheEndsBehindIt(string notation, string expected)
    {
        var sample = new TreeSample(notation);
        var root = (Element)sample.Root;
        root.Prepend(sample.Document.CreateElement("i"));
        Assert.Equal(expected, sample.Describe());
    }

    [Theory]
    [InlineData("div(u p('a{b}c') i)", "div(u { } i)")]
    [InlineData("div(u p i { b })", "div(u i { b })")]
    [InlineData("div({ u p } i)", "div({ u } i)")]
    [InlineData("div(u p('a{b') i('c}d'))", "div(u { i('c}d'))")]
    public void ARemovalMovesTheEndsOut(string notation, string expected)
    {
        var sample = new TreeSample(notation);
        sample.Find(HtmlTag.P).Remove();
        Assert.Equal(expected, sample.Describe());
    }

    [Theory]
    [InlineData("p('01{23}4567')", 3, 2, "XYZ", "p('01{2}XYZ567')")]
    [InlineData("p('0123{45}67')", 1, 2, "", "p('03{45}67')")]
    [InlineData("p('0123{45}67')", 1, 2, "XYZ", "p('0XYZ3{45}67')")]
    [InlineData("p('0{}1')", 1, 0, "X", "p('0{}X1')")]
    [InlineData("p('{0}1')", 0, 2, "", "p('{}')")]
    public void ATextChangeMovesTheEnds(string notation, int offset, int count, string text, string expected)
    {
        var sample = new TreeSample(notation);
        ((Text)sample.Root.FirstChild!).ReplaceText(offset, count, text);
        Assert.Equal(expected, sample.Describe());
    }

    [Theory]
    [InlineData("p('ab{cd}ef' i)", 3, "p('ab{c' 'd}ef' i)")]
    [InlineData("p('abc' { i })", 1, "p('a' 'bc' { i })")]
    [InlineData("p({ 'abc' } i)", 1, "p({ 'a' 'bc' } i)")]
    [InlineData("p('ab{}c')", 2, "p('ab{}' 'c')")]
    public void ASplitTextKeepsTheRange(string notation, int offset, string expected)
    {
        var sample = new TreeSample(notation);
        ((Text)sample.Root.FirstChild!).SplitText(offset);
        Assert.Equal(expected, sample.Describe());
    }

    [Theory]
    [InlineData("p('a' 'b{c' 'd}' i)", "p('ab{cd}' i)")]
    [InlineData("p('a' { '' 'b' } i)", "p('a{b' } i)")]
    [InlineData("p('' { b('x' '' 'y') })", "p({ b('xy') })")]
    public void JoinedTextKeepsTheRange(string notation, string expected)
    {
        var sample = new TreeSample(notation);
        sample.Root.Normalize();
        Assert.Equal(expected, sample.Describe());
    }

    [Fact]
    public void TheEndsNeverPassEachOther()
    {
        var sample = new TreeSample(Sample);
        var first = sample.Find(HtmlTag.P).FirstChild!;
        var last = sample.Root.LastChild!.FirstChild!;
        sample.Range.SetStart(first, 1);
        sample.Range.SetEnd(last, 1);
        Assert.Equal("div(p('a{b' b('cd')) 'ef' p('g}h'))", sample.Describe());
        Assert.Equal("bcdefg", sample.Range.ToString());
        Assert.Same(sample.Root, sample.Range.CommonAncestor);

        sample.Range.SetStart(last, 2);
        Assert.Equal("div(p('ab' b('cd')) 'ef' p('gh{}'))", sample.Describe());
        sample.Range.SetEnd(first, 0);
        Assert.Equal("div(p('{}ab' b('cd')) 'ef' p('gh'))", sample.Describe());

        var other = new TreeSample("i('x')", sample.Document);
        sample.Range.SetEnd(other.Root, 1);
        Assert.Equal("i('x' { })", TreeSample.Describe(other.Root, sample.Range));
    }

    [Fact]
    public void ARangeCanBePlacedAroundNodes()
    {
        var sample = new TreeSample(Sample);
        var bold = sample.Find(HtmlTag.B);
        sample.Range.SelectNode(bold);
        Assert.Equal("div(p('ab' { b('cd') }) 'ef' p('gh'))", sample.Describe());
        sample.Range.SelectContents(bold);
        Assert.Equal("div(p('ab' b({ 'cd' })) 'ef' p('gh'))", sample.Describe());
        sample.Range.SetStartBefore(bold.Parent!);
        sample.Range.SetEndAfter(bold.Parent!);
        Assert.Equal("div({ p('ab' b('cd')) } 'ef' p('gh'))", sample.Describe());
        sample.Range.SetStartAfter(bold);
        sample.Range.SetEndBefore(sample.Root.LastChild!);
        Assert.Equal("div(p('ab' b('cd') {) 'ef' } p('gh'))", sample.Describe());
        sample.Range.Collapse(true);
        Assert.True(sample.Range.IsCollapsed);
    }

    [Fact]
    public void InvalidPlacesLeadToErrors()
    {
        var sample = new TreeSample(Sample);
        var error = Assert.Throws<DomException>(() => sample.Range.SetStart(sample.Root, 4));
        Assert.Equal(DomErrorKind.IndexSize, error.Kind);
        error = Assert.Throws<DomException>(() => sample.Range.SetStartBefore(sample.Root));
        Assert.Equal(DomErrorKind.InvalidNodeType, error.Kind);
        error = Assert.Throws<DomException>(() => sample.Range.SetEnd(sample.Document.CreateDocumentType("html", "", ""), 0));
        Assert.Equal(DomErrorKind.InvalidNodeType, error.Kind);

        var other = new TreeSample("p('{x}')", sample.Document);
        sample.Range.SelectContents(sample.Root);
        error = Assert.Throws<DomException>(() => sample.Range.CompareEnds(RangeComparison.StartToStart, other.Range));
        Assert.Equal(DomErrorKind.WrongDocument, error.Kind);
        error = Assert.Throws<DomException>(() => sample.Range.ComparePosition(other.Root, 0));
        Assert.Equal(DomErrorKind.WrongDocument, error.Kind);
        Assert.False(sample.Range.ContainsPosition(other.Root, 0));
        Assert.False(sample.Range.Intersects(other.Root));
    }

    [Fact]
    public void RangesAndPlacesAreCompared()
    {
        var sample = new TreeSample("div(p('a{b') 'cd' p('e}f'))");
        var inner = sample.Document.CreateRange();
        inner.SelectNode(sample.Root.FirstChild!.NextSibling!);
        Assert.True(sample.Range.CompareEnds(RangeComparison.StartToStart, inner) < 0);
        Assert.True(sample.Range.CompareEnds(RangeComparison.EndToEnd, inner) > 0);
        Assert.True(inner.CompareEnds(RangeComparison.StartToEnd, sample.Range) > 0);
        Assert.True(inner.CompareEnds(RangeComparison.EndToStart, sample.Range) < 0);
        Assert.Equal(0, inner.CompareEnds(RangeComparison.StartToStart, inner.Clone()));

        var first = sample.Root.FirstChild!.FirstChild!;
        Assert.Equal(-1, sample.Range.ComparePosition(first, 0));
        Assert.Equal(0, sample.Range.ComparePosition(first, 1));
        Assert.Equal(0, sample.Range.ComparePosition(sample.Root, 1));
        Assert.Equal(1, sample.Range.ComparePosition(sample.Root, 3));
        Assert.True(sample.Range.ContainsPosition(first, 2));
        Assert.True(sample.Range.Intersects(sample.Root.FirstChild!));
        Assert.False(inner.Intersects(sample.Root.FirstChild!));
        Assert.True(inner.Intersects(sample.Root));
    }

    [Fact]
    public void ARangeFollowsItsNodesToAnotherDocument()
    {
        var sample = new TreeSample("div(p('a{b}c') i)");
        var target = new Document();
        target.AdoptNode(sample.Root);
        sample.Find(HtmlTag.I).Remove();
        ((Text)sample.Root.FirstChild!.FirstChild!).InsertText(0, "xy");
        Assert.Equal("div(p('xya{b}c'))", sample.Describe());

        sample.Range.SelectContents(sample.Root);
        sample.Find(HtmlTag.P).Remove();
        Assert.Equal("div({ })", sample.Describe());
    }

    [Fact]
    public void ADisposedRangeStaysWhereItIs()
    {
        var sample = new TreeSample("p('ab{c}')");
        sample.Range.Dispose();
        ((Text)sample.Root.FirstChild!).DeleteText(0, 1);
        Assert.Equal(2, sample.Range.Start.Offset);
        sample.Range.Dispose();
    }

    [Fact]
    public void AForgottenRangeIsCollected()
    {
        var sample = new TreeSample(Sample);
        var reference = CreateForgottenRange(sample.Document);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Assert.False(reference.TryGetTarget(out _));
    }

    [Fact]
    public void AStaticRangeDoesNotFollowChanges()
    {
        var sample = new TreeSample("div(p i)");
        var range = new StaticDomRange(new DomPosition(sample.Root, 1), new DomPosition(sample.Root, 2));
        Assert.True(range.IsValid);
        sample.Find(HtmlTag.P).Remove();
        Assert.Equal(2, range.End.Offset);
        Assert.False(range.IsValid);
    }

    private static WeakReference<DomRange> CreateForgottenRange(Document document)
    {
        return new WeakReference<DomRange>(document.CreateRange());
    }
}
