using System;
using System.Collections.Generic;
using System.Text;
using Xunit;

namespace Std.Html.Fuzzer.Tests;

public sealed class MessageMutatorTests
{
    private const int RandomCount = 200;
    private const int MaximumLength = 256 * 1024;

    // Every mutation has to work for every message, even for an empty one.
    [Theory]
    [InlineData("")]
    [InlineData("x")]
    [InlineData("<")]
    [InlineData("a<b>c</b>d")]
    public void EveryMutationWorksForShortMessages(string text)
    {
        var seed = CreateSeed(text);
        foreach (var mutation in Enum.GetValues<Mutation>())
        {
            for (var number = 0; number < RandomCount; number++)
            {
                var mutator = new MessageMutator(new Random(number), seed);
                mutator.Apply(mutation, seed);
                mutator.Apply(mutation, seed);
                Assert.InRange(mutator.ToArray().Length, 0, MaximumLength);
            }
        }
    }

    [Fact]
    public void EveryMutationChangesSomething()
    {
        var seed = CreateSeed("<p>one<b>two</b>three<i>four</i>five");
        var otherSeed = CreateSeed("<table><tr><td>cell</table>");
        foreach (var mutation in Enum.GetValues<Mutation>())
        {
            var results = new HashSet<string>();
            for (var number = 0; number < RandomCount; number++)
            {
                var mutator = new MessageMutator(new Random(number), seed);
                mutator.Apply(mutation, otherSeed);
                results.Add(Encoding.Latin1.GetString(mutator.ToArray()));
            }

            Assert.True(results.Count > 5, $"{mutation} has only {results.Count} different results.");
        }
    }

    [Fact]
    public void AMessageNeverExceedsTheMaximumLength()
    {
        var seed = CreateSeed(new string('<', 3 * MaximumLength));
        for (var number = 0; number < RandomCount; number++)
        {
            var mutator = new MessageMutator(new Random(number), seed);
            mutator.Apply(Mutation.RepeatRange, seed);
            mutator.Apply(Mutation.Splice, seed);
            mutator.Apply(Mutation.InsertMarkup, seed);
            Assert.InRange(mutator.ToArray().Length, 0, MaximumLength);
        }
    }

    [Fact]
    public void ANumberAlwaysProducesTheSameCase()
    {
        for (var number = 1; number <= RandomCount; number++)
        {
            var first = new CaseFactory(new SeedSource([])).Create(number);
            var second = new CaseFactory(new SeedSource([])).Create(number);
            Assert.Equal(first.Bytes, second.Bytes);
            Assert.Equal(first.Charset, second.Charset);
            Assert.Equal(first.ContextElement.Name, second.ContextElement.Name);
            Assert.Equal(first.ParserOptions.MaximumNodeCount, second.ParserOptions.MaximumNodeCount);
            Assert.Equal(first.ParserOptions.MaximumOpenElementCount, second.ParserOptions.MaximumOpenElementCount);
        }
    }

    private static Seed CreateSeed(string text)
    {
        return new Seed(Encoding.Latin1.GetBytes(text), null);
    }
}
