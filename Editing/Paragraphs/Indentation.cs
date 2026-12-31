using System;
using System.Globalization;
using HyperText.Dom;
using HyperText.Editing.Commands;
using HyperText.Editing.Formats;

namespace HyperText.Editing.Paragraphs;

// The distance of a block from the edge where its lines start. This is the right one if the text
// goes from right to left.
internal static class Indentation
{
    // The distance that browsers use for lists and quotes
    public const int Step = 40;

    // The distance in pixels of the message
    public static float Find(EditSession session, Element block)
    {
        if (block == session.Root)
        {
            return 0;
        }

        var style = session.Tree.GetStyle(block);
        var margin = style.Direction.IsRightToLeft
            ? style.Edge.MarginRight
            : style.Edge.MarginLeft;
        return margin.IsKeyword || margin.HasPercentage
            ? 0
            : margin.Number / style.EffectiveZoom;
    }

    public static void Set(EditSession session, Element block, float margin)
    {
        var property = session.Tree.GetStyle(block).Direction.IsRightToLeft
            ? "margin-right"
            : "margin-left";
        StyleText.Set(block, property, null);
        if (Math.Abs(Find(session, block) - margin) > 0)
        {
            StyleText.Set(block, property, margin.ToString(CultureInfo.InvariantCulture) + "px");
        }
    }
}
