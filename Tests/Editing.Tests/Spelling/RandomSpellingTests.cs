using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HyperText.Editing.Spelling;
using Xunit;

namespace HyperText.Editing.Tests.Spelling;

// Compares the results that stay between commands with those of a new check.
public sealed class RandomSpellingTests
{
    [Fact]
    public void KeptResultsAreRight()
    {
        const int MessageCount = 300;
        const int CommandCount = 15;
        var dictionary = SpellingDictionary.Parse(Encoding.UTF8.GetBytes("SET UTF-8\n"), Encoding.UTF8.GetBytes("3\nbc\nxy\nabc\n"));
        var checker = new SpellChecker([dictionary], null);
        var total = 0;
        for (var seed = 0; seed < MessageCount; seed++)
        {
            var random = new Random(seed);
            using var message = new EditedMessage(new RandomMarkup(random).Create() + "<p>[]xyz</p>");
            var finder = new MisspellingFinder(message.Editor.Session, checker);
            for (var i = 0; i < CommandCount; i++)
            {
                var command = RandomCommand.All[random.Next(RandomCommand.All.Length)];
                RandomEditor.SelectAnything(random, message.Document, message.Body);
                message.Editor.Execute(command.Command);
                var expected = Describe(new MisspellingFinder(message.Editor.Session, checker).Find(MessageTexts.FindAll(message)));
                Assert.Equal(expected, Describe(finder.Find(MessageTexts.FindAll(message))));
                total += expected.Count;
            }
        }

        Assert.True(total > MessageCount, "The messages do not contain enough words.");
    }

    private static List<string> Describe(List<Misspelling> misspellings)
    {
        return [.. misspellings.Select(static misspelling => $"{misspelling.Word} {misspelling.Start.Node.GetIndex()}/{misspelling.Start.Offset} {misspelling.End.Node.GetIndex()}/{misspelling.End.Offset}")];
    }
}
