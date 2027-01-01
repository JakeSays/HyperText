using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using HyperText.Ui.Avalonia.Hosting;
using HyperText.Ui.Common.Html;

namespace HyperText.Ui.Avalonia.Html;

// Selecting, copying and searching text, and the links
public abstract partial class HtmlControl
{
    /// <summary>Defines the property <see cref="HoveredLink" />.</summary>
    public static readonly DirectProperty<HtmlControl, string?> HoveredLinkProperty =
        AvaloniaProperty.RegisterDirect<HtmlControl, string?>(nameof(HoveredLink), static control => control.HoveredLink);

    /// <summary>Defines the property <see cref="SelectionColor" />.</summary>
    public static readonly StyledProperty<Color> SelectionColorProperty =
        AvaloniaProperty.Register<HtmlControl, Color>(nameof(SelectionColor), ToolkitConverter.Convert(HtmlController.DefaultSelectionColor));

    /// <summary>Defines the property <see cref="HasSelection" />.</summary>
    public static readonly DirectProperty<HtmlControl, bool> HasSelectionProperty =
        AvaloniaProperty.RegisterDirect<HtmlControl, bool>(nameof(HasSelection), static control => control.HasSelection);

    /// <summary>Defines the property <see cref="MatchCount" />.</summary>
    public static readonly DirectProperty<HtmlControl, int> MatchCountProperty =
        AvaloniaProperty.RegisterDirect<HtmlControl, int>(nameof(MatchCount), static control => control.MatchCount);

    /// <summary>Defines the property <see cref="CurrentMatch" />.</summary>
    public static readonly DirectProperty<HtmlControl, int> CurrentMatchProperty =
        AvaloniaProperty.RegisterDirect<HtmlControl, int>(nameof(CurrentMatch), static control => control.CurrentMatch);

    private string? _hoveredLink;
    private bool _hasSelection;
    private int _matchCount;
    private int _currentMatch;

    /// <summary>
    /// The URI of the link under the mouse, or null. An application should display it, because the
    /// text of a link can contain another URI.
    /// </summary>
    public string? HoveredLink
    {
        get => _hoveredLink;
        private set => SetAndRaise(HoveredLinkProperty, ref _hoveredLink, value);
    }

    /// <summary>
    /// The color of selected text. It is drawn on top of the message, so it has to be partly
    /// transparent. If another control has the focus, the selection is gray.
    /// </summary>
    public Color SelectionColor
    {
        get => GetValue(SelectionColorProperty);
        set => SetValue(SelectionColorProperty, value);
    }

    /// <summary>Whether the user has selected a part of the message.</summary>
    public bool HasSelection
    {
        get => _hasSelection;
        private set => SetAndRaise(HasSelectionProperty, ref _hasSelection, value);
    }

    /// <summary>
    /// The selected text, with a line break between blocks and a tab between the cells of a table.
    /// It is empty if nothing is selected, or only a part of a password.
    /// </summary>
    public string SelectedText => Controller.SelectedText;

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

    /// <summary>The user activated a link. The host decides whether to open the URI.</summary>
    public event EventHandler<LinkEventArgs>? LinkActivated;

    /// <summary>The user or the host selected something else.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>Selects the whole message.</summary>
    public void SelectAll()
    {
        Controller.SelectAll();
    }

    /// <summary>Selects nothing.</summary>
    public void ClearSelection()
    {
        Controller.ClearSelection();
    }

    /// <summary>
    /// Copies the selected part of the message to the clipboard, as plain text and as HTML with its
    /// look. If nothing is selected, the clipboard stays as it is.
    /// </summary>
    /// <returns>The end of the operation.</returns>
    public Task Copy()
    {
        return Controller.Copy();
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
        return Controller.Find(text, matchesCase);
    }

    /// <summary>
    /// Moves on to the next match. After the last one, this is the first one again.
    /// </summary>
    public void FindNext()
    {
        Controller.FindNext();
    }

    /// <summary>
    /// Moves back to the previous match. Before the first one, this is the last one.
    /// </summary>
    public void FindPrevious()
    {
        Controller.FindPrevious();
    }

    /// <summary>Ends the search, and removes its marks.</summary>
    public void ClearSearch()
    {
        Controller.ClearSearch();
    }

    // The controller reports each change once.
    private void FollowSelection()
    {
        Controller.HoveredLinkChanged += (_, _) => HoveredLink = Controller.HoveredLink;
        Controller.HasSelectionChanged += (_, _) => HasSelection = Controller.HasSelection;
        Controller.MatchCountChanged += (_, _) => MatchCount = Controller.MatchCount;
        Controller.CurrentMatchChanged += (_, _) => CurrentMatch = Controller.CurrentMatch;
        Controller.LinkActivated += (_, e) => LinkActivated?.Invoke(this, e);
        Controller.SelectionChanged += (_, e) => SelectionChanged?.Invoke(this, e);
    }
}
