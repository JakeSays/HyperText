using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using HyperText.Editing.Email;
using HyperText.Painting;
using HyperText.Painting.Loading;
using HyperText.TestApp.Editor;
using HyperText.TestApp.Messages;
using HyperText.TestApp.Printing;
using HyperText.TestApp.Settings;
using HyperText.TestApp.Source;
using HyperText.TestApp.Tree;
using HyperText.Ui.Avalonia.Html;
using HyperText.Ui.Avalonia.Viewer;
using HyperText.Ui.Common.Fields;
using HyperText.Ui.Common.Html;

namespace HyperText.TestApp;

// The window with the list of messages, the current message, its source and its tree
internal sealed class MainWindow : Window
{
    private const double SpaceSize = 8;
    private const double ListWidth = 320;
    private const double WindowWidth = 1280;
    private const double WindowHeight = 860;

    // The list grows in steps, because every change costs time in the window.
    private const int EntriesPerStep = 200;

    private static readonly double[] ZoomFactors = [0.5, 0.75, 1, 1.25, 1.5, 2, 3];
    private static readonly double[] Widths = [0, 320, 480, 600, 800, 1000];

    // How often animated images play. If the number is null, the image itself decides.
    private static readonly int?[] LoopCounts = [null, 1, 2, 3, 10];

    private readonly HtmlViewer _viewer = new();
    private readonly SearchBar _search;
    private readonly ObservableCollection<MessageEntry> _entries = [];
    private readonly ListBox _list = new();
    private readonly TextBlock _title = new() { FontSize = 18, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly TextBlock _description = new() { Foreground = Brushes.Gray, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly TextBlock _status = new() { Margin = new Thickness(SpaceSize, SpaceSize / 2) };
    private readonly TextBlock _link = new() { Margin = new Thickness(SpaceSize, SpaceSize / 2), TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly SourceView _source = new();
    private readonly DocumentTree _tree = new();
    private readonly TimePanel _times;
    private readonly Button _remoteButton = new() { Content = "Show remote pictures", IsEnabled = false };
    private readonly CheckBox _cssBox = new() { Content = "Keep original CSS in replies" };
    private readonly Button _chromeButton = new() { Content = "Open in Chrome", IsEnabled = false };
    private readonly Button _replyButton = new() { Content = "Reply", IsEnabled = false };
    private readonly Button _forwardButton = new() { Content = "Forward", IsEnabled = false };
    private readonly Button _editButton = new() { Content = "Edit", IsEnabled = false };
    private readonly Button _printButton = new() { Content = "Print", IsEnabled = false };

    private OpenedMessage? _message;
    private MessageResources? _resources;
    private CancellationTokenSource? _listing;

    public MainWindow()
    {
        _search = new SearchBar(_viewer);
        _times = new TimePanel(_viewer);
        Title = "HyperText TestApp";
        Width = WindowWidth;
        Height = WindowHeight;
        Content = CreateContent();
        _viewer.LinkActivated += OnLinkActivated;
        _source.Viewer.LinkActivated += OnLinkActivated;
        _viewer.FormSubmitted += OnFormSubmitted;
        _viewer.PropertyChanged += OnViewerChanged;
        _viewer.SelectionChanged += (_, _) => DescribeSelection();
        AddHandler(KeyDownEvent, OnShortcut, RoutingStrategies.Tunnel);
        _list.SelectionChanged += OnEntrySelected;
        _remoteButton.Click += (_, _) => ShowRemoteFiles();
        _chromeButton.Click += (_, _) => OpenChrome();
        _replyButton.Click += async (_, _) => await OpenEditor(EditorPurpose.Reply);
        _forwardButton.Click += async (_, _) => await OpenEditor(EditorPurpose.Forward);
        _editButton.Click += async (_, _) => await OpenEditor(EditorPurpose.Edit);
        _printButton.Click += (_, _) => Print();
        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DropEvent, OnDrop);
    }

    // Opens files and folders, for example from the command line.
    public void OpenPaths(string[] paths)
    {
        if (paths.Length == 0)
        {
            _status.Text = "Open a message or a folder, or drop one here.";
            return;
        }

        _ = List(paths);
    }

    private Control CreateContent()
    {
        var toolbar = CreateToolbar();
        DockPanel.SetDock(toolbar, Dock.Top);
        var statusLine = new DockPanel { Children = { _status, _link } };
        DockPanel.SetDock(statusLine, Dock.Bottom);
        var body = new Grid { ColumnDefinitions = new ColumnDefinitions($"{ListWidth},4,*") };
        ConfigureList();
        var splitter = new GridSplitter();
        Grid.SetColumn(splitter, 1);
        var tabs = CreateTabs();
        Grid.SetColumn(tabs, 2);
        body.Children.AddRange([_list, splitter, tabs]);
        return new DockPanel { Children = { toolbar, statusLine, body } };
    }

    private WrapPanel CreateToolbar()
    {
        var openButton = new Button { Content = "Open message…" };
        openButton.Click += async (_, _) => await ChooseFiles();
        var folderButton = new Button { Content = "Open folder…" };
        folderButton.Click += async (_, _) => await ChooseFolder();
        var newButton = new Button { Content = "New message" };
        newButton.Click += async (_, _) => await new EditorWindow(_viewer).Start();
        var settingsButton = new Button { Content = "Settings…" };
        settingsButton.Click += (_, _) => OpenSettings();
        var zoomBox = new ComboBox { ItemsSource = Array.ConvertAll(ZoomFactors, factor => $"{factor:P0}"), SelectedIndex = Array.IndexOf(ZoomFactors, 1) };
        zoomBox.SelectionChanged += (_, _) => _viewer.Zoom = ZoomFactors[zoomBox.SelectedIndex];
        var widthBox = new ComboBox { ItemsSource = Array.ConvertAll(Widths, DescribeWidth), SelectedIndex = 0 };
        widthBox.SelectionChanged += (_, _) => ChangeWidth(Widths[widthBox.SelectedIndex]);
        var darkBox = new CheckBox { Content = "Dark" };
        darkBox.IsCheckedChanged += (_, _) => ChangeColors(darkBox.IsChecked is true);
        var recolorBox = new CheckBox { Content = "Recolor" };
        ToolTip.SetTip(recolorBox, "Use dark colors for messages that do not have a dark design");
        recolorBox.IsCheckedChanged += (_, _) => _viewer.UnsupportedDarkMode = recolorBox.IsChecked is true
            ? UnsupportedDarkMode.Recolor
            : UnsupportedDarkMode.ShowAsDesigned;
        var animationBox = new CheckBox { Content = "Animations", IsChecked = true };
        animationBox.IsCheckedChanged += (_, _) => _viewer.PlayAnimations = animationBox.IsChecked is true;
        var placeholderBox = new CheckBox { Content = "Placeholders", IsChecked = true };
        ToolTip.SetTip(placeholderBox, "Show a frame in place of images that are not downloaded");
        placeholderBox.IsCheckedChanged += (_, _) => _viewer.ShowImagePlaceholders = placeholderBox.IsChecked is true;
        var cursorBox = new CheckBox { Content = "Cursors", IsChecked = true };
        ToolTip.SetTip(cursorBox, "Let messages replace the mouse pointer by an image, or hide it");
        cursorBox.IsCheckedChanged += (_, _) => _viewer.UseCustomCursors = cursorBox.IsChecked is true;
        var formBox = new CheckBox { Content = "Forms" };
        ToolTip.SetTip(formBox, "Fill out the forms in messages");
        formBox.IsCheckedChanged += (_, _) => _viewer.InputEnabled = formBox.IsChecked is true;
        var loopBox = new ComboBox { ItemsSource = Array.ConvertAll(LoopCounts, DescribeLoops), SelectedIndex = 0 };
        loopBox.SelectionChanged += (_, _) => _viewer.AnimationLoopCount = LoopCounts[loopBox.SelectedIndex];
        return new WrapPanel
        {
            ItemSpacing = SpaceSize,
            LineSpacing = SpaceSize,
            Margin = new Thickness(SpaceSize),
            Children =
            {
                openButton,
                folderButton,
                newButton,
                _replyButton,
                _forwardButton,
                _editButton,
                _printButton,
                _cssBox,
                _remoteButton,
                AddLabel("Zoom", zoomBox),
                AddLabel("Width", widthBox),
                darkBox,
                recolorBox,
                animationBox,
                loopBox,
                placeholderBox,
                cursorBox,
                formBox,
                settingsButton,
                _chromeButton,
                _search,
            },
        };
    }

    // Both stay together at the end of a line.
    private static StackPanel AddLabel(string text, Control field)
    {
        var label = new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center };
        return new StackPanel { Orientation = Orientation.Horizontal, Spacing = SpaceSize, Children = { label, field } };
    }

    private static string DescribeWidth(double width)
    {
        return width == 0
            ? "Window"
            : $"{width:0}";
    }

    private static string DescribeLoops(int? count)
    {
        return count is null
            ? "Loops of the file"
            : $"{count} ×";
    }

    private void ConfigureList()
    {
        _list.ItemsSource = _entries;
        _list.ItemTemplate = new FuncDataTemplate<MessageEntry>((entry, _) => CreateEntry(entry), false);
    }

    private static Control CreateEntry(MessageEntry? entry)
    {
        if (entry is null)
        {
            return new TextBlock();
        }

        var date = new TextBlock { Text = $"{entry.Date.LocalDateTime:d}", Foreground = Brushes.Gray };
        DockPanel.SetDock(date, Dock.Right);
        var sender = new TextBlock { Text = entry.Sender, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
        var subject = new TextBlock { Text = entry.Subject, TextTrimming = TextTrimming.CharacterEllipsis };
        return new StackPanel { Children = { new DockPanel { Children = { date, sender } }, subject } };
    }

    private TabControl CreateTabs()
    {
        var scroller = new ScrollViewer
        {
            Content = _viewer,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        };
        var header = new StackPanel { Margin = new Thickness(SpaceSize), Children = { _title, _description } };
        DockPanel.SetDock(header, Dock.Top);
        return new TabControl
        {
            Items =
            {
                new TabItem { Header = "Message", Content = new DockPanel { Children = { header, scroller } } },
                new TabItem { Header = "Source", Content = _source },
                new TabItem { Header = "Tree", Content = _tree },
                new TabItem { Header = "Times", Content = _times },
            },
        };
    }

    private async Task ChooseFiles()
    {
        var types = new List<FilePickerFileType>
        {
            new("Messages, pages and SVG images") { Patterns = ["*.eml", "*.html", "*.htm", "*.xhtml", "*.svg"] },
        };
        var options = new FilePickerOpenOptions { Title = "Open message", AllowMultiple = true, FileTypeFilter = types };
        await OpenItems([.. await StorageProvider.OpenFilePickerAsync(options)]);
    }

    private async Task ChooseFolder()
    {
        var options = new FolderPickerOpenOptions { Title = "Open folder" };
        await OpenItems([.. await StorageProvider.OpenFolderPickerAsync(options)]);
    }

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        await OpenItems(e.DataTransfer.TryGetFiles() ?? []);
    }

    private async Task OpenItems(IStorageItem[] items)
    {
        var paths = new List<string>();
        foreach (var item in items)
        {
            if (item.TryGetLocalPath() is { } path)
            {
                paths.Add(path);
            }
        }

        if (paths.Count > 0)
        {
            await List([.. paths]);
        }
    }

    // Fills the list while the files are read. The newest message is at the top in the end.
    private async Task List(string[] paths)
    {
        _listing?.Cancel();
        var listing = new CancellationTokenSource();
        _listing = listing;
        _entries.Clear();
        _status.Text = "Reading…";
        var entries = await Task.Run(() => ReadEntries(paths, listing.Token), listing.Token);
        if (listing.IsCancellationRequested)
        {
            return;
        }

        for (var i = 0; i < entries.Count && !listing.IsCancellationRequested; i += EntriesPerStep)
        {
            foreach (var entry in entries.GetRange(i, int.Min(EntriesPerStep, entries.Count - i)))
            {
                _entries.Add(entry);
            }

            if (i == 0 && _entries.Count > 0)
            {
                _list.SelectedIndex = 0;
            }

            // The window stays usable in between.
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
        }

        if (entries.Count == 0)
        {
            _status.Text = "The folder does not contain any messages.";
        }
    }

    private static List<MessageEntry> ReadEntries(string[] paths, CancellationToken cancellationToken)
    {
        var entries = new List<MessageEntry>();
        foreach (var path in paths)
        {
            var files = Directory.Exists(path)
                ? Directory.GetFiles(path)
                : [path];
            foreach (var file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (File.Exists(file) && MessageEntry.IsSupported(file))
                {
                    entries.Add(MessageEntry.Read(file));
                }
            }
        }

        entries.Sort((first, second) => second.Date.CompareTo(first.Date));
        return entries;
    }

    private async void OnEntrySelected(object? sender, SelectionChangedEventArgs e)
    {
        if (_list.SelectedItem is MessageEntry entry)
        {
            await Open(entry);
        }
    }

    private async Task Open(MessageEntry entry)
    {
        OpenedMessage message;
        var limits = _viewer.Limits.SvgFiles;
        try
        {
            message = await Task.Run(() => OpenedMessage.Read(entry.Path, limits));
        }
        catch (Exception exception) when (exception is IOException or FormatException or UnauthorizedAccessException)
        {
            _status.Text = exception.Message;
            return;
        }

        _message = message;
        _resources = new MessageResources(message);
        _viewer.ResourceProvider = _resources;
        _title.Text = message.Title;
        _description.Text = message.Description;
        var language = message.Picture is null
            ? SourceLanguage.Html
            : SourceLanguage.Xml;
        _source.Show(message.Source, language);
        _times.ChangeMessage(message);
        _remoteButton.IsEnabled = true;
        _chromeButton.IsEnabled = true;
        _replyButton.IsEnabled = true;
        _forwardButton.IsEnabled = true;
        _editButton.IsEnabled = true;
        _printButton.IsEnabled = true;
        var start = TimeProvider.System.GetTimestamp();
        var outcome = await _viewer.Load(message.Markup, message.Uri);
        if (outcome is LoadOutcome.Canceled || _message != message)
        {
            return;
        }

        var time = TimeProvider.System.GetElapsedTime(start);
        _tree.Show(message.Picture?.Document ?? _viewer.Document);
        _status.Text = $"{time.TotalMilliseconds:0} ms, {message.Source.Length:N0} characters, {outcome}";
        _search.Repeat();
    }

    private void OnShortcut(object? sender, KeyEventArgs e)
    {
        if (e is { Key: Key.F, KeyModifiers: KeyModifiers.Control })
        {
            OpenSearch();
            e.Handled = true;
        }
        else if (e is { Key: Key.P, KeyModifiers: KeyModifiers.Control })
        {
            Print();
            e.Handled = true;
        }
    }

    // The source has a search of its own, which is only visible with it.
    private void OpenSearch()
    {
        if (_source.IsAttachedToVisualTree())
        {
            _source.OpenSearch();
        }
        else
        {
            _search.Open();
        }
    }

    private void ChangeColors(bool isDark)
    {
        var scheme = isDark
            ? ColorScheme.Dark
            : ColorScheme.Light;
        _viewer.ColorScheme = scheme;
        _source.Viewer.ColorScheme = scheme;
    }

    private void Print()
    {
        if (_message is not null)
        {
            new PrintWindow(_viewer, _message.Title, PrintHeader.Create(_message)).Show();
        }
    }

    private void DescribeSelection()
    {
        if (_viewer.HasSelection)
        {
            _status.Text = $"{_viewer.SelectedText.Length:N0} characters selected";
        }
    }

    private void ShowRemoteFiles()
    {
        if (_resources is null)
        {
            return;
        }

        _resources.AllowsRemoteFiles = true;
        _remoteButton.IsEnabled = false;
        _viewer.ReloadResources();
    }

    private void OpenChrome()
    {
        if (_message is not null && !ChromeLauncher.Open(_message))
        {
            _status.Text = "Chrome is not installed.";
        }
    }

    // Opens the current message in the editor, with the same permission for files from the
    // internet.
    private async Task OpenEditor(EditorPurpose purpose)
    {
        if (_message is not null && _resources is not null)
        {
            var css = _cssBox.IsChecked is true
                ? QuotedCss.KeepOriginal
                : QuotedCss.Override;
            await new EditorWindow(_viewer).Start(_message, _resources, purpose, css);
        }
    }

    // Other limits need a new start of the message.
    private void OpenSettings()
    {
        var window = new SettingsWindow(_viewer);
        window.Applied += async (_, _) =>
        {
            if (_list.SelectedItem is MessageEntry entry)
            {
                await Open(entry);
            }
        };
        window.Show();
    }

    // The width for the message, or zero for that of the window
    private void ChangeWidth(double width)
    {
        _viewer.Width = width == 0
            ? double.NaN
            : width;
        _viewer.HorizontalAlignment = width == 0
            ? HorizontalAlignment.Stretch
            : HorizontalAlignment.Center;
    }

    private void OnViewerChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == HtmlControl.HoveredLinkProperty || e.Property == HtmlViewer.FocusedLinkProperty)
        {
            _link.Text = _viewer.HoveredLink ?? _viewer.FocusedLink;
        }
    }

    // The application only displays the URI. A mail program would display a question, or open the
    // URI in the browser.
    private void OnLinkActivated(object? sender, LinkEventArgs e)
    {
        _status.Text = $"Link: {e.Uri}";
    }

    // The data does not go anywhere.
    private void OnFormSubmitted(object? sender, FormSubmittedEventArgs e)
    {
        _status.Text = $"Form: {e.Submission.Uri.Href}";
    }
}
