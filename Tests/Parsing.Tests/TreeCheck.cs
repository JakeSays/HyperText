using HyperText.Dom;
using HyperText.Fuzzer;
using Xunit;

namespace HyperText.Parsing.Tests;

internal static class TreeCheck
{
    public static void Run(ContainerNode root)
    {
        var validator = new TreeValidator(null);
        Assert.Null(validator.FindProblem(root));
    }
}
