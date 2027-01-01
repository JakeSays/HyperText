using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.VisualTree;
using HyperText.Painting.Loading;
using HyperText.Ui.Avalonia.Viewer;

namespace HyperText.TestApp.Source;

// Displays the source of a document with colors and an optional formatting, as a page in a viewer
// of its own.
internal sealed class SourceView : DockPanel
{
    private const double SpaceSize = 8;

    private readonly CheckBox _formatBox = new() { Content = "Formatted", IsChecked = true };
    private readonly TextBlock _status = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly SearchBar _search;

    private string _source = "";
    private SourceLanguage _language;

    // Whether the viewer still displays something else. A large source needs some time, so this
    // waits until the user can see it.
    private bool _isOutdated;

    // Counts the changes, because only the last one matters.
    private int _changeCount;

    // For the colors, the zoom and the like
    public HtmlViewer Viewer { get; } = new();

    public SourceView()
    {
        _search = new SearchBar(Viewer, "Find in source");
        var toolbar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = SpaceSize,
            Margin = new Thickness(SpaceSize),
            Children = { _formatBox, _search, _status },
        };
        SetDock(toolbar, Dock.Top);
        var scroller = new ScrollViewer { Content = Viewer, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Children.AddRange([toolbar, scroller]);
        ToolTip.SetTip(_formatBox, "Put each block and each CSS rule on a line of its own");
        _formatBox.IsCheckedChanged += (_, _) => Invalidate();
    }

    public void Show(string source, SourceLanguage language)
    {
        if (source != _source || language != _language)
        {
            _source = source;
            _language = language;
            _formatBox.IsEnabled = language is not SourceLanguage.PlainText;
            Invalidate();
        }
    }

    public void OpenSearch()
    {
        _search.Open();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _ = Update();
    }

    private void Invalidate()
    {
        _isOutdated = true;
        _changeCount++;
        if (this.IsAttachedToVisualTree())
        {
            _ = Update();
        }
    }

    private async Task Update()
    {
        if (!_isOutdated)
        {
            return;
        }

        _isOutdated = false;
        var number = _changeCount;
        var source = _source;
        var language = _language;
        var isFormatted = _formatBox.IsChecked is true;
        var page = await Task.Run(() => SourcePage.Create(source, language, isFormatted));
        if (number != _changeCount)
        {
            return;
        }

        var outcome = await Viewer.Load(page);
        if (outcome is LoadOutcome.Canceled)
        {
            return;
        }

        _status.Text = outcome is LoadOutcome.Complete
            ? ""
            : "The end of the source is missing, because it is too long.";
        _search.Repeat();
    }
}
