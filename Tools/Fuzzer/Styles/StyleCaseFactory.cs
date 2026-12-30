using System;
using HyperText.Css;

namespace HyperText.Fuzzer.Styles;

// Creates cases for the parser of CSS.
internal sealed class StyleCaseFactory : CaseFactory
{
    // Many errors in the same style sheet would only hide each other.
    private const int MaximumMutationCount = 6;

    // One in this many cases differs from what is usual.
    private const int SmallLimitRatio = 8;
    private const int MaximumSmallLimit = 20;
    private const int GeneratedRatio = 3;

    private static readonly Mutation[] Mutations = Enum.GetValues<Mutation>();

    private readonly StyleSeedSource _seeds;
    private readonly DeclarationGenerator _declarations = new();

    public override int SeedFileCount => _seeds.FileCount;

    public StyleCaseFactory(StyleSeedSource seeds)
    {
        _seeds = seeds;
    }

    public override FuzzCase Create(int number)
    {
        var random = new Random(number);
        var seed = LoadSeed(random);
        var mutator = new InputMutator(random, StylePieces.Format, seed);
        var mutationCount = random.Next(MaximumMutationCount + 1);
        for (var i = 0; i < mutationCount; i++)
        {
            var mutation = Mutations[random.Next(Mutations.Length)];
            var otherSeed = mutation is Mutation.Splice
                ? LoadSeed(random)
                : seed;
            mutator.Apply(mutation, otherSeed);
        }

        var hasSmallLimits = random.Next(SmallLimitRatio) == 0;
        var options = hasSmallLimits
            ? new CssParserOptions(random.Next(1, MaximumSmallLimit), random.Next(1, MaximumSmallLimit))
            : new CssParserOptions();
        var isQuirksMode = random.Next(2) == 0;
        var isHtmlDocument = random.Next(2) == 0;
        var context = new CssParserContext(isHtmlDocument, isQuirksMode, options);
        return new StyleCase(number, mutator.ToArray(), context, !hasSmallLimits);
    }

    private byte[] LoadSeed(Random random)
    {
        return random.Next(GeneratedRatio) == 0
            ? _declarations.Create(random)
            : _seeds.Load(random);
    }
}
