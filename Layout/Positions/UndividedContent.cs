using HyperText.Css;
using HyperText.Dom;
using HyperText.Style;

namespace HyperText.Layout.Positions;

// Content with "user-select: all". The user can select all of it or nothing, but not a part.
internal static class UndividedContent
{
    // Moves both ends to the outside of such content.
    public static PositionRange Expand(PositionRange range)
    {
        var start = Find(range.Start.Node) is { } first
            ? DomPosition.GetBefore(first)
            : range.Start;
        var end = Find(range.End.Node) is { } last
            ? DomPosition.GetAfter(last)
            : range.End;
        return new PositionRange(start, end);
    }

    // Moves a position to one of the sides of such content.
    public static DomPosition Leave(DomPosition position, bool isForward)
    {
        if (Find(position.Node) is not { } element)
        {
            return position;
        }

        return isForward
            ? DomPosition.GetAfter(element)
            : DomPosition.GetBefore(element);
    }

    // The outermost element that the user can only select as a whole, or null
    private static Element? Find(Node node)
    {
        var result = default(Element);
        var element = node as Element ?? node.Parent as Element;
        while (element?.RenderingData is ElementStyle { Style.User.UserSelect: CssValueKeyword.All })
        {
            result = element;
            element = element.Parent as Element;
        }

        return result;
    }
}
