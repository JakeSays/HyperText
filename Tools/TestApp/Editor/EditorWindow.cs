using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using HyperText.Controls.Email;
using HyperText.Controls.Viewer;
using HyperText.Editing.Email;
using HyperText.Editing.Formats;
using HyperText.Painting;
using HyperText.Parsing;
using HyperText.TestApp.Messages;
using HyperText.TestApp.Printing;
using HyperText.TestApp.Source;
using MimeKit;

namespace HyperText.TestApp.Editor;

// A window for writing a message
internal sealed class EditorWindow : Window
{
    private const double SpaceSize = 8;
    private const double WindowWidth = 1000;
    private const double WindowHeight = 760;
    private const int SourceTab = 1;

    private readonly EmailEditor _editor = new()
    {
        // Common in mail programs
        DefaultTextFormat = new TextFormat("Arial, sans-serif", 11),
        UnsupportedDarkMode = UnsupportedDarkMode.Recolor,
    };

    private readonly TextBox _to = new() { PlaceholderText = "To" };
    private readonly TextBox _subject = new() { PlaceholderText = "Subject" };
    private readonly TextBlock _status = new() { Margin = new Thickness(SpaceSize, SpaceSize / 2) };
    private readonly SourceView _source = new();
    private readonly TabControl _tabs = new();
    private readonly SearchBar _search;

    private readonly List<MailAttachment> _attachments = [];
    private readonly Button _attachmentButton = new() { IsVisible = false };

    // The message with the pictures that the text can refer to
    private MimeMessage? _original;

    // The editor has the same settings as the viewer, or the usual ones if the argument is null.
    public EditorWindow(HtmlViewer? viewer = null)
    {
        if (viewer is not null)
        {
            _editor.DefaultFontFamily = viewer.DefaultFontFamily;
            _editor.DefaultFontSize = viewer.DefaultFontSize;
            _editor.Limits = viewer.Limits;
        }

        Title = "Write";
        Width = WindowWidth;
        Height = WindowHeight;
        _search = new SearchBar(_editor) { IsVisible = false, Margin = new Thickness(SpaceSize, 0, SpaceSize, SpaceSize) };
        Content = CreateContent();
        AddHandler(KeyDownEvent, OnShortcut, RoutingStrategies.Tunnel);
        _editor.StateChanged += (_, _) => DescribeState();
        _editor.LinkActivated += (_, e) => _status.Text = $"Link: {e.Address}";
        _editor.FilesReceived += async (_, e) => await Attach(e.Items);
        _attachmentButton.Click += (_, _) =>
        {
            _attachments.Clear();
            ShowAttachments();
        };
        _tabs.SelectionChanged += (_, _) => ShowSource();
    }

    // Starts an empty message.
    public async Task Start()
    {
        Show();
        await _editor.StartDocument();
        _editor.Focus();
    }

    // Changes a message that already exists, or starts one with a copy of it.
    public async Task Start(OpenedMessage message, MessageResources resources, EditorPurpose purpose, QuotedCss css)
    {
        _editor.QuotedCss = css;
        _original = message.Mail;
        _editor.ResourceProvider = resources;
        Show();
        switch (purpose)
        {
            case EditorPurpose.Edit:
                _subject.Text = message.Title;
                await _editor.Load(message.Markup, message.Address);
                break;
            case EditorPurpose.Reply:
                _to.Text = message.Mail is null
                    ? ""
                    : MessageHeaders.FindReplyAddress(message.Mail);
                _subject.Text = MessageHeaders.CreateReplySubject(message.Title);
                var replyIntroduction = message.Mail is null
                    ? ""
                    : MessageHeaders.CreateReplyIntroduction(message.Mail);
                await _editor.StartReply(message.Markup, replyIntroduction, message.Address);
                break;
            case EditorPurpose.Forward:
                _subject.Text = MessageHeaders.CreateForwardSubject(message.Title);
                var forwardIntroduction = message.Mail is null
                    ? ""
                    : MessageHeaders.CreateForwardIntroduction(message.Mail);
                await _editor.StartForward(message.Markup, forwardIntroduction, message.Address);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(purpose), purpose, "The purpose is not defined.");
        }

        _editor.Focus();
    }

    private DockPanel CreateContent()
    {
        var saveButton = new Button { Content = "Save…" };
        saveButton.Click += async (_, _) => await Save();
        DockPanel.SetDock(saveButton, Dock.Right);
        var printButton = new Button { Content = "Print…" };
        printButton.Click += (_, _) => new PrintWindow(_editor, _subject.Text ?? "", null).Show();
        DockPanel.SetDock(printButton, Dock.Right);
        var firstLine = new DockPanel { Children = { saveButton, printButton, _to } };
        var header = new StackPanel { Margin = new Thickness(SpaceSize), Spacing = SpaceSize / 2, Children = { firstLine, _subject, _attachmentButton } };
        var toolbar = new EditorToolbar(_editor);
        var scroller = new ScrollViewer
        {
            Content = _editor,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Background = Brushes.White,
        };
        DockPanel.SetDock(toolbar, Dock.Top);
        DockPanel.SetDock(_search, Dock.Top);
        _tabs.Items.Add(new TabItem { Header = "Message", Content = new DockPanel { Children = { toolbar, _search, scroller } } });
        _tabs.Items.Add(new TabItem { Header = "Source", Content = _source });
        DockPanel.SetDock(header, Dock.Top);
        DockPanel.SetDock(_status, Dock.Bottom);
        return new DockPanel { Children = { header, _status, _tabs } };
    }

    // Ctrl+F opens the bar, and Escape closes it.
    private void OnShortcut(object? sender, KeyEventArgs e)
    {
        if (e is { Key: Key.F, KeyModifiers: KeyModifiers.Control } && _tabs.SelectedIndex == SourceTab)
        {
            _source.OpenSearch();
            e.Handled = true;
        }
        else if (e is { Key: Key.F or Key.H, KeyModifiers: KeyModifiers.Control })
        {
            _search.IsVisible = true;
            _search.Open();
            e.Handled = true;
        }
        else if (e.Key is Key.Escape && _search.IsVisible)
        {
            _search.IsVisible = false;
            _editor.ClearSearch();
            _editor.Focus();
            e.Handled = true;
        }
    }

    // A folder cannot be a part of a mail.
    private async Task Attach(ImmutableArray<IStorageItem> items)
    {
        foreach (var item in items)
        {
            if (item is not IStorageFile file)
            {
                _status.Text = $"The folder {item.Name} cannot be attached.";
                continue;
            }

            try
            {
                _attachments.Add(await MailAttachment.Read(file));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                _status.Text = exception.Message;
            }
        }

        ShowAttachments();
    }

    private void ShowAttachments()
    {
        _attachmentButton.IsVisible = _attachments.Count > 0;
        _attachmentButton.Content = $"Attachments: {string.Join(", ", _attachments.ConvertAll(static attachment => attachment.FileName))}  ✕";
    }

    private void DescribeState()
    {
        if (_editor.State is { } state)
        {
            _status.Text = state.IsModified
                ? "Modified"
                : "Saved";
        }
    }

    private void ShowSource()
    {
        if (_tabs.SelectedIndex == SourceTab)
        {
            var source = _editor.AllowFormatting
                ? _editor.Document?.DocumentElement?.OuterHtml
                : _editor.CreateMessage()?.PlainText;
            var language = _editor.AllowFormatting
                ? SourceLanguage.Html
                : SourceLanguage.PlainText;
            _source.Show(source ?? "", language);
        }
    }

    private async Task Save()
    {
        var options = new FilePickerSaveOptions
        {
            Title = "Save message",
            SuggestedFileName = "message.eml",
            FileTypeChoices = [new FilePickerFileType("Message") { Patterns = ["*.eml"] }],
        };
        if (await StorageProvider.SaveFilePickerAsync(options) is not { } file || file.TryGetLocalPath() is not { } path)
        {
            return;
        }

        try
        {
            await using var stream = File.Create(path);
            await CreateMail().WriteToAsync(stream);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _status.Text = exception.Message;
            return;
        }

        _editor.MarkSaved();
        var hint = _editor.CreateMessage()?.HasHiddenContent is true
            ? " The quoted message also contains text that you cannot see here."
            : "";
        _status.Text = $"Saved to {path}.{hint}";
    }

    private MimeMessage CreateMail()
    {
        var body = new BodyBuilder();
        if (_editor.CreateMessage() is { } message)
        {
            body.HtmlBody = _editor.AllowFormatting
                ? message.Html
                : null;
            body.TextBody = message.PlainText;
            foreach (var image in message.EmbeddedImages)
            {
                var part = body.LinkedResources.Add(image.FileName, image.Data.ToArray(), ContentType.Parse(image.MediaType));
                part.ContentId = image.ContentId;
            }

            // The pictures of the original that are still in the text
            foreach (var part in _original?.BodyParts ?? [])
            {
                if (part.ContentId is { } name && message.ReferencedContentIds.Contains(name))
                {
                    body.LinkedResources.Add(part);
                }
            }
        }

        foreach (var attachment in _attachments)
        {
            body.Attachments.Add(attachment.FileName, attachment.Data);
        }

        var mail = new MimeMessage { Subject = _subject.Text ?? "", Body = body.ToMessageBody() };
        if (InternetAddressList.TryParse(_to.Text ?? "", out var addresses))
        {
            mail.To.AddRange(addresses);
        }

        return mail;
    }
}
