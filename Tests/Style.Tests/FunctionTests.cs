using System.Diagnostics;
using Xunit;

namespace HyperText.Style.Tests;

// Functions of "@function" rules
public sealed class FunctionTests
{
    [Fact]
    public void ReplacesCallWithResult()
    {
        Assert.Equal("20px", FindWidth("@function --double(--size) { result: calc(var(--size) * 2); }", "--double(10px)"));
    }

    [Fact]
    public void ReadsArgumentWithComma()
    {
        const string Rules = "@function --smaller(--sizes, --other) { result: min(var(--sizes), var(--other)); }";
        Assert.Equal("5px", FindWidth(Rules, "--smaller({ 10px, 5px }, 7px)"));
    }

    [Fact]
    public void UsesDefaultValue()
    {
        const string Rules = "@function --sum(--first, --second: calc(var(--first) + 1px)) { result: calc(var(--first) + var(--second)); }";
        Assert.Equal("5px", FindWidth(Rules, "--sum(2px)"));
        Assert.Equal("9px", FindWidth(Rules, "--sum(2px, 7px)"));
    }

    [Fact]
    public void UsesDefaultValueForWrongType()
    {
        Assert.Equal("3px", FindWidth("@function --size(--value <length>: 3px) { result: var(--value); }", "--size(red)"));
    }

    [Theory]
    [InlineData("--size()")]
    [InlineData("--size(1px, 2px)")]
    [InlineData("--missing(1px)")]
    public void IgnoresWrongCall(string call)
    {
        Assert.Equal("auto", FindWidth("@function --size(--value) { result: var(--value); }", call));
    }

    [Fact]
    public void IgnoresResultWithWrongType()
    {
        Assert.Equal("auto", FindWidth("@function --size() returns <color> { result: 10px; }", "--size()"));
    }

    [Fact]
    public void FindsVariablesOfFunctionBeforeThoseOfElement()
    {
        const string Rules = "div { --size: 1px; --other: 2px; } @function --sum() { --size: 10px; result: calc(var(--size) + var(--other)); }";
        Assert.Equal("12px", FindWidth(Rules, "--sum()"));
    }

    [Fact]
    public void LastResultThatAppliesWins()
    {
        const string Rules = "@function --size() { result: 1px; @media (width > 1px) { result: 2px; } @media print { result: 3px; } }";
        Assert.Equal("2px", FindWidth(Rules, "--size()"));
    }

    [Fact]
    public void IgnoresCircle()
    {
        Assert.Equal("auto", FindWidth("@function --one() { result: --two(); } @function --two() { result: --one(); }", "--one()"));
    }

    [Fact]
    public void AllowsCallInArgument()
    {
        Assert.Equal("40px", FindWidth("@function --double(--size) { result: calc(var(--size) * 2); }", "--double(--double(10px))"));
    }

    // Each function calls the next one twice, which makes 2⁴⁰ calls.
    [Fact]
    public void LimitsNumberOfCalls()
    {
        var rules = "@function --f40() { result: 0px; }";
        for (var i = 0; i < 40; i++)
        {
            rules += $"@function --f{i}() {{ result: calc(--f{i + 1}() + --f{i + 1}()); }}";
        }

        var watch = Stopwatch.StartNew();
        Assert.Equal("auto", FindWidth(rules, "--f0()"));
        Assert.True(watch.Elapsed.TotalSeconds < 10);
    }

    [Fact]
    public void LimitIsOption()
    {
        const string Rules = "@function --double(--size) { result: calc(var(--size) * 2); }";
        Assert.Equal("40px", FindWidth(Rules, "--double(--double(10px))", new StyleOptions(maximumFunctionCallCount: 2)));
        Assert.Equal("auto", FindWidth(Rules, "--double(--double(10px))", new StyleOptions(maximumFunctionCallCount: 1)));
    }

    [Fact]
    public void ShadowTreeHasOwnFunctions()
    {
        using var document = new StyledDocument("""
            <style>
                @function --size() { result: 1px; }
                @function --outer() { result: --size(); }
            </style>
            <div id="host">
                <template shadowrootmode="open">
                    <style>
                        @function --size() { result: 5px; }
                        p { width: --size(); height: --outer(); }
                    </style>
                    <p></p>
                </template>
            </div>
            """);
        var paragraph = document.Find("host").ShadowRoot!.LastElementChild!;
        var style = document.Engine.GetStyle(paragraph).Style;
        Assert.Equal("5px", style.Box.Width.ToString());
        Assert.Equal("1px", style.Box.Height.ToString());
    }

    private static string FindWidth(string rules, string value, StyleOptions? options = null)
    {
        using var document = new StyledDocument($"<style>{rules} #a {{ width: {value}; }}</style><div id=\"a\"></div>", options);
        return document.GetValue("a", "width");
    }
}
