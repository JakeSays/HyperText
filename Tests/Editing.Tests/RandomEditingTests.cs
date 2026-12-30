using Xunit;

namespace HyperText.Editing.Tests;

public sealed class RandomEditingTests
{
    [Fact]
    public void RandomCommandsKeepRules()
    {
        const int MessageCount = 500;
        const int CommandCount = 12;
        for (var seed = 0; seed < MessageCount; seed++)
        {
            var problem = new RandomEditor(seed).Run(CommandCount);
            Assert.True(problem is null, $"Message {seed}: {problem}");
        }
    }

    // A quote with its original CSS has style sheets.
    [Fact]
    public void StyleSheetsDoNotPreventFormats()
    {
        const int MessageCount = 500;
        const int CommandCount = 8;
        for (var seed = 0; seed < MessageCount; seed++)
        {
            var problem = new RandomEditor(seed).RunWithRules(CommandCount);
            Assert.True(problem is null, $"Message {seed}: {problem}");
        }
    }
}
