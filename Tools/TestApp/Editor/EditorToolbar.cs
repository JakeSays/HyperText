using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Std.Html.Controls.Editor;
using Std.Html.Controls.Messages;
using Std.Html.Editing.Commands;
using Std.Html.Editing.Formats;
using Std.Html.Editing.Paragraphs;
using Std.Html.Editing.State;
using Std.Html.Editing.Typing;
using Color = System.Drawing.Color;
using MediaColor = Avalonia.Media.Color;

namespace Std.Html.TestApp.Editor;

// The buttons for the formats. They run the commands of the editor, and display its state.
internal sealed class EditorToolbar : WrapPanel
{
    private const double SpaceSize = 4;
    private const double SwatchSize = 22;

    private static readonly string[] Fonts = ["Arial", "Calibri", "Courier New", "Georgia", "Tahoma", "Times New Roman", "Verdana"];
    private static readonly double[] Sizes = [8, 9, 10, 11, 12, 14, 18, 24, 36];

    // Zero stands for the height that the font has.
    private static readonly double[] LineHeights = [0, 1, 1.15, 1.5, 2];

    private static readonly string[] StyleLabels =
    [
        "Normal",
        "Heading 1",
        "Heading 2",
        "Heading 3",
        "Heading 4",
        "Heading 5",
        "Heading 6",
        "Preformatted",
    ];

    // In the order of the enumeration
    private static readonly string[] MarkerLabels =
    [
        "• • •",
        "◦ ◦ ◦",
        "▪ ▪ ▪",
        "1. 2. 3.",
        "a. b. c.",
        "A. B. C.",
        "i. ii. iii.",
        "I. II. III.",
    ];

    private static readonly Color[] Colors =
    [
        Color.Black,
        Color.DimGray,
        Color.Gray,
        Color.White,
        Color.Firebrick,
        Color.Red,
        Color.DarkOrange,
        Color.Gold,
        Color.Yellow,
        Color.ForestGreen,
        Color.LightGreen,
        Color.Teal,
        Color.DodgerBlue,
        Color.Blue,
        Color.RebeccaPurple,
        Color.HotPink,
    ];

    private readonly HtmlEditor _editor;

    // What each button displays
    private readonly Dictionary<ToggleButton, Func<EditorState, FormatState>> _toggles = [];

    // The buttons that are only available if their command can run, and those that a plain text does not need
    private readonly Dictionary<Button, EditCommand> _commands = [];
    private readonly List<Control> _formatControls = [];

    private readonly ComboBox _styleBox;
    private readonly ComboBox _fontBox;
    private readonly ComboBox _sizeBox;
    private readonly ComboBox _markerBox;
    private readonly ComboBox _lineHeightBox;

    // Whether the controls only follow the editor at the moment
    private bool _isUpdating;

    public EditorToolbar(HtmlEditor editor)
    {
        _editor = editor;
        Margin = new Thickness(SpaceSize);
        AddButton("↶", "Undo", EditCommands.Undo);
        AddButton("↷", "Redo", EditCommands.Redo);
        _styleBox = AddBox(StyleLabels, "Paragraph style", index => EditCommands.SetParagraphStyle((ParagraphStyle)index));
        _fontBox = AddBox(Fonts, "Font", index => EditCommands.SetFont(QuoteFont(Fonts[index])));
        _sizeBox = AddBox(Array.ConvertAll(Sizes, FormatSize), "Size", index => EditCommands.SetFontSize(Sizes[index]));
        AddToggle(CreateLabel("B", FontWeight.Bold), "Bold", EditCommands.ToggleBold, static state => state.Text.Bold);
        AddToggle(new TextBlock { Text = "I", FontStyle = FontStyle.Italic }, "Italic", EditCommands.ToggleItalic, static state => state.Text.Italic);
        AddToggle(CreateDecorated("U", TextDecorations.Underline), "Underline", EditCommands.ToggleUnderline, static state => state.Text.Underline);
        AddToggle(CreateDecorated("S", TextDecorations.Strikethrough), "Strikethrough", EditCommands.ToggleStrikeThrough, static state => state.Text.StrikeThrough);
        AddToggle("x²", "Superscript", EditCommands.ToggleSuperscript, static state => state.Text.Superscript);
        AddToggle("x₂", "Subscript", EditCommands.ToggleSubscript, static state => state.Text.Subscript);
        AddColors("A", "Text color", static color => color is { } usedColor ? EditCommands.SetTextColor(usedColor) : EditCommands.SetTextColor(Color.Black));
        AddColors("🖍", "Highlight", EditCommands.SetHighlight);
        AddAlignment("⇤", "Align left", ParagraphAlignment.Left);
        AddAlignment("↔", "Center", ParagraphAlignment.Center);
        AddAlignment("⇥", "Align right", ParagraphAlignment.Right);
        AddAlignment("☰", "Justify", ParagraphAlignment.Justify);
        AddDirection("¶→", "Left to right", WritingDirection.LeftToRight);
        AddDirection("←¶", "Right to left", WritingDirection.RightToLeft);
        _lineHeightBox = AddBox(Array.ConvertAll(LineHeights, FormatLineHeight), "Line height", index => EditCommands.SetLineHeight(FindLineHeight(index)));
        AddToggle("•", "List with bullets", EditCommands.ToggleBulletedList, static state => state.Paragraph.BulletedList);
        AddToggle("1.", "List with numbers", EditCommands.ToggleNumberedList, static state => state.Paragraph.NumberedList);
        _markerBox = AddBox(MarkerLabels, "List style", index => EditCommands.SetListMarkers((ListMarkerStyle)index));
        AddForm("№", "First number of the list", new ListForm(editor));
        AddButton("⇠", "Outdent", EditCommands.Outdent);
        AddButton("⇢", "Indent", EditCommands.Indent);
        AddToggle("❝", "Quote", EditCommands.ToggleQuote, static state => state.Paragraph.Quote);
        AddButton("⌫", "Clear format", EditCommands.ClearFormat);
        AddForm("🔗", "Link", new LinkForm(editor));
        AddForm("🖼", "Picture", new PictureForm(editor));
        AddForm("▦", "Table", new TableForm(editor));
        AddButton("―", "Horizontal line", EditCommands.InsertHorizontalLine);
        Prepare(new Button { Content = "✒", Flyout = new SignatureForm(editor) }, "Signature");
        AddLanguages();
        AddPlainTextBox();
        AddAutomaticFormatBox();
        AddDarkBox();
        _editor.StateChanged += (_, _) => Update();
        Update();
    }

    private static TextBlock CreateLabel(string text, FontWeight weight)
    {
        return new TextBlock { Text = text, FontWeight = weight };
    }

    private static TextBlock CreateDecorated(string text, TextDecorationCollection decorations)
    {
        return new TextBlock { Text = text, TextDecorations = decorations };
    }

    private static string FormatSize(double size)
    {
        return size.ToString(CultureInfo.InvariantCulture);
    }

    private static string FormatLineHeight(double height)
    {
        const string FromFont = "Normal lines";
        return height == 0
            ? FromFont
            : height.ToString(CultureInfo.InvariantCulture);
    }

    private static double? FindLineHeight(int index)
    {
        return LineHeights[index] == 0
            ? null
            : LineHeights[index];
    }

    // A font with spaces needs quotes, and every reader has one of the last kind.
    private static string QuoteFont(string font)
    {
        const string Fallback = ", sans-serif";
        return font.Contains(' ')
            ? $"'{font}'{Fallback}"
            : font + Fallback;
    }

    // The focus stays in the message, so that the user can go on typing.
    private TControl Prepare<TControl>(TControl control, string description)
        where TControl : Control
    {
        control.Focusable = false;
        control.Margin = new Thickness(0, 0, SpaceSize, SpaceSize);
        control.VerticalAlignment = VerticalAlignment.Center;
        ToolTip.SetTip(control, description);
        Children.Add(control);
        return control;
    }

    private void AddButton(string label, string description, EditCommand command)
    {
        var button = Prepare(new Button { Content = label }, description);
        button.Click += (_, _) => Run(command);
        _commands.Add(button, command);
    }

    private void AddForm(string label, string description, FlyoutForm form)
    {
        _formatControls.Add(Prepare(new Button { Content = label, Flyout = form }, description));
    }

    private void AddPlainTextBox()
    {
        var box = Prepare(new CheckBox { Content = "Plain text" }, "Only write plain text");
        box.IsCheckedChanged += (_, _) =>
        {
            _editor.AllowFormatting = box.IsChecked is not true;
            Update();
            _editor.Focus();
        };
    }

    private void AddAutomaticFormatBox()
    {
        var box = Prepare(new CheckBox { Content = "Automatic", IsChecked = true }, "Create lists, links, dashes and the like while typing");
        box.IsCheckedChanged += (_, _) =>
        {
            _editor.AutomaticFormats = box.IsChecked is true
                ? AutomaticFormats.All
                : AutomaticFormats.None;
            _editor.Focus();
        };
    }

    private void AddDarkBox()
    {
        var box = Prepare(new CheckBox { Content = "Dark" }, "Write with dark colors, which do not become a part of the message");
        box.IsCheckedChanged += (_, _) =>
        {
            _editor.ColorScheme = box.IsChecked is true
                ? ColorScheme.Dark
                : ColorScheme.Light;
            _editor.Focus();
        };
    }

    private void AddToggle(object label, string description, EditCommand command, Func<EditorState, FormatState> findState)
    {
        var button = Prepare(new ToggleButton { Content = label, IsThreeState = false }, description);
        button.Click += (_, _) =>
        {
            Run(command);

            // The state decides how the button looks, and not the click.
            Update();
        };
        _toggles.Add(button, findState);
        _commands.Add(button, command);
    }

    private void AddAlignment(string label, string description, ParagraphAlignment alignment)
    {
        AddToggle(label, description, EditCommands.SetAlignment(alignment), state => state.Paragraph.Alignment == alignment
            ? FormatState.On
            : FormatState.Off);
    }

    private void AddDirection(string label, string description, WritingDirection direction)
    {
        AddToggle(label, description, EditCommands.SetDirection(direction), state => state.Paragraph.Direction == direction
            ? FormatState.On
            : FormatState.Off);
    }

    private ComboBox AddBox(string[] labels, string description, Func<int, EditCommand> createCommand)
    {
        var box = Prepare(new ComboBox { ItemsSource = labels, PlaceholderText = description }, description);
        _formatControls.Add(box);
        box.SelectionChanged += (_, _) =>
        {
            if (!_isUpdating && box.SelectedIndex >= 0)
            {
                Run(createCommand(box.SelectedIndex));
                _editor.Focus();
            }
        };
        return box;
    }

    // The languages for misspelled words
    private void AddLanguages()
    {
        const string SystemLanguage = "System language";
        const string NoLanguage = "No spell checking";
        const string Description = "Language for spell checking";
        string[] labels = [SystemLanguage, NoLanguage, .. _editor.FindSpellingLanguages()];
        var box = Prepare(new ComboBox { ItemsSource = labels, SelectedIndex = 0 }, Description);
        box.SelectionChanged += (_, _) =>
        {
            var label = labels[box.SelectedIndex];
            _editor.CheckSpelling = label != NoLanguage;
            _editor.SpellingLanguages = label is SystemLanguage or NoLanguage
                ? []
                : [label];
            _editor.Focus();
        };
    }

    private void AddColors(string label, string description, Func<Color?, EditCommand> createCommand)
    {
        const int ColumnCount = 8;
        var panel = new WrapPanel { Width = SwatchSize * ColumnCount };
        var flyout = new Flyout { Content = panel };
        foreach (var color in Colors)
        {
            var brush = new SolidColorBrush(MediaColor.FromRgb(color.R, color.G, color.B));
            panel.Children.Add(CreateSwatch(brush, "", createCommand(color), flyout));
        }

        panel.Children.Add(CreateSwatch(Brushes.Transparent, "✕", createCommand(null), flyout));
        _formatControls.Add(Prepare(new Button { Content = label, Flyout = flyout }, description));
    }

    private Button CreateSwatch(IBrush brush, string label, EditCommand command, Flyout flyout)
    {
        var button = new Button
        {
            Width = SwatchSize,
            Height = SwatchSize,
            Padding = default,
            Content = label,
            Background = brush,
            BorderBrush = Brushes.Gray,
            BorderThickness = new Thickness(1),
        };
        button.Click += (_, _) =>
        {
            flyout.Hide();
            Run(command);
            _editor.Focus();
        };
        return button;
    }

    private void Run(EditCommand command)
    {
        _editor.Execute(command);
    }

    private void Update()
    {
        _isUpdating = true;
        var state = _editor.State;
        foreach (var (button, command) in _commands)
        {
            button.IsEnabled = _editor.CanExecute(command);
        }

        _formatControls.ForEach(control => control.IsEnabled = _editor.AllowFormatting);
        foreach (var (button, findState) in _toggles)
        {
            button.IsChecked = state is null
                ? false
                : FindCheck(findState(state));
        }

        _styleBox.SelectedIndex = state?.Paragraph.Style is { } style
            ? (int)style
            : -1;
        _fontBox.SelectedIndex = Array.FindIndex(Fonts, font => state?.Text.Font?.Contains(font, StringComparison.OrdinalIgnoreCase) is true);
        _sizeBox.SelectedIndex = state?.Text.Size is { } size
            ? Array.IndexOf(Sizes, size)
            : -1;
        _markerBox.SelectedIndex = state?.Paragraph.ListMarkers is { } markers
            ? (int)markers
            : -1;
        _lineHeightBox.SelectedIndex = Array.IndexOf(LineHeights, state?.Paragraph.LineHeight ?? 0);
        _isUpdating = false;
    }

    private static bool? FindCheck(FormatState state)
    {
        return state switch
        {
            FormatState.On => true,
            FormatState.Off => false,
            FormatState.Mixed => null,
            _ => throw new ArgumentOutOfRangeException(nameof(state), state, "The state is not defined."),
        };
    }
}
