using System;
using System.Collections.Generic;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Editing.Formats;
using HyperText.Editing.Paragraphs;

namespace HyperText.Editing.State;

/// <summary>The look of the selected paragraphs, or of the one with the caret.</summary>
public sealed class ParagraphState
{
    /// <summary>The kind of the paragraphs, or null if there are several kinds.</summary>
    public ParagraphStyle? Style { get; }

    /// <summary>The place of the lines, or null if it is not the same for all paragraphs.</summary>
    public ParagraphAlignment? Alignment { get; }

    /// <summary>
    /// The side where the lines start, or null if it is not the same for all paragraphs.
    /// </summary>
    public WritingDirection? Direction { get; }

    /// <summary>
    /// The distance of the lines as a multiple of the font size. It is null if the font decides
    /// about it, or if it is not the same for all paragraphs.
    /// </summary>
    public double? LineHeight { get; }

    /// <summary>Whether the paragraphs are items of a list with bullets.</summary>
    public FormatState BulletedList { get; }

    /// <summary>Whether the paragraphs are items of a list with numbers.</summary>
    public FormatState NumberedList { get; }

    /// <summary>
    /// The bullets or numbers of the list with the start of the selection. It is null outside of
    /// lists, and if a message from somewhere else uses a style that is not in
    /// <see cref="ListMarkerStyle" />.
    /// </summary>
    public ListMarkerStyle? ListMarkers { get; }

    /// <summary>
    /// The first number of the list with the start of the selection, or null if it is not in a list
    /// with numbers.
    /// </summary>
    public int? ListStart { get; }

    /// <summary>Whether the paragraphs are in a quote.</summary>
    public FormatState Quote { get; }

    internal ParagraphState(EditSession session)
    {
        var lists = new ListEditor(session);
        var quotes = new QuoteEditor(session);
        var paragraphs = new BlockEditor(session).FindSelected();
        Style = FindCommon(paragraphs, paragraph => ParagraphStyleCommand.Find(session, paragraph.Block));
        Alignment = FindCommon(paragraphs, paragraph => AlignCommand.Find(session.Tree, paragraph.Block));
        Direction = FindCommon(paragraphs, paragraph => DirectionCommand.Find(session.Tree, paragraph.Block));
        LineHeight = FindCommon(paragraphs, paragraph => LineHeightCommand.Find(session.Tree, paragraph.Block) ?? 0) is > 0 and var height
            ? height
            : null;
        BulletedList = FindState(paragraphs, paragraph => lists.FindItem(paragraph)?.Parent is UnorderedListElement);
        NumberedList = FindState(paragraphs, paragraph => lists.FindItem(paragraph)?.Parent is OrderedListElement);
        Quote = FindState(paragraphs, paragraph => quotes.FindQuote(paragraph) is not null);
        if (paragraphs.Count > 0 && lists.FindItem(paragraphs[0]) is { ParentElement: { } list })
        {
            ListMarkers = Paragraphs.ListMarkers.Find(session.Tree, list);
            ListStart = list is OrderedListElement orderedList
                ? ListStartCommand.FindNumber(orderedList)
                : null;
        }
    }

    private static TValue? FindCommon<TValue>(List<Paragraph> paragraphs, Func<Paragraph, TValue> findValue)
        where TValue : struct
    {
        TValue? common = null;
        foreach (var paragraph in paragraphs)
        {
            var value = findValue(paragraph);
            if (common is { } known && !EqualityComparer<TValue>.Default.Equals(known, value))
            {
                return null;
            }

            common = value;
        }

        return common;
    }

    private static FormatState FindState(List<Paragraph> paragraphs, Func<Paragraph, bool> hasFormat)
    {
        var count = 0;
        foreach (var paragraph in paragraphs)
        {
            count += hasFormat(paragraph)
                ? 1
                : 0;
        }

        if (count == 0)
        {
            return FormatState.Off;
        }

        return count == paragraphs.Count
            ? FormatState.On
            : FormatState.Mixed;
    }
}
