using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using HyperText.Editing.Commands;
using HyperText.Ui.Avalonia.Menus;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Editor;

// Marks for misspelled words, and their menu. Each line is 40 pixels high, and each letter has a
// width of 12 pixels.
public sealed class SpellingTests
{
    private const int LineHeight = 40;

    // The soft edges of blue letters are never red, on any operating system.
    private const string Style = "style=\"margin: 0; font: 20px/40px Courier New; color: blue\"";

    [Fact]
    public Task MisspelledWordGetsMark()
    {
        return Run("<p*>a wrnog word</p><p*>right words</p>", static async window =>
        {
            await EditorWindow.WaitFor(() => HasMark(window, 0));
            Assert.False(HasMark(window, 1));

            // The marks are not a part of the message.
            Assert.Equal("a wrnog word\nright words\n", window.Editor.GetPlainText());
            Assert.DoesNotContain("wrnog</", window.Editor.CreateMessage()!.Html, StringComparison.Ordinal);
            window.Editor.CheckSpelling = false;
            await EditorWindow.WaitFor(() => !HasMark(window, 0));
        });
    }

    // The mark appears when the user leaves the word.
    [Fact]
    public Task WordIsCompleteAfterSpace()
    {
        return Run("<p*>wrnog</p><p*><br></p>", static async window =>
        {
            await EditorWindow.WaitFor(() => HasMark(window, 0));
            window.Press(Key.Down);
            window.Type("wrnog");
            Assert.False(HasMark(window, 1));
            window.Type(" ");
            Assert.True(HasMark(window, 1));
        });
    }

    [Theory]
    [InlineData("<blockquote type=\"cite\" style=\"margin: 0\"><p*>wrnog</p></blockquote>")]
    [InlineData("<p*>https://wrnog.example/wrnog</p>")]
    public Task SomeTextsAreNotChecked(string markup)
    {
        return Run(markup + "<p*>wrnog</p>", static async window =>
        {
            await EditorWindow.WaitFor(() => HasMark(window, 1));
            Assert.False(HasMark(window, 0));
        });
    }

    // The first entries of the menu are better words.
    [Fact]
    public Task MenuCorrectsWord()
    {
        return Run("<p*><b>wrnog</b> word</p>", static async window =>
        {
            await EditorWindow.WaitFor(() => HasMark(window, 0));
            var menu = await OpenMenu(window);
            Assert.Equal("wrnog", menu.MisspelledWord);
            var suggestion = menu.Items.OfType<MenuItem>().First();
            Assert.Equal("wrong", suggestion.Header);
            suggestion.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Assert.Contains("><b>wrong</b> word</p>", window.Markup, StringComparison.Ordinal);
            window.Update();
            Assert.False(HasMark(window, 0));
            window.Editor.Execute(EditCommands.Undo);
            Assert.Contains("><b>wrnog</b> word</p>", window.Markup, StringComparison.Ordinal);
        });
    }

    // The user can accept a word for this message or forever.
    [Theory]
    [InlineData("Ignore", false)]
    [InlineData("Add to dictionary", true)]
    public Task UserAcceptsWord(string entry, bool isPermanent)
    {
        return Run("<p*>wrnog word</p>", async window =>
        {
            var folder = Directory.CreateTempSubdirectory();
            try
            {
                var path = Path.Combine(folder.FullName, "words.txt");
                window.Editor.PersonalDictionaryPath = path;
                await EditorWindow.WaitFor(() => HasMark(window, 0));
                var menu = await OpenMenu(window);
                menu.Items.OfType<MenuItem>().Single(item => entry.Equals(item.Header)).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                await EditorWindow.WaitFor(() => !HasMark(window, 0));
                Assert.Equal(isPermanent, File.Exists(path));

                // The next message only knows the words in the file.
                await window.Editor.Load(AddStyle("<p*>wrnog</p><p*>wrgno</p>"));
                await EditorWindow.WaitFor(() => HasMark(window, 1));
                Assert.Equal(!isPermanent, HasMark(window, 0));
            }
            finally
            {
                folder.Delete(true);
            }
        });
    }

    // If the dictionary is missing, nothing is wrong.
    [Fact]
    public Task LanguageNeedsDictionary()
    {
        return Run("<p*>wrnog</p>", static async window =>
        {
            await EditorWindow.WaitFor(() => HasMark(window, 0));
            Assert.Contains("en-US", window.Editor.FindSpellingLanguages());
            window.Editor.SpellingLanguages = ["xx-XX"];
            await EditorWindow.WaitFor(() => !HasMark(window, 0));
        });
    }

    private static Task Run(string markup, Func<EditorWindow, Task> test)
    {
        return EditorWindow.Run(AddStyle(markup), async window =>
        {
            window.Editor.PersonalDictionaryPath = null;
            window.Editor.SpellingLanguages = ["en-US"];
            window.Editor.CheckSpelling = true;
            window.Press(Key.End, KeyModifiers.Control);
            await test(window);
        });
    }

    // The star in the markup stands for the style of a line.
    private static string AddStyle(string markup)
    {
        return markup.Replace("*", " " + Style, StringComparison.Ordinal);
    }

    private static async Task<MenuOpeningEventArgs> OpenMenu(EditorWindow window)
    {
        MenuOpeningEventArgs? menu = null;
        window.Editor.MenuOpening += (_, e) =>
        {
            menu = e;
            e.Cancel = true;
        };
        window.ClickRight(20, 28);
        await EditorWindow.WaitFor(() => menu is not null);
        return menu!;
    }

    // Whether a part of the line has the color of the marks.
    private static bool HasMark(EditorWindow window, int line)
    {
        const int Margin = 8;
        const int Width = 300;
        const int MinimumCount = 5;
        var area = new PixelRect(Margin, Margin + (line * LineHeight), Width, LineHeight);
        return window.FindPixels(area).Count(IsRed) >= MinimumCount;
    }

    private static bool IsRed(Color color)
    {
        const int MinimumDifference = 60;
        return color.R - color.B > MinimumDifference;
    }
}
