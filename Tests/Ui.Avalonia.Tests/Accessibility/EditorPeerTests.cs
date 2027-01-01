using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Input;
using HyperText.Ui.Avalonia.Accessibility;
using HyperText.Ui.Avalonia.Tests.Editor;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Accessibility;

public sealed class EditorPeerTests
{
    private const KeyModifiers Command = KeyModifiers.Control;

    [Fact]
    public Task ProgramCanReadAndReplaceText()
    {
        return EditorWindow.Run("<p>one</p><p>two <b>three</b></p>", window =>
        {
            var editor = CreatePeer(window);
            var value = editor.GetProvider<IValueProvider>()!;
            Assert.Equal("Message", editor.GetName());
            Assert.Equal(AutomationControlType.Edit, editor.GetAutomationControlType());
            Assert.False(value.IsReadOnly);
            Assert.Equal("one\ntwo three", value.Value);
            value.SetValue("new\ntext");
            window.Update();
            Assert.Equal("new\ntext", value.Value);

            // The user can undo this.
            window.Press(Key.Z, Command);
            Assert.Equal("one\ntwo three", value.Value);
        });
    }

    // The element of a paragraph stays the same while the user writes in it.
    [Fact]
    public Task TypingChangesNames()
    {
        return EditorWindow.Run("<p>one</p><p>two</p>", window =>
        {
            var names = new List<object?>();
            var values = new List<object?>();
            var childrenCount = 0;
            var editor = CreatePeer(window);
            var children = FindParagraphs(editor);
            Assert.Equal(["one", "two"], children.Select(static child => child.GetName()));
            _ = editor.GetProvider<IValueProvider>()!.Value;
            children[0].PropertyChanged += (_, e) => names.Add(e.NewValue);
            editor.PropertyChanged += (_, e) => values.Add(e.NewValue);
            editor.ChildrenChanged += (_, _) => childrenCount++;
            window.Type("a");
            Assert.Equal(["aone"], names);
            Assert.Equal(["aone\ntwo"], values);
            Assert.Equal(0, childrenCount);
            window.Press(Key.Enter);
            window.Type("b");
            Assert.Equal(["a", "bone", "two"], FindParagraphs(editor).Select(static child => child.GetName()));
            Assert.Same(children[1], editor.GetChildren()[2]);
        });
    }

    // On Windows and macOS, the editor also has an invisible element for the messages of the screen
    // reader.
    private static AutomationPeer[] FindParagraphs(AutomationPeer editor)
    {
        return [.. editor.GetChildren().Where(static child => child is not AnnouncementPeer)];
    }

    [Theory]
    [InlineData("<p>one two</p><p>three</p>", new[] { Key.Right }, "n")]
    [InlineData("<p>one two</p><p>three</p>", new[] { Key.Down }, "three")]
    [InlineData("<p>one two</p><p>three</p>", new[] { Key.Down, Key.Up }, "one two")]
    [InlineData("<p>one two</p><p>three</p>", new[] { Key.End }, "blank")]
    [InlineData("<p>one two</p><p>three</p>", new[] { Key.End, Key.Home }, "o")]
    [InlineData("<p>a b</p>", new[] { Key.Right }, "space")]
    [InlineData("<p>one</p><p><br></p>", new[] { Key.Down }, "blank")]
    [InlineData("<p>one</p>", new[] { Key.Right, Key.Back }, "o")]
    [InlineData("<p>one</p>", new[] { Key.Delete }, "o")]
    public Task KeySpeaksItsResult(string markup, Key[] keys, string expected)
    {
        return CheckSpeech(markup, keys, KeyModifiers.None, expected);
    }

    [Theory]
    [InlineData("<p>one two</p>", new[] { Key.Right }, "two")]
    [InlineData("<p>one two</p>", new[] { Key.Delete }, "one")]
    [InlineData("<p>one</p><p>two</p>", new[] { Key.End }, "two")]
    [InlineData("<p>one</p>", new[] { Key.B }, "Bold on")]
    [InlineData("<p><i>one</i></p>", new[] { Key.I }, "Italic off")]
    public Task ShortcutSpeaksItsResult(string markup, Key[] keys, string expected)
    {
        return CheckSpeech(markup, keys, Command, expected);
    }

    [Theory]
    [InlineData(new[] { Key.Right }, "o selected")]
    [InlineData(new[] { Key.Right, Key.Right }, "n selected")]
    [InlineData(new[] { Key.Right, Key.Right, Key.Left }, "n not selected")]
    [InlineData(new[] { Key.End }, "one two selected")]
    [InlineData(new[] { Key.End, Key.Home }, "one two not selected")]
    public Task SelectionSpeaksItsChanges(Key[] keys, string expected)
    {
        return CheckSpeech("<p>one two</p>", keys, KeyModifiers.Shift, expected);
    }

    private static Task CheckSpeech(string markup, Key[] keys, KeyModifiers modifiers, string expected)
    {
        return EditorWindow.Run(markup, window =>
        {
            var announcer = ((HtmlControlPeer)CreatePeer(window)).Announcer!;
            Assert.Equal(AutomationLiveSetting.Assertive, announcer.GetLiveSetting());
            foreach (var key in keys)
            {
                window.Press(key, modifiers);
            }

            Assert.Equal(expected, announcer.GetName());
        });
    }

    private static AutomationPeer CreatePeer(EditorWindow window)
    {
        return ControlAutomationPeer.CreatePeerForElement(window.Editor);
    }
}
