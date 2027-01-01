using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using HyperText.Ui.Avalonia.Editor;
using HyperText.Ui.Avalonia.Html;

namespace HyperText.TestApp;

// Searches in the current message. Enter goes to the next match, Shift+Enter to the previous one,
// and Escape ends the search. In an editor, the bar can also exchange the matches.
internal sealed class SearchBar : StackPanel
{
    private const double SpaceSize = 4;
    private const double BoxWidth = 180;

    private readonly HtmlControl _control;
    private readonly TextBox _box = new() { Width = BoxWidth };
    private readonly TextBlock _count = new() { VerticalAlignment = VerticalAlignment.Center };

    public SearchBar(HtmlControl control, string hint = "Find in message")
    {
        _control = control;
        _box.PlaceholderText = hint;
        Orientation = Orientation.Horizontal;
        Spacing = SpaceSize;
        var previousButton = new Button { Content = "▲" };
        previousButton.Click += (_, _) => _control.FindPrevious();
        var nextButton = new Button { Content = "▼" };
        nextButton.Click += (_, _) => _control.FindNext();
        Children.AddRange([_box, previousButton, nextButton, _count]);
        _box.TextChanged += (_, _) => _control.Find(_box.Text ?? "");
        _box.KeyDown += OnBoxKeyDown;
        _control.PropertyChanged += OnControlPropertyChanged;
        if (control is HtmlEditor editor)
        {
            AddReplacement(editor);
        }
    }

    // The search box is ready for typing, with the selected text of the message if there is one.
    public void Open()
    {
        if (_control.SelectedText is { Length: > 0 } text && !text.Contains('\n'))
        {
            _box.Text = text;
        }

        _box.Focus();
        _box.SelectAll();
    }

    // The new message does not have any matches yet.
    public void Repeat()
    {
        _control.Find(_box.Text ?? "");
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
                _control.FindPrevious();
                break;
            case Key.Enter:
                _control.FindNext();
                break;
            case Key.Escape:
                _box.Text = "";
                _control.Focus();
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private void OnControlPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == HtmlControl.MatchCountProperty || e.Property == HtmlControl.CurrentMatchProperty)
        {
            _count.Text = string.IsNullOrEmpty(_box.Text)
                ? ""
                : $"{_control.CurrentMatch} of {_control.MatchCount}";
        }
    }
}
