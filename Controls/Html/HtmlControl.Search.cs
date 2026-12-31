using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Media;
using HyperText.Dom;
using HyperText.Layout.Positions;
using HyperText.Painting.Pages;

namespace HyperText.Controls.Html;

// Searching text in the message
public abstract partial class HtmlControl
{
    private static readonly Color MatchColor = Color.FromArgb(0x80, 0xFF, 0xE6, 0x00);
    private static readonly Color CurrentMatchColor = Color.FromArgb(0x99, 0xFF, 0x8C, 0x00);

    /// <summary>Defines the property <see cref="MatchCount" />.</summary>
    public static readonly DirectProperty<HtmlControl, int> MatchCountProperty =
        AvaloniaProperty.RegisterDirect<HtmlControl, int>(nameof(MatchCount), viewer => viewer.MatchCount);

    /// <summary>Defines the property <see cref="CurrentMatch" />.</summary>
    public static readonly DirectProperty<HtmlControl, int> CurrentMatchProperty =
        AvaloniaProperty.RegisterDirect<HtmlControl, int>(nameof(CurrentMatch), viewer => viewer.CurrentMatch);

    private string _searchedText = "";
    private bool _matchesCase;

    // The results on the page below. They belong to its boxes, so every new page needs a new
    // search.
    private List<PageMatch> _matches = [];
    private RenderedPage? _searchedPage;

    // The number of changes of the document before the last layout
    private long _pageChangeCount;

    private int _matchCount;
    private int _currentMatch;

    /// <summary>How often the searched text occurs in the message.</summary>
    public int MatchCount
    {
        get => _matchCount;
        private set => SetAndRaise(MatchCountProperty, ref _matchCount, value);
    }

    /// <summary>
    /// The number of the match that the user looks at, starting with 1. It is 0 if nothing was
    /// found.
    /// </summary>
    public int CurrentMatch
    {
        get => _currentMatch;
        private set => SetAndRaise(CurrentMatchProperty, ref _currentMatch, value);
    }

    /// <summary>
    /// Marks every occurrence of a text, and scrolls to the first one after the caret or after the
    /// start of the selection. The search ignores accents. The marks stay until
    /// <see cref="ClearSearch" />, or until the control displays another message.
    /// </summary>
    /// <param name="text">The text. An empty one removes the marks.</param>
    /// <param name="matchesCase">
    /// Whether small and capital letters are different. Accents then matter as well.
    /// </param>
    /// <returns>True if the message contains the text.</returns>
    public bool Find(string text, bool matchesCase = false)
    {
        _searchedText = text;
        _matchesCase = matchesCase;
        _searchedPage = null;
        UpdateMatches();
        CurrentMatch = FindFirstMatch();
        UpdateMarks();
        ShowCurrentMatch();
        return MatchCount > 0;
    }

    /// <summary>
    /// Moves on to the next match. After the last one, this is the first one again.
    /// </summary>
    public void FindNext()
    {
        MoveToMatch(1);
    }

    /// <summary>
    /// Moves back to the previous match. Before the first one, this is the last one.
    /// </summary>
    public void FindPrevious()
    {
        MoveToMatch(-1);
    }

    /// <summary>Ends the search, and removes its marks.</summary>
    public void ClearSearch()
    {
        Find("");
    }

    // The places of all matches in the document
    private protected List<PositionRange> FindMatchPlaces()
    {
        var places = new List<PositionRange>();
        if (!PrepareMatches())
        {
            return places;
        }

        foreach (var match in _matches)
        {
            if (FindPlace(match) is { } place)
            {
                places.Add(place);
            }
        }

        return places;
    }

    private protected PositionRange? FindCurrentPlace()
    {
        return PrepareMatches() && CurrentMatch > 0
            ? FindPlace(_matches[CurrentMatch - 1])
            : null;
    }

    // Moves on to the first match after a position. After the last one, this is the first one
    // again.
    private protected void MoveToMatchAfter(DomPosition position)
    {
        if (!PrepareMatches() || _matches.Count == 0)
        {
            return;
        }

        var index = _matches.FindIndex(match => FindPlace(match) is { } place && place.Start.CompareTo(position) >= 0);
        CurrentMatch = int.Max(index, 0) + 1;
        UpdateMarks();
        ShowCurrentMatch();
    }

    // The matches belong to the last layout. If the document has changed since then, it needs a new
    // one. The result is false if this is not possible, because the control is not in a window.
    private bool PrepareMatches()
    {
        UpdateLayout();
        UpdateMatches();
        return IsPageUpToDate;
    }

    private static PositionRange? FindPlace(PageMatch match)
    {
        var map = match.Block.InlineContent.Map;
        return map.FindPosition(match.Range.Start, false) is { } start && map.FindPosition(match.Range.End, true) is { } end
            ? new PositionRange(start, end)
            : null;
    }

    private void MoveToMatch(int distance)
    {
        ShowChanges();
        if (MatchCount == 0)
        {
            return;
        }

        CurrentMatch = ((CurrentMatch - 1 + distance + MatchCount) % MatchCount) + 1;
        UpdateMarks();
        ShowCurrentMatch();
    }

    private void UpdateMatches()
    {
        if (CurrentPage is not { } page)
        {
            _matches = [];
            _searchedPage = null;
        }
        else if (page != _searchedPage)
        {
            _matches = _searchedText.Length == 0
                ? []
                : PageSearch.Find(page.Text, _searchedText, _matchesCase, CultureInfo.CurrentCulture);
            _searchedPage = page;
        }

        MatchCount = _matches.Count;
        CurrentMatch = int.Clamp(CurrentMatch, int.Min(MatchCount, 1), MatchCount);
    }

    // The first match after the start of the selection or after the caret
    private int FindFirstMatch()
    {
        if (_matches.Count == 0)
        {
            return 0;
        }

        if (CurrentPage is { Text: { Document.Selection: { Anchor: { } anchor, Focus: { } focus } } text })
        {
            var start = text.AreInOrder(anchor, focus)
                ? anchor
                : focus;
            var index = _matches.FindIndex(match => FindPlace(match) is { } place && text.AreInOrder(start, place.Start));
            return int.Max(index, 0) + 1;
        }

        return 1;
    }

    private void AddMatches(PageMarks marks)
    {
        if (_searchedText.Length == 0)
        {
            return;
        }

        UpdateMatches();
        for (var i = 0; i < _matches.Count; i++)
        {
            var kind = i + 1 == CurrentMatch
                ? MarkKind.CurrentMatch
                : MarkKind.Match;
            marks.Add(_matches[i].Block, _matches[i].Range, kind, _matches[i].Drawing);
        }
    }

    private void ShowCurrentMatch()
    {
        if (CurrentPage is not { } page || CurrentMatch == 0)
        {
            return;
        }

        var marks = new PageMarks();
        var match = _matches[CurrentMatch - 1];
        marks.Add(match.Block, match.Range, MarkKind.CurrentMatch, match.Drawing);
        if (MarkPainter.FindRects(page, marks) is not [var rect, ..])
        {
            return;
        }

        // Some of the text around the match should be visible as well.
        const double Margin = 40;
        var scaling = GetScaling();
        var place = new Rect(rect.Left / scaling, rect.Top / scaling, rect.Width / scaling, rect.Height / scaling);
        ShowArea(ShowInBoxes(match.Drawing ?? match.Block, place, Margin).Inflate(Margin));
    }
}
