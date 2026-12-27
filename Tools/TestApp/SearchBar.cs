using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Std.Html.Controls.Editor;
using Std.Html.Controls.Messages;

namespace Std.Html.TestApp;

// Searches in the current message. Enter goes to the next match, Shift+Enter to the previous one, and Escape ends the search. In an
// editor, the bar can also exchange the matches.
internal sealed class SearchBar : StackPanel
{
    private const double SpaceSize = 4;
    private const double BoxWidth = 180;

    private readonly MessageControl _message;
    private readonly TextBox _box = new() { Width = BoxWidth, PlaceholderText = "Find in message" };
    private readonly TextBlock _count = new() { VerticalAlignment = VerticalAlignment.Center };

    public SearchBar(MessageControl message)
    {
        _message = message;
        Orientation = Orientation.Horizontal;
        Spacing = SpaceSize;
        var previousButton = new Button { Content = "▲" };
        previousButton.Click += (_, _) => _message.FindPrevious();
        var nextButton = new Button { Content = "▼" };
        nextButton.Click += (_, _) => _message.FindNext();
        Children.AddRange([_box, previousButton, nextButton, _count]);
        _box.TextChanged += (_, _) => _message.Find(_box.Text ?? "");
        _box.KeyDown += OnBoxKeyDown;
        _message.PropertyChanged += OnMessagePropertyChanged;
        if (message is HtmlEditor editor)
        {
            AddReplacement(editor);
        }
    }

    // The search box is ready for typing, with the selected text of the message if there is one.
    public void Open()
    {
        if (_message.SelectedText is { Length: > 0 } text && !text.Contains('\n'))
        {
            _box.Text = text;
        }

        _box.Focus();
        _box.SelectAll();
    }

    // The new message does not have any matches yet.
    public void Repeat()
    {
        _message.Find(_box.Text ?? "");
    }

    private void AddReplacement(HtmlEditor editor)
    {
        var box = new TextBox { Width = BoxWidth, PlaceholderText = "Replace with" };
        var button = new Button { Content = "Replace" };
        button.Click += (_, _) => editor.ReplaceMatch(box.Text ?? "");
        var allButton = new Button { Content = "Replace all" };
        allButton.Click += (_, _) => editor.ReplaceAllMatches(box.Text ?? "");
        Children.InsertRange(Children.Count - 1, [box, button, allButton]);
        box.KeyDown += (_, e) =>
        {
            if (e.Key is Key.Enter)
            {
                editor.ReplaceMatch(box.Text ?? "");
                e.Handled = true;
            }
        };
    }

    private void OnBoxKeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter when e.KeyModifiers is KeyModifiers.Shift:
                _message.FindPrevious();
                break;
            case Key.Enter:
                _message.FindNext();
                break;
            case Key.Escape:
                _box.Text = "";
                _message.Focus();
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private void OnMessagePropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == MessageControl.MatchCountProperty || e.Property == MessageControl.CurrentMatchProperty)
        {
            _count.Text = string.IsNullOrEmpty(_box.Text)
                ? ""
                : $"{_message.CurrentMatch} of {_message.MatchCount}";
        }
    }
}
