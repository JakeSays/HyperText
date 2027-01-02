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
using HyperText.Editing.Spelling;
using HyperText.Ui.Avalonia.Editor;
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

    // The user can add a word for this message or forever.
    [Theory]
    [InlineData("Ignore", false)]
    [InlineData("Add to dictionary", true)]
    public async Task UserAcceptsWord(string entry, bool isPermanent)
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(folder.FullName, "words.txt");
            await Run("<p*>wrnog word</p>", path, async window =>
            {
                await EditorWindow.WaitFor(() => HasMark(window, 0));
                var menu = await OpenMenu(window);
                menu.Items.OfType<MenuItem>().Single(item => entry.Equals(item.Header)).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                await EditorWindow.WaitFor(() => !HasMark(window, 0));
                Assert.Equal(isPermanent, File.Exists(path));

                // The next message only knows the words in the file.
                await window.Editor.Load(AddStyle("<p*>wrnog</p><p*>wrgno</p>"));
                await EditorWindow.WaitFor(() => HasMark(window, 1));
                Assert.Equal(!isPermanent, HasMark(window, 0));
            });
        }
        finally
        {
            folder.Delete(true);
        }
    }

    // Another window of the application can have the same file.
    [Fact]
    public async Task OtherEditorAddsWord()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(folder.FullName, "words.txt");
            await Run("<p*>wrnog word</p>", path, async window =>
            {
                await EditorWindow.WaitFor(() => HasMark(window, 0));
                var other = SpellChecker.Create(["en-US"], [], path)!;
                await Task.Run(() => other.AddToDictionary("wrnog"), TestContext.Current.CancellationToken);
                await EditorWindow.WaitFor(() => !HasMark(window, 0));
            });
        }
        finally
        {
            folder.Delete(true);
        }
    }

    // The object of the application replaces the one from the settings, and the application can
    // remove it again.
    [Fact]
    public Task ApplicationSharesSpellChecker()
    {
        return Run("<p*>wrnog word</p>", static async window =>
        {
            await EditorWindow.WaitFor(() => HasMark(window, 0));
            var shared = SpellChecker.Create(["en-US"], [], null)!;
            shared.Ignore("wrnog");
            window.Editor.Controller.SpellChecker = shared;
            Assert.False(HasMark(window, 0));
            window.Editor.Controller.SpellChecker = SpellChecker.Create(["en-US"], [], null)!;
            Assert.True(HasMark(window, 0));
            window.Editor.Controller.SpellChecker.Ignore("wrnog");
            await EditorWindow.WaitFor(() => !HasMark(window, 0));
            window.Editor.Controller.SpellChecker = null;
            await EditorWindow.WaitFor(() => HasMark(window, 0));
        });
    }

    // The object of the application can exist much longer than an editor.
    [Fact]
    public Task SharedSpellCheckerReleasesEditor()
    {
        return TestApplication.Run(static async () =>
        {
            const int MaximumWaitCount = 100;
            var shared = SpellChecker.Create(["en-US"], [], null)!;
            var editor = await CreateForgottenEditor(shared);
            for (var i = 0; i < MaximumWaitCount && editor.IsAlive; i++)
            {
                await Task.Delay(10, TestContext.Current.CancellationToken);
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            Assert.False(editor.IsAlive);
            shared.Ignore("wrnog");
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

    private static async Task<WeakReference> CreateForgottenEditor(SpellChecker shared)
    {
        var editor = new HtmlEditor();
        await editor.Load("<p>wrnog</p>");
        editor.Controller.SpellChecker = shared;
        return new WeakReference(editor);
    }

    private static Task Run(string markup, Func<EditorWindow, Task> test)
    {
        return Run(markup, null, test);
    }

    // The path has to be set before the first mark appears. A later change loads the dictionary
    // again in the background, and the old marks stay for so long.
    private static Task Run(string markup, string? personalPath, Func<EditorWindow, Task> test)
    {
        return EditorWindow.Run(AddStyle(markup), async window =>
        {
            window.Editor.PersonalDictionaryPath = personalPath;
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
