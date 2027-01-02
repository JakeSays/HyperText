using System;
using System.Drawing;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Editing.Carets;
using HyperText.Editing.Images;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using HyperText.Layout.Styles;
using HyperText.Painting.Display;
using HyperText.Painting.Pages;
using HyperText.Parsing;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Hosting;
using HyperText.Ui.Common.Input;
using HyperText.Ui.Common.Transfer;

namespace HyperText.Ui.Common.Html;

// Selecting text with the mouse, and copying it
public abstract partial class HtmlController
{
    private static readonly TimeSpan ScrollInterval = TimeSpan.FromMilliseconds(30);
    internal static readonly Color DefaultSelectionColor = Color.FromArgb(0x66, 0x1E, 0x90, 0xFF);
    private static readonly Color InactiveSelectionColor = Color.FromArgb(0x66, 0x90, 0x90, 0x90);

    // The selection while the user drags the mouse
    private SelectionDrag? _drag;

    // Scrolls while the mouse is outside the visible part.
    private ControllerTimer? _scrollTimer;

    // The place of the mouse in the window
    private ViewPoint _dragPoint;

    // The marked parts of the current page, or null if nothing is marked.
    private DisplayList? _markList;

    internal Color SelectionColor
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                UpdateMarks();
            }
        }
    } = DefaultSelectionColor;

    internal bool HasSelection
    {
        get;
        private set
        {
            if (field != value)
            {
                field = value;
                HasSelectionChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    internal string SelectedText => FindSelection() is { } selection
        ? GetPlainText(selection)
        : SelectedFieldText ?? "";

    // Whether a double click selects the spaces after a word as well. This is usual on Windows,
    // also in Chrome.
    internal bool SelectSpacesAfterWords { get; set; } = OperatingSystem.IsWindows();

    // The selected text of the form field that the user works with, or null if nothing is selected
    // in it
    private protected virtual string? SelectedFieldText => null;

    // The user or the host has selected something else.
    internal event EventHandler? SelectionChanged;

    internal event EventHandler? HasSelectionChanged;

    internal void SelectAll()
    {
        if (_loadedDocument is { Document: { } document } && (Node?)document.Body is { } body)
        {
            document.Selection.SelectAllChildren(body);
            ReportSelection();
        }
    }

    internal void ClearSelection()
    {
        if (_loadedDocument is { Document.Selection: { RangeCount: > 0 } selection })
        {
            selection.RemoveAllRanges();
            ReportSelection();
        }
    }

    internal async Task Copy()
    {
        if (SelectedFieldText is { } fieldText)
        {
            if (fieldText.Length > 0)
            {
                await CopyText(fieldText);
            }

            return;
        }

        if (_loadedDocument is null || FindSelection() is not { } selection || !Host.IsInWindow)
        {
            return;
        }

        var text = GetPlainText(selection);
        var markup = CreateSelectedMarkup(_loadedDocument, selection, out var pictureUri);
        byte[]? picture = null;
        if (pictureUri is not null)
        {
            var images = _loadedDocument.Images;
            picture = await Task.Run(() => images.EncodePixels(pictureUri));
        }

        await Host.WriteClipboard(new TransferContent(text, markup, picture));
    }

    // The selected content as HTML, or null. If it only consists of a picture, the caller also adds
    // the pixels of the picture, because programs for pictures do not understand HTML.
    private string? CreateSelectedMarkup(LoadedDocument loadedDocument, PageSelection selection, out string? pictureUri)
    {
        // Operating systems need a header or a few other elements around the HTML.
        const int MaximumHeaderSize = 1024;
        pictureUri = null;
        if (SelectedContentBuilder.Build(selection, loadedDocument.Styles) is not { } content)
        {
            return null;
        }

        pictureUri = SinglePicture.FindUri(content);
        var size = Encoding.UTF8.GetByteCount(content.OuterHtml) + MaximumHeaderSize;
        new ImageUnpacker(loadedDocument.Images, Limits.MaximumPasteSize - size).Unpack(content);
        return content.OuterHtml;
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

    private protected PageHit? FindHit(ViewPoint point)
    {
        if (CurrentPage is not { } page)
        {
            return null;
        }

        var scaling = Host.Scaling;
        return PageHitTester.Find(page, new Vector2((float)(point.X * scaling), (float)(point.Y * scaling)));
    }

    // The place for the selection at a point, or null if the user cannot select anything there.
    private protected virtual DomPosition? FindSelectablePosition(ViewPoint point, bool isStart)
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
    private protected PhysicalOffset FindPlace(ViewPoint point)
    {
        var scaling = Host.Scaling;
        return new PhysicalOffset(LayoutUnit.FromPixels(point.X * scaling), LayoutUnit.FromPixels(point.Y * scaling));
    }

    // Starts a selection where the user presses the mouse. If the mouse does not move, this only
    // removes the old selection.
    private void StartDrag(PointerInput pointer)
    {
        if (CurrentPage is not { } page || FindSelectablePosition(pointer.Position, true) is not { } position)
        {
            return;
        }

        // Several clicks on an animated image stop it and play it again, so they do not select it
        // like a word.
        var clickCount = _pressedAnimation is null
            ? pointer.ClickCount
            : 1;
        var continues = pointer.Modifiers.HasFlag(InputModifiers.Shift);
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

    private void ContinueDrag(PointerInput pointer)
    {
        _dragPoint = pointer.WindowPosition;
        ExtendSelection(pointer.Position);
        if (FindDragExcess() == default && FindSelectedContainer(pointer.Position, out _) is null)
        {
            _scrollTimer?.Stop();
            return;
        }

        if (_scrollTimer is null)
        {
            _scrollTimer = Host.CreateTimer(ScrollInterval);
            _scrollTimer.Tick += ScrollToMouse;
        }

        _scrollTimer.Start();
    }

    // The further the mouse is away from the edge, the faster the message moves.
    private void ScrollToMouse()
    {
        if (_drag is not null && Host.ConvertFromWindow(_dragPoint) is { } mouse && ScrollSelectedBox(mouse))
        {
            Host.UpdateLayout();
            ExtendSelection(mouse);
            return;
        }

        var excess = FindDragExcess();
        if (_drag is null || excess == default)
        {
            _scrollTimer?.Stop();
            return;
        }

        Host.FindScrollArea(ScrollAxis.Horizontal)?.MoveBy(excess.WithY(0));
        Host.FindScrollArea(ScrollAxis.Vertical)?.MoveBy(excess.WithX(0));

        // The selection ends at the edge of the visible part. Most containers only move their
        // content with the next layout.
        Host.UpdateLayout();
        if (Host.ConvertFromWindow(_dragPoint - excess) is { } point)
        {
            ExtendSelection(point);
        }
    }

    // How far the mouse is outside the visible part
    private ViewVector FindDragExcess()
    {
        var x = Host.FindScrollArea(ScrollAxis.Horizontal) is { } horizontal && horizontal.ConvertFromWindow(_dragPoint) is { X: var left }
            ? FindExcess(left, horizontal.Size.Width)
            : 0;
        var y = Host.FindScrollArea(ScrollAxis.Vertical) is { } vertical && vertical.ConvertFromWindow(_dragPoint) is { Y: var top }
            ? FindExcess(top, vertical.Size.Height)
            : 0;
        return new ViewVector(x, y);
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

    private void ExtendSelection(ViewPoint point)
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
        Host.RequestDrawing();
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
        var selectionColor = Host.HasFocusInside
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
