using System;
using System.Numerics;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using HyperText.Controls.Clipboard;
using HyperText.Dom;
using HyperText.Editing.Carets;
using HyperText.Editing.Images;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using HyperText.Layout.Styles;
using HyperText.Painting.Display;
using HyperText.Painting.Pages;
using HyperText.Parsing;
using DataTransfer = Avalonia.Input.DataTransfer;
using DataTransferItem = Avalonia.Input.DataTransferItem;
using Vector = Avalonia.Vector;

namespace HyperText.Controls.Html;

// Selecting text with the mouse, and copying it
public abstract partial class HtmlControl
{
    private static readonly TimeSpan ScrollInterval = TimeSpan.FromMilliseconds(30);
    private static readonly Color DefaultSelectionColor = Color.FromArgb(0x66, 0x1E, 0x90, 0xFF);
    private static readonly Color InactiveSelectionColor = Color.FromArgb(0x66, 0x90, 0x90, 0x90);

    /// <summary>Defines the property <see cref="SelectionColor" />.</summary>
    public static readonly StyledProperty<Color> SelectionColorProperty =
        AvaloniaProperty.Register<HtmlControl, Color>(nameof(SelectionColor), DefaultSelectionColor);

    /// <summary>Defines the property <see cref="HasSelection" />.</summary>
    public static readonly DirectProperty<HtmlControl, bool> HasSelectionProperty =
        AvaloniaProperty.RegisterDirect<HtmlControl, bool>(nameof(HasSelection), viewer => viewer.HasSelection);

    // The selection while the user drags the mouse
    private SelectionDrag? _drag;

    // Scrolls while the mouse is outside of the visible part.
    private DispatcherTimer? _scrollTimer;

    // The place of the mouse in the window
    private Point _dragPoint;

    private bool _hasSelection;

    // The marked parts of the current page, or null if nothing is marked.
    private DisplayList? _markList;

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
    public string SelectedText => FindSelection() is { } selection
        ? GetPlainText(selection)
        : SelectedFieldText ?? "";

    // Whether a double click selects the spaces after a word as well. This is usual on Windows,
    // also in Chrome.
    internal bool SelectSpacesAfterWords { get; set; } = OperatingSystem.IsWindows();

    // The selected text of the form field that the user works with, or null if nothing is selected
    // in it
    private protected virtual string? SelectedFieldText => null;

    /// <summary>The user or the host selected something else.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>Selects the whole message.</summary>
    public void SelectAll()
    {
        if (_loadedDocument is { Document: { } document } && (Node?)document.Body is { } body)
        {
            document.Selection.SelectAllChildren(body);
            ReportSelection();
        }
    }

    /// <summary>Selects nothing.</summary>
    public void ClearSelection()
    {
        if (_loadedDocument is { Document.Selection: { RangeCount: > 0 } selection })
        {
            selection.RemoveAllRanges();
            ReportSelection();
        }
    }

    /// <summary>
    /// Copies the selected part of the message to the clipboard, as plain text and as HTML with its
    /// look. If nothing is selected, the clipboard stays as it is.
    /// </summary>
    /// <returns>The end of the operation.</returns>
    public async Task Copy()
    {
        if (SelectedFieldText is { } fieldText)
        {
            if (fieldText.Length > 0)
            {
                await CopyText(fieldText);
            }

            return;
        }

        if (_loadedDocument is null || FindSelection() is not { } selection || TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard)
        {
            return;
        }

        var item = CreateTransferItem(_loadedDocument, selection, out var pictureUri);
        if (pictureUri is not null)
        {
            var images = _loadedDocument.Images;
            item.SetBitmap(await Task.Run(() => ImageClipboard.CreateBitmap(images, pictureUri)));
        }

        var data = new DataTransfer();
        data.Add(item);
        await clipboard.SetDataAsync(data);
    }

    /// <summary>Displays the selection in the color of an active control.</summary>
    /// <param name="e">Information about the change.</param>
    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        UpdateMarks();
    }

    /// <summary>Displays the selection in gray.</summary>
    /// <param name="e">Information about the change.</param>
    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        UpdateMarks();
    }

    /// <summary>Ends the selection with the mouse, because another control uses it now.</summary>
    /// <param name="e">Information about the mouse.</param>
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        ChangeActiveTarget(null);
        _selectionPress = null;
        EndScrollbarPress();
        EndFieldPress();
        EndDrag();
    }

    // The selected content as text and as HTML. If it only consists of a picture, the caller has to
    // add a bitmap, because programs for pictures do not understand HTML.
    private DataTransferItem CreateTransferItem(LoadedDocument loadedDocument, PageSelection selection, out string? pictureUri)
    {
        pictureUri = null;
        var item = new DataTransferItem();
        item.SetText(GetPlainText(selection));
        if (SelectedContentBuilder.Build(selection, loadedDocument.Styles) is { } content)
        {
            pictureUri = ImageClipboard.FindSingleUri(content);
            var size = ClipboardMarkup.Encode(content.OuterHtml).Length;
            new ImageUnpacker(loadedDocument.Images, Limits.MaximumPasteSize - size).Unpack(content);
            item.Set(ClipboardMarkup.Format, ClipboardMarkup.Encode(content.OuterHtml));
        }

        return item;
    }

    private static string GetPlainText(PageSelection selection)
    {
        const char NoBreakSpace = '\u00A0';
        return PlainTextBuilder.Build(selection, true).Replace(NoBreakSpace, ' ').ReplaceLineEndings();
    }

    private static PaintColor CreateColor(Color color)
    {
        const float Maximum = 255;
        return new PaintColor(new Vector3(color.R, color.G, color.B) / Maximum, color.A / Maximum);
    }

    // The selection on the current page, or null if it is empty.
    private protected PageSelection? FindSelection()
    {
        if (Document?.Selection is not { Anchor: { } anchor, Focus: { } focus } || anchor == focus || CurrentPage is not { } page)
        {
            return null;
        }

        return CreateSelection(page.Text, anchor, focus);
    }

    private protected virtual PageSelection? CreateSelection(PageText text, DomPosition anchor, DomPosition focus)
    {
        return PageSelection.Create(text, anchor, focus);
    }

    private protected PageHit? FindHit(Point point)
    {
        if (CurrentPage is not { } page)
        {
            return null;
        }

        var scaling = GetScaling();
        return PageHitTester.Find(page, new Vector2((float)(point.X * scaling), (float)(point.Y * scaling)));
    }

    // The place for the selection at a point, or null if the user cannot select anything there.
    private protected virtual DomPosition? FindSelectablePosition(Point point, bool isStart)
    {
        if (CurrentPage is not { } page || FindHit(point) is not { } hit || (isStart && !hit.Style.IsSelectable))
        {
            return null;
        }

        if (hit.FindPositionInDrawing(page.Shapes) is { } shapePosition)
        {
            return shapePosition;
        }

        if (hit.FindPosition() is not { } position)
        {
            return null;
        }

        // At the end of a wrapped line, the keyboard has to know which of the two lines the user
        // clicked.
        var isLineEnd = CreateMover()?.CreatePosition(position, FindPlace(point)).IsLineEnd is true;
        RememberCaret(new CaretPosition(position, isLineEnd));
        return position;
    }

    // The place on the page
    private protected PhysicalOffset FindPlace(Point point)
    {
        var scaling = GetScaling();
        return new PhysicalOffset(LayoutUnit.FromPixels(point.X * scaling), LayoutUnit.FromPixels(point.Y * scaling));
    }

    // Starts a selection where the user presses the mouse. If the mouse does not move, this only
    // removes the old selection.
    private void StartDrag(PointerPressedEventArgs e)
    {
        if (CurrentPage is not { } page || FindSelectablePosition(e.GetPosition(this), true) is not { } position)
        {
            return;
        }

        // Several clicks on an animated image stop it and play it again, so they do not select it
        // like a word.
        var clickCount = _pressedAnimation is null
            ? e.ClickCount
            : 1;
        var continues = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        _drag = continues && page.Text.Document.Selection.Anchor is { } anchor
            ? SelectionDrag.Continue(anchor)
            : SelectionDrag.Create(page.Text, position, clickCount);
        if (clickCount == 2 && !continues && SelectSpacesAfterWords)
        {
            _drag.SelectWithSpaces(page.Text);
        }
        else
        {
            _drag.Select(page.Text, position);
        }

        ReportSelection();
    }

    private void ContinueDrag(PointerEventArgs e)
    {
        _dragPoint = e.GetPosition(TopLevel.GetTopLevel(this));
        ExtendSelection(e.GetPosition(this));
        if (FindDragExcess() == default && FindSelectedContainer(e.GetPosition(this), out _) is null)
        {
            _scrollTimer?.Stop();
            return;
        }

        if (_scrollTimer is null)
        {
            _scrollTimer = new DispatcherTimer { Interval = ScrollInterval };
            _scrollTimer.Tick += (_, _) => ScrollToMouse();
        }

        _scrollTimer.Start();
    }

    // The further the mouse is away from the edge, the faster the message moves.
    private void ScrollToMouse()
    {
        if (_drag is not null && TopLevel.GetTopLevel(this)?.TranslatePoint(_dragPoint, this) is { } mouse && ScrollSelectedBox(mouse))
        {
            UpdateLayout();
            ExtendSelection(mouse);
            return;
        }

        var excess = FindDragExcess();
        if (_drag is null || excess == default)
        {
            _scrollTimer?.Stop();
            return;
        }

        ScrollBy(FindScroller(Orientation.Horizontal), excess.WithY(0));
        ScrollBy(FindScroller(Orientation.Vertical), excess.WithX(0));

        // The selection ends at the edge of the visible part.
        if (TopLevel.GetTopLevel(this)?.TranslatePoint(_dragPoint - excess, this) is { } point)
        {
            ExtendSelection(point);
        }
    }

    // How far the mouse is outside of the visible part
    private Vector FindDragExcess()
    {
        var x = FindScroller(Orientation.Horizontal) is { } horizontal && FindDragPoint(horizontal) is { X: var left }
            ? FindExcess(left, horizontal.Bounds.Width)
            : 0;
        var y = FindScroller(Orientation.Vertical) is { } vertical && FindDragPoint(vertical) is { Y: var top }
            ? FindExcess(top, vertical.Bounds.Height)
            : 0;
        return new Vector(x, y);
    }

    private Point? FindDragPoint(ScrollViewer scroller)
    {
        return TopLevel.GetTopLevel(this)?.TranslatePoint(_dragPoint, scroller);
    }

    private static double FindExcess(double position, double size)
    {
        if (position < 0)
        {
            return position;
        }

        return position > size
            ? position - size
            : 0;
    }

    private void ExtendSelection(Point point)
    {
        if (_drag is null || CurrentPage is not { } page || FindSelectablePosition(point, false) is not { } position)
        {
            return;
        }

        var selection = page.Text.Document.Selection;
        var previousAnchor = selection.Anchor;
        var previousFocus = selection.Focus;
        _drag.Select(page.Text, position);
        if (selection.Anchor != previousAnchor || selection.Focus != previousFocus)
        {
            ReportSelection();
        }
    }

    private void EndDrag()
    {
        _drag = null;
        _scrollTimer?.Stop();
    }

    // The document already contains the new selection.
    private protected virtual void ReportSelection()
    {
        HasSelection = FindSelection() is not null || SelectedFieldText is not null;
        UpdateMarks();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    // Draws the selection, the results of the search and the like again.
    private protected void UpdateMarks()
    {
        _markList = CreateMarks();
        InvalidateVisual();
    }

    private DisplayList? CreateMarks()
    {
        if (CurrentPage is not { } page)
        {
            return null;
        }

        var marks = new PageMarks();
        AddMatches(marks);
        FindSelection()?.AddTo(marks);
        AddMarks(page, marks);
        var selectionColor = IsKeyboardFocusWithin
            ? SelectionColor
            : InactiveSelectionColor;
        return PaintMarks(page, marks, selectionColor);
    }

    // Marks other parts of the page, in addition to the selection and the results of the search.
    private protected virtual void AddMarks(RenderedPage page, PageMarks marks)
    {
    }

    internal static DisplayList? PaintMarks(RenderedPage page, PageMarks marks, Color color)
    {
        var usedColor = CreateColor(color);
        return MarkPainter.Paint(page, marks, new MarkColors(usedColor, CreateColor(MatchColor), CreateColor(CurrentMatchColor), usedColor));
    }
}
