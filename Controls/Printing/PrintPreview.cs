using System;
using System.Drawing;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using HyperText.Painting.Printing;
using Brushes = Avalonia.Media.Brushes;
using Pen = Avalonia.Media.Pen;
using Size = Avalonia.Size;

namespace HyperText.Controls.Printing;

/// <summary>
/// Displays the pages of a message as sheets of paper, one below the other. It reports the size
/// that all pages need, so it is usually inside a <see cref="ScrollViewer" />.
/// </summary>
public sealed class PrintPreview : Control
{
    private const double DefaultZoom = 1;
    private const double DefaultSpacing = 16;

    /// <summary>Defines the property <see cref="Document" />.</summary>
    public static readonly StyledProperty<PaginatedDocument?> DocumentProperty =
        AvaloniaProperty.Register<PrintPreview, PaginatedDocument?>(nameof(Document));

    /// <summary>Defines the property <see cref="Zoom" />.</summary>
    public static readonly StyledProperty<double> ZoomProperty =
        AvaloniaProperty.Register<PrintPreview, double>(nameof(Zoom), DefaultZoom, validate: static zoom => zoom > 0 && double.IsFinite(zoom));

    /// <summary>Defines the property <see cref="Spacing" />.</summary>
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<PrintPreview, double>(nameof(Spacing), DefaultSpacing, validate: static spacing => spacing >= 0 && double.IsFinite(spacing));

    /// <summary>Defines the property <see cref="PaperBorder" />.</summary>
    public static readonly StyledProperty<IBrush?> PaperBorderProperty =
        AvaloniaProperty.Register<PrintPreview, IBrush?>(nameof(PaperBorder), Brushes.Gray);

    /// <summary>Defines the property <see cref="CurrentPage" />.</summary>
    public static readonly DirectProperty<PrintPreview, int> CurrentPageProperty =
        AvaloniaProperty.RegisterDirect<PrintPreview, int>(nameof(CurrentPage), preview => preview.CurrentPage);

    private int _currentPage;

    // The part of the preview that the user sees
    private Rect _viewport;

    /// <summary>The pages, or null for an empty preview.</summary>
    public PaginatedDocument? Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }

    /// <summary>The factor for the size of the pages. The default is 1.</summary>
    public double Zoom
    {
        get => GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    /// <summary>
    /// The distance between two pages, and around them. The default is 16, and the zoom does not
    /// change it.
    /// </summary>
    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    /// <summary>The color of the line around each page, or null. The default is gray.</summary>
    public IBrush? PaperBorder
    {
        get => GetValue(PaperBorderProperty);
        set => SetValue(PaperBorderProperty, value);
    }

    /// <summary>The number of the page in the middle of the visible part, starting at 0.</summary>
    public int CurrentPage
    {
        get => _currentPage;
        private set => SetAndRaise(CurrentPageProperty, ref _currentPage, value);
    }

    static PrintPreview()
    {
        AffectsMeasure<PrintPreview>(DocumentProperty, ZoomProperty, SpacingProperty);
        AffectsRender<PrintPreview>(DocumentProperty, ZoomProperty, SpacingProperty, PaperBorderProperty);
    }

    /// <summary>Finds the place of a page in the preview.</summary>
    /// <param name="page">The number of the page, starting at 0.</param>
    /// <returns>The edges of the paper.</returns>
    public Rect FindPageBounds(int page)
    {
        if (Document is not { } document)
        {
            throw new InvalidOperationException("The preview does not have any pages.");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(page);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(page, document.PageSizes.Length);
        var top = Spacing;
        for (var i = 0; i < page; i++)
        {
            top += (document.PageSizes[i].Height * Zoom) + Spacing;
        }

        return CreatePageBounds(document.PageSizes[page], top);
    }

    /// <summary>Scrolls to the start of a page.</summary>
    /// <param name="page">The number of the page, starting at 0.</param>
    public void ScrollToPage(int page)
    {
        var bounds = FindPageBounds(page);

        // The edge above the page also becomes visible, and with the height of the viewport, the
        // page is at its top.
        var area = new Rect(bounds.X, bounds.Y - Spacing, bounds.Width, Math.Max(_viewport.Height, 1));
        this.BringIntoView(area);
    }

    /// <summary>Finds the zoom with which the pages fit into an area.</summary>
    /// <param name="area">
    /// The size of the area, usually the viewport of the <see cref="ScrollViewer" />.
    /// </param>
    /// <param name="wholePage">
    /// Whether a whole page fits into the area, and not only its width.
    /// </param>
    /// <returns>The zoom for the largest page. The result is 1 if the preview is empty.</returns>
    public double FindFittingZoom(Size area, bool wholePage)
    {
        const double MinimumZoom = 0.05;
        const int SideCount = 2;
        if (Document is not { PageSizes.IsEmpty: false } document)
        {
            return DefaultZoom;
        }

        var zoom = double.PositiveInfinity;
        foreach (var size in document.PageSizes)
        {
            zoom = Math.Min(zoom, (area.Width - (SideCount * Spacing)) / size.Width);
            if (wholePage)
            {
                zoom = Math.Min(zoom, (area.Height - (SideCount * Spacing)) / size.Height);
            }
        }

        return Math.Max(zoom, MinimumZoom);
    }

    /// <summary>Draws the visible pages.</summary>
    /// <param name="context">The target.</param>
    public override void Render(DrawingContext context)
    {
        if (Document is not { } document)
        {
            return;
        }

        var pen = PaperBorder is { } brush
            ? new Pen(brush)
            : null;
        var top = Spacing;
        for (var i = 0; i < document.PageSizes.Length; i++)
        {
            var bounds = CreatePageBounds(document.PageSizes[i], top);
            context.DrawRectangle(Brushes.White, pen, bounds);
            context.Custom(new PagePreviewOperation(bounds, document.GetDisplayList(i), Zoom));
            top = bounds.Bottom + Spacing;
        }
    }

    /// <summary>Finds the size of all pages together.</summary>
    /// <param name="availableSize">The size of the container, which does not matter.</param>
    /// <returns>The size.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        const int SideCount = 2;
        if (Document is not { PageSizes.IsEmpty: false } document)
        {
            return default;
        }

        var width = 0d;
        var height = Spacing;
        foreach (var size in document.PageSizes)
        {
            width = Math.Max(width, size.Width * Zoom);
            height += (size.Height * Zoom) + Spacing;
        }

        return new Size(width + (SideCount * Spacing), height);
    }

    /// <summary>Uses all of the place that the container assigns.</summary>
    /// <param name="finalSize">The size of the place.</param>
    /// <returns>The same size.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        UpdateCurrentPage();
        return finalSize;
    }

    /// <summary>Starts to follow the visible part.</summary>
    /// <param name="e">The new place in the application.</param>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        EffectiveViewportChanged += OnViewportChanged;
    }

    /// <summary>Stops to follow the visible part.</summary>
    /// <param name="e">The previous place in the application.</param>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        EffectiveViewportChanged -= OnViewportChanged;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnViewportChanged(object? sender, EffectiveViewportChangedEventArgs e)
    {
        _viewport = e.EffectiveViewport;
        UpdateCurrentPage();
    }

    // The pages are in the middle of the preview.
    private Rect CreatePageBounds(SizeF size, double top)
    {
        var width = size.Width * Zoom;
        return new Rect(Math.Max(Spacing, (Bounds.Width - width) / 2), top, width, size.Height * Zoom);
    }

    private void UpdateCurrentPage()
    {
        if (Document is not { PageSizes.IsEmpty: false } document)
        {
            CurrentPage = 0;
            return;
        }

        var middle = _viewport.Center.Y;
        var top = Spacing;
        var page = 0;
        while (page < document.PageSizes.Length - 1)
        {
            top += (document.PageSizes[page].Height * Zoom) + Spacing;
            if (top > middle)
            {
                break;
            }

            page++;
        }

        CurrentPage = page;
    }
}
