using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HyperText.Fuzzer.Styles;
using Xunit;

namespace HyperText.Fuzzer.Tests;

public sealed class InputMutatorTests
{
    private const int RandomCount = 200;
    private const int MaximumLength = 256 * 1024;

    // Every mutation has to work for every input, even for an empty one.
    [Theory]
    [InlineData("")]
    [InlineData("x")]
    [InlineData("<")]
    [InlineData("a<b>c</b>d")]
    [InlineData("a{b:c;;d:(e")]
    public void EveryMutationWorksForShortInputs(string text)
    {
        var seed = Encoding.Latin1.GetBytes(text);
        foreach (var format in new[] { MarkupPieces.Format, StylePieces.Format })
        {
            foreach (var mutation in Enum.GetValues<Mutation>())
            {
                for (var number = 0; number < RandomCount; number++)
                {
                    var mutator = new InputMutator(new Random(number), format, seed);
                    mutator.Apply(mutation, seed);
                    mutator.Apply(mutation, seed);
                    Assert.InRange(mutator.ToArray().Length, 0, MaximumLength);
                }
            }
        }
    }

    [Fact]
    public void EveryMutationChangesSomething()
    {
        var seed = Encoding.Latin1.GetBytes("<p>one<b>two</b>three<i>four</i>five");
        var otherSeed = Encoding.Latin1.GetBytes("<table><tr><td>cell</table>");
        foreach (var mutation in Enum.GetValues<Mutation>())
        {
            var results = new HashSet<string>();
            for (var number = 0; number < RandomCount; number++)
            {
                var mutator = new InputMutator(new Random(number), MarkupPieces.Format, seed);
                mutator.Apply(mutation, otherSeed);
                results.Add(Encoding.Latin1.GetString(mutator.ToArray()));
            }

            Assert.True(results.Count > 5, $"{mutation} has only {results.Count} different results.");
        }
    }

    // A block belongs together with all blocks inside of it.
    [Fact]
    public void PartsAreComplete()
    {
        var format = new InputFormat(["x"], "{", "}");
        var seed = Encoding.Latin1.GetBytes("a{b{c}d{e}}f");
        var results = new HashSet<string>();
        for (var number = 0; number < RandomCount; number++)
        {
            var mutator = new InputMutator(new Random(number), format, seed);
            mutator.Apply(Mutation.DeletePart, seed);
            results.Add(Encoding.Latin1.GetString(mutator.ToArray()));
        }

        Assert.Equal(["af", "a{bd{e}}f", "a{b{c}d{e}}f", "a{b{c}d}f"], results.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void AnInputNeverExceedsTheMaximumLength()
    {
        var seed = Encoding.Latin1.GetBytes(new string('<', 3 * MaximumLength));
        for (var number = 0; number < RandomCount; number++)
        {
            var mutator = new InputMutator(new Random(number), MarkupPieces.Format, seed);
            mutator.Apply(Mutation.RepeatRange, seed);
            mutator.Apply(Mutation.Splice, seed);
            mutator.Apply(Mutation.InsertPiece, seed);
            Assert.InRange(mutator.ToArray().Length, 0, MaximumLength);
        }
    }

    [Fact]
    public void ANumberAlwaysProducesTheSameMessage()
    {
        for (var number = 1; number <= RandomCount; number++)
        {
            var first = (MessageCase)new MessageCaseFactory(new SeedSource([])).Create(number);
            var second = (MessageCase)new MessageCaseFactory(new SeedSource([])).Create(number);
            Assert.Equal(first.Bytes, second.Bytes);
            Assert.Equal(first.Describe(), second.Describe());
        }
    }

    [Fact]
    public void ANumberAlwaysProducesTheSameStyleSheet()
    {
        var firstFactory = new StyleCaseFactory(new StyleSeedSource([]));
        var secondFactory = new StyleCaseFactory(new StyleSeedSource([]));
        for (var number = 1; number <= RandomCount; number++)
        {
            var first = firstFactory.Create(number);
            var second = secondFactory.Create(number);
            Assert.Equal(first.Bytes, second.Bytes);
            Assert.Equal(first.Describe(), second.Describe());
        }
    }
}
