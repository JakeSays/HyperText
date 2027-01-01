using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using HyperText.Painting.Printing;
using HyperText.Ui.Avalonia.Html;
using HyperText.Ui.Avalonia.Printing;

namespace HyperText.TestApp.Printing;

// Displays the pages of a message with all options for printing, and saves them as a PDF file.
internal sealed class PrintWindow : Window
{
    private const double SpaceSize = 8;
    private const double OptionsWidth = 300;
    private const double WindowWidth = 1100;
    private const double WindowHeight = 860;
    private const double UnitsPerCentimeter = 96 / 2.54;
    private const decimal PercentPerUnit = 100;

    // The first two entries follow the size of the window.
    private const int WholePageIndex = 0;
    private const int PageWidthIndex = 1;

    private static readonly string[] SizeLabels = ["Default", "A3", "A4", "A5", "Letter", "Legal", "Tabloid"];

    // In the order of the labels
    private static readonly PaperSize[] Sizes = [PaperSize.Default, PaperSize.A3, PaperSize.A4, PaperSize.A5, PaperSize.Letter, PaperSize.Legal, PaperSize.Tabloid];

    // In centimeters. Null stands for the margins of the message itself.
    private static readonly double?[] Margins = [null, 0, 0.5, 1, 1.5, 2, 2.5];
    private static readonly double[] ZoomFactors = [0.25, 0.5, 0.75, 1, 1.5, 2, 4];

    private readonly HtmlControl _control;
    private readonly string? _header;
    private readonly string _title;
    private readonly PrintPreview _preview = new();
    private readonly ScrollViewer _scroller;
    private readonly ComboBox _sizeBox = new() { ItemsSource = SizeLabels, SelectedIndex = 0 };
    private readonly ComboBox _marginBox = new() { ItemsSource = Array.ConvertAll(Margins, DescribeMargin), SelectedIndex = 0 };
    private readonly CheckBox _landscapeBox = new() { Content = "Landscape" };
    private readonly CheckBox _cssSizeBox = new() { Content = "Use the page size of the message" };
    private readonly CheckBox _backgroundBox = new() { Content = "Print backgrounds" };
    private readonly CheckBox _numberBox = new() { Content = "Page numbers" };
    private readonly CheckBox _headerBox = new() { Content = "Sender and subject", IsChecked = true };
    private readonly CheckBox _selectionBox = new() { Content = "Selection only" };
    private readonly NumericUpDown _scaleBox = new() { Value = PercentPerUnit, Minimum = 10, Maximum = 400, Increment = 10, FormatString = "0 '%'" };
    private readonly NumericUpDown _shrinkBox = new() { Value = 1.5m, Minimum = 1, Maximum = 10, Increment = 0.5m };
    private readonly NumericUpDown _unprintableBox = new() { Value = 0, Minimum = 0, Maximum = 5, Increment = 0.1m, FormatString = "0.0 'cm'" };
    private readonly TextBox _styleSheetBox = new() { AcceptsReturn = true, Height = 120, PlaceholderText = "@page { @top-left { content: 'text' } }", FontFamily = FontFamily.Parse("monospace") };
    private readonly ComboBox _zoomBox = new() { SelectedIndex = WholePageIndex };
    private readonly Button _saveButton = new() { Content = "Save PDF…", IsEnabled = false };
    private readonly TextBlock _status = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _page = new() { VerticalAlignment = VerticalAlignment.Center };

    private CancellationTokenSource? _preparation;

    // The header is null if there is none, for example for a new message.
    public PrintWindow(HtmlControl control, string title, string? header)
    {
        _control = control;
        _title = title;
        _header = header;
        Title = $"Print: {title}";
        Width = WindowWidth;
        Height = WindowHeight;
        _headerBox.IsVisible = header is not null;
        _selectionBox.IsEnabled = control.HasSelection;
        _scroller = new ScrollViewer
        {
            Content = _preview,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            Background = Brushes.LightGray,
        };
        _zoomBox.ItemsSource = (string[])["Whole page", "Page width", .. Array.ConvertAll(ZoomFactors, static factor => $"{factor:P0}")];
        Content = CreateContent();
        AddHandlers();
    }

    protected override async void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        await Prepare();
    }

    protected override void OnClosed(EventArgs e)
    {
        _preparation?.Cancel();
        base.OnClosed(e);
    }

    private static string DescribeMargin(double? margin)
    {
        return margin is null
            ? "From the message"
            : $"{margin} cm";
    }

    private static StackPanel CreateField(string label, Control field)
    {
        field.HorizontalAlignment = HorizontalAlignment.Stretch;
        return new StackPanel { Spacing = SpaceSize / 2, Children = { new TextBlock { Text = label }, field } };
    }

    private DockPanel CreateContent()
    {
        var options = new StackPanel
        {
            Margin = new Thickness(SpaceSize),
            Spacing = SpaceSize,
            Children =
            {
                CreateField("Paper", _sizeBox),
                _landscapeBox,
                _cssSizeBox,
                CreateField("Margins", _marginBox),
                CreateField("Edge that the printer cannot print on", _unprintableBox),
                CreateField("Scale", _scaleBox),
                CreateField("Largest factor to shrink a wide message", _shrinkBox),
                _backgroundBox,
                _numberBox,
                _headerBox,
                _selectionBox,
                CreateField("Style sheet", _styleSheetBox),
            },
        };
        var optionScroller = new ScrollViewer { Content = options, Width = OptionsWidth };
        var toolbar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = SpaceSize,
            Margin = new Thickness(SpaceSize),
            Children = { _saveButton, _zoomBox, _page, _status },
        };
        DockPanel.SetDock(toolbar, Dock.Top);
        DockPanel.SetDock(optionScroller, Dock.Left);
        return new DockPanel { Children = { toolbar, optionScroller, _scroller } };
    }

    // Every change of an option creates the pages again.
    private void AddHandlers()
    {
        foreach (var box in (ComboBox[])[_sizeBox, _marginBox])
        {
            box.SelectionChanged += async (_, _) => await Prepare();
        }

        foreach (var box in (CheckBox[])[_landscapeBox, _cssSizeBox, _backgroundBox, _numberBox, _headerBox, _selectionBox])
        {
            box.IsCheckedChanged += async (_, _) => await Prepare();
        }

        foreach (var box in (NumericUpDown[])[_scaleBox, _shrinkBox, _unprintableBox])
        {
            box.ValueChanged += async (_, _) => await Prepare();
        }

        _styleSheetBox.TextChanged += async (_, _) => await Prepare();
        _saveButton.Click += async (_, _) => await Save();
        _zoomBox.SelectionChanged += (_, _) => ChangeZoom();
        _scroller.SizeChanged += (_, _) => ChangeZoom();
        _preview.PropertyChanged += (_, e) =>
        {
            if (e.Property == PrintPreview.CurrentPageProperty)
            {
                DescribePage();
            }
        };
    }

    private PrintOptions CreateOptions()
    {
        return new PrintOptions
        {
            PaperSize = Sizes[_sizeBox.SelectedIndex],
            IsLandscape = _landscapeBox.IsChecked is true,
            UseCssPageSize = _cssSizeBox.IsChecked is true,
            Margins = Margins[_marginBox.SelectedIndex] is { } margin
                ? new PageMargins(margin * UnitsPerCentimeter)
                : null,
            UnprintableMargin = (double)(_unprintableBox.Value ?? 0) * UnitsPerCentimeter,
            Scale = (double)((_scaleBox.Value ?? PercentPerUnit) / PercentPerUnit),
            MaximumShrinkFactor = (double)(_shrinkBox.Value ?? 1),
            PrintBackgrounds = _backgroundBox.IsChecked is true,
            ShowPageNumbers = _numberBox.IsChecked is true,
            SelectionOnly = _selectionBox.IsChecked is true,
            StyleSheet = _styleSheetBox.Text,
            Header = _headerBox.IsChecked is true
                ? _header
                : null,
        };
    }

    private async Task Prepare()
    {
        _preparation?.Cancel();
        using var preparation = new CancellationTokenSource();
        _preparation = preparation;
        var start = TimeProvider.System.GetTimestamp();
        var message = await _control.Paginate(CreateOptions(), preparation.Token);
        if (_preparation != preparation)
        {
            return;
        }

        _preparation = null;
        if (preparation.IsCancellationRequested)
        {
            return;
        }

        var time = TimeProvider.System.GetElapsedTime(start);
        _preview.Document = message;
        _saveButton.IsEnabled = !message.PageSizes.IsEmpty;
        _status.Text = $"{time.TotalMilliseconds:0} ms, {message.Outcome}";
        ChangeZoom();
        DescribePage();
    }

    private void ChangeZoom()
    {
        _preview.Zoom = _zoomBox.SelectedIndex switch
        {
            WholePageIndex => _preview.FindFittingZoom(_scroller.Bounds.Size, true),
            PageWidthIndex => _preview.FindFittingZoom(_scroller.Bounds.Size, false),
            _ => ZoomFactors[_zoomBox.SelectedIndex - PageWidthIndex - 1],
        };
    }

    private void DescribePage()
    {
        _page.Text = _preview.Document is { PageSizes.IsEmpty: false } message
            ? $"Page {_preview.CurrentPage + 1} of {message.PageSizes.Length}"
            : "";
    }

    private async Task Save()
    {
        if (_preview.Document is not { } message)
        {
            return;
        }

        var options = new FilePickerSaveOptions
        {
            Title = "Save PDF",
            SuggestedFileName = "message.pdf",
            FileTypeChoices = [new FilePickerFileType("PDF") { Patterns = ["*.pdf"] }],
        };
        if (await StorageProvider.SaveFilePickerAsync(options) is not { } file || file.TryGetLocalPath() is not { } path)
        {
            return;
        }

        try
        {
            await Task.Run(() =>
            {
                using var stream = File.Create(path);
                message.WritePdf(stream, new PdfDetails { Title = _title });
            });
            _status.Text = $"Saved to {path}.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _status.Text = exception.Message;
        }
    }
}
