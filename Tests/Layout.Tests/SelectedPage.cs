using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Layout.Positions;
using HyperText.Style;

namespace HyperText.Layout.Tests;

// A page whose markup contains "[" and "]" around the selection. Both are in texts, and are not a
// part of the page.
internal sealed class SelectedPage : IDisposable
{
    private const char StartMark = '[';
    private const char EndMark = ']';

    private readonly UpdatedPage _page;

    public PageText Text { get; }

    public DomPosition Start { get; }

    public DomPosition End { get; }

    public StyleEngine Styles => _page.Styles;

    public SelectedPage(string markup, string styleSheet = "")
    {
        _page = new UpdatedPage(markup, styleSheet);
        var texts = new List<Dom.Text>();
        foreach (var node in _page.Document.Body!.Descendants)
        {
            if (node is Dom.Text text)
            {
                texts.Add(text);
            }
        }

        Start = RemoveMark(texts, StartMark);
        End = RemoveMark(texts, EndMark);
        _page.Update();
        Text = PageText.Create(_page.Tree, _page.Fragment);
    }

    public void Dispose()
    {
        _page.Dispose();
    }

    public PageSelection CreateSelection()
    {
        return PageSelection.Create(Text, Start, End) ?? throw new InvalidOperationException("The marks are not on the page.");
    }

    public static string Describe(PositionRange range)
    {
        return $"{Describe(range.Start)} - {Describe(range.End)}";
    }

    private static string Describe(DomPosition position)
    {
        var container = position.Node is Element element
            ? $"<{element.Name.LocalName}>"
            : position.Node.TextContent;
        return $"{container} {position.Offset}";
    }

    private static DomPosition RemoveMark(List<Dom.Text> texts, char mark)
    {
        foreach (var text in texts)
        {
            var index = text.Data.IndexOf(mark);
            if (index >= 0)
            {
                text.Data = text.Data.Remove(index, 1);
                return DomPosition.Create(text, index);
            }
        }

        throw new ArgumentException($"The markup does not contain \"{mark}\".", nameof(mark));
    }
}
