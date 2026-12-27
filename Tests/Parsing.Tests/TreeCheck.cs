using Std.Html.Dom;
using Std.Html.Fuzzer;
using Xunit;

namespace Std.Html.Parsing.Tests;

internal static class TreeCheck
{
    public static void Run(ContainerNode root)
    {
        var validator = new TreeValidator(null);
        Assert.Null(validator.FindProblem(root));
    }
}
