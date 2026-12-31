using System.Collections.Generic;
using System.Linq;

namespace HyperText.CodeGenerator;

// Generates the method that finds the entry for a name from its characters. The method is a state
// machine: a switch on the length, then switches on single characters until one candidate is left,
// then a comparison of the remaining characters.
internal sealed class RecognizerGenerator
{
    private readonly SourceBuilder _source;
    private readonly string _resultType;

    public RecognizerGenerator(SourceBuilder source, string resultType)
    {
        _source = source;
        _resultType = resultType;
    }

    public void AppendFind(List<RecognizerEntry> entries)
    {
        var groups = entries.GroupBy(entry => entry.Text.Length).OrderBy(group => group.Key).ToList();

        _source.AppendComment("The comparison is exact, so HTML text has to be in lower case already.");
        _source.AppendLine($"public static {_resultType}? Find(ReadOnlySpan<char> name)");
        _source.OpenBlock();
        _source.AppendLine("switch (name.Length)");
        _source.OpenBlock();
        foreach (var group in groups)
        {
            AppendCase(group.Key.ToString(), $"return {GetMethodName(group.Key)}(name);");
        }

        AppendDefault();
        _source.CloseBlock();
        _source.CloseBlock();

        foreach (var group in groups)
        {
            _source.AppendEmptyLine();
            _source.AppendLine($"private static {_resultType}? {GetMethodName(group.Key)}(ReadOnlySpan<char> name)");
            _source.OpenBlock();
            var isChecked = new bool[group.Key];
            var candidates = group.ToList();
            AppendStep(candidates, isChecked);
            _source.CloseBlock();
        }
    }

    private static string GetMethodName(int length)
    {
        return $"FindWithLength{length}";
    }

    private void AppendCase(string label, string statement)
    {
        _source.AppendLine($"case {label}:");
        _source.Indent();
        _source.AppendLine(statement);
        _source.Outdent();
    }

    private void AppendDefault()
    {
        _source.AppendLine("default:");
        _source.Indent();
        _source.AppendLine("return null;");
        _source.Outdent();
    }

    private void AppendStep(List<RecognizerEntry> candidates, bool[] isChecked)
    {
        if (candidates.Count is 1)
        {
            AppendComparison(candidates[0], isChecked);
            return;
        }

        var position = FindBestPosition(candidates);
        isChecked[position] = true;
        _source.AppendLine($"switch (name[{position}])");
        _source.OpenBlock();
        foreach (var group in candidates.GroupBy(candidate => candidate.Text[position]).OrderBy(group => group.Key))
        {
            _source.AppendLine($"case '{group.Key}':");
            _source.Indent();
            var remaining = group.ToList();
            AppendStep(remaining, isChecked);
            _source.Outdent();
        }

        AppendDefault();
        _source.CloseBlock();
        isChecked[position] = false;
    }

    // The position with the most different characters leaves the fewest candidates for the next
    // step.
    private static int FindBestPosition(List<RecognizerEntry> candidates)
    {
        var bestPosition = 0;
        var bestCount = 0;
        for (var position = 0; position < candidates[0].Text.Length; position++)
        {
            var count = candidates.Select(candidate => candidate.Text[position]).Distinct().Count();
            if (count > bestCount)
            {
                bestPosition = position;
                bestCount = count;
            }
        }

        return bestPosition;
    }

    private void AppendComparison(RecognizerEntry candidate, bool[] isChecked)
    {
        if (isChecked.All(value => value))
        {
            _source.AppendLine($"return {candidate.Result};");
            return;
        }

        var elements = new List<string>();
        for (var position = 0; position < candidate.Text.Length; position++)
        {
            var element = isChecked[position]
                ? "_"
                : $"'{candidate.Text[position]}'";
            elements.Add(element);
        }

        var pattern = string.Join(", ", elements);
        _source.AppendLine($"if (name is [{pattern}])");
        _source.OpenBlock();
        _source.AppendLine($"return {candidate.Result};");
        _source.CloseBlock();
        _source.AppendEmptyLine();
        _source.AppendLine("return null;");
    }
}
