using System.Collections.Generic;
using System.Linq;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using Xunit;

namespace HyperText.Editing.Tests.Commands;

// The parser moves elements that are too deep, so commands must not create such ones. The selected place in each message has the level 5: the
// root element, the body, the quotes, and the line.
public sealed class NestingLimitTests
{
    private const string Quotes = "<blockquote type=\"cite\"><blockquote type=\"cite\"><div>a[]</div></blockquote></blockquote>";
    private const int Level = 5;

    // The command and the number of levels that it needs
    public static readonly TheoryData<EditCommand, int> Commands = new()
    {
        { EditCommands.ToggleBulletedList, 3 },
        { EditCommands.InsertTable(1, 1), 6 },
        { EditCommands.InsertHorizontalLine, 2 },
        { EditCommands.SetLink("https://a.example/", "b"), 4 },
        { EditCommands.SetLink("https://a.example/"), 1 },
        { new InsertContentCommand("<p><b><i>b</i></b></p>"), 4 },
    };

    [Theory]
    [MemberData(nameof(Commands))]
    public void CommandNeedsRoom(EditCommand command, int addedLevelCount)
    {
        using var message = new EditedMessage(Quotes);
        message.Options.MaximumTreeDepth = Level + addedLevelCount - 1;
        var before = message.GetMarkup();
        Assert.False(message.Editor.CanExecute(command));
        Assert.False(message.Editor.Execute(command));
        Assert.Equal(before, message.GetMarkup());

        message.Options.MaximumTreeDepth++;
        Assert.True(message.Editor.Execute(command));
        Assert.InRange(message.Editor.Session.Tree.Depth, Level, message.Options.MaximumTreeDepth);
    }

    // The user can write everywhere, and leave the deepest places.
    [Fact]
    public void SomeCommandsAreAlwaysPossible()
    {
        using var message = new EditedMessage(Quotes);
        message.Options.MaximumTreeDepth = Level - 1;
        Assert.All(
            [EditCommands.InsertText("b"), EditCommands.InsertParagraph, EditCommands.DeleteBackward, EditCommands.ToggleQuote],
            command => Assert.True(message.Editor.CanExecute(command)));

        using var list = new EditedMessage("<ul><li>a<ul><li>b[]</li></ul></li></ul>");
        list.Options.MaximumTreeDepth = Level;
        Assert.False(list.Editor.CanExecute(EditCommands.InsertTable(1, 1)));
        Assert.True(list.Editor.CanExecute(EditCommands.Outdent));
        Assert.True(list.Editor.CanExecute(EditCommands.ToggleBulletedList));
    }

    // A deep place somewhere else in the message does not matter.
    [Fact]
    public void OnlySelectedPlaceCounts()
    {
        const string DeepQuote = "<blockquote><blockquote><blockquote><blockquote><div>b</div></blockquote></blockquote></blockquote></blockquote>";
        using var message = new EditedMessage($"<div>[a</div><div>c]</div>{DeepQuote}");
        message.Options.MaximumTreeDepth = message.Editor.Session.Tree.Depth;
        Assert.Equal(7, message.Options.MaximumTreeDepth);
        Assert.True(message.Editor.CanExecute(EditCommands.ToggleBulletedList));

        using var other = new EditedMessage($"<div>[a</div>{DeepQuote}<div>c]</div>");
        other.Options.MaximumTreeDepth = message.Options.MaximumTreeDepth;
        Assert.False(other.Editor.CanExecute(EditCommands.ToggleBulletedList));
    }

    // An item moves together with the lists inside of it.
    [Fact]
    public void ListsInsideOfItemCount()
    {
        const string Markup = "<ul><li>a</li><li>b[]<ul><li>c<ul><li>d</li></ul></li></ul></li></ul>";
        using var message = new EditedMessage(Markup);
        message.Options.MaximumTreeDepth = message.Editor.Session.Tree.Depth + 2;
        Assert.False(message.Editor.CanExecute(EditCommands.Indent));
        message.Options.MaximumTreeDepth++;
        Assert.True(message.Editor.CanExecute(EditCommands.Indent));
    }

    [Fact]
    public void LevelsAreCounted()
    {
        using var message = new EditedMessage("<div>[]a</div><div><p><b>b</b></p>c<br></div>");
        var levels = new List<int> { NestingLevels.Count(message.Body), NestingLevels.FindDeepest(message.Body) };
        levels.AddRange(message.Body.ChildNodes.Select(NestingLevels.FindDeepest));
        Assert.Equal([2, 5, 3, 5], levels);
        Assert.Equal(5, message.Editor.Session.Tree.Depth);

        // The number is up to date after a change.
        message.Editor.Execute(new InsertContentCommand("<div><div><div><div>d</div></div></div></div>"));
        Assert.True(message.Editor.Session.Tree.Depth > 5);
    }
}
