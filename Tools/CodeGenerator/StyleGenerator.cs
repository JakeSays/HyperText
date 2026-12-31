using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HyperText.CodeGenerator;

// Generates the classes that store the computed style of an element. Each of them contains a group
// of related properties.
internal sealed class StyleGenerator
{
    private const string OutputDirectory = "Style/Generated";
    private const string PropertyType = "CssPropertyId";
    private const string PropertyParameter = "property";
    private const string ChangeType = "StyleChange";
    private const string CssNamespace = "HyperText.Css";
    private const string CssValueNamespace = "HyperText.Css.Values";
    private const string StyleValueNamespace = "HyperText.Style.Values";
    private const string KeywordType = "CssValueKeyword";
    private const string ParsedValueType = "CssValue";

    // The effects of a property, from the strongest to the weakest.
    private static readonly string[] Effects = ["Layout", "Paint"];

    // The result for a change of any other property. A style with such a change still has to
    // replace the old one.
    private const string InvisibleEffect = "Invisible";

    private readonly CssPropertyTable _table;
    private readonly List<IGrouping<string, CssLonghand>> _groups;

    public StyleGenerator(CssPropertyTable table)
    {
        _table = table;
        _groups =
        [
            .. table.Longhands
                .Where(longhand => longhand.Field is not null)
                .GroupBy(longhand => longhand.Field!.Group)
                .OrderBy(group => group.Key, StringComparer.Ordinal),
        ];
        foreach (var group in _groups)
        {
            if (group.Any(longhand => longhand.IsInherited != group.First().IsInherited))
            {
                throw new InvalidDataException($"Only a part of the group {group.Key} is inherited");
            }
        }
    }

    public List<GeneratedFile> CreateFiles()
    {
        return
        [
            .. _groups.Select(CreateGroupClass),
            CreateStyleClass(),
            CreateBuilderClass(),
            CreatePropertyClass(),
        ];
    }

    private GeneratedFile CreatePropertyClass()
    {
        const string ClassName = "StyleProperties";
        var source = CreateSource(CssNamespace);
        source.AppendLine($"internal static class {ClassName}");
        source.OpenBlock();
        source.AppendComment("Whether the style stores the property. It replaces the others by another property first. The argument is not a shorthand.");
        source.AppendLine($"public static bool HasField({PropertyType} {PropertyParameter})");
        source.OpenBlock();
        source.AppendLine($"switch ({PropertyParameter})");
        source.OpenBlock();
        foreach (var longhand in _table.Longhands.Where(longhand => longhand.Field is null))
        {
            source.AppendLine($"case {PropertyType}.{longhand.Identifier}:");
        }

        source.Indent();
        source.AppendLine("return false;");
        source.Outdent();
        source.AppendLine("default:");
        source.Indent();
        source.AppendLine("return true;");
        source.Outdent();
        source.CloseBlock();
        source.CloseBlock();
        return CloseFile(source, ClassName);
    }

    private static GeneratedFile CreateGroupClass(IGrouping<string, CssLonghand> group)
    {
        var className = GetClassName(group.Key);
        var namespaces = new List<string>();
        if (group.Any(longhand => longhand.Field!.TypeName is KeywordType or ParsedValueType))
        {
            namespaces.Add(CssNamespace);
        }

        if (group.Any(longhand => longhand.Field!.TypeName is ParsedValueType))
        {
            namespaces.Add(CssValueNamespace);
        }

        // The comparison of two styles always needs one of these types.
        namespaces.Add(StyleValueNamespace);
        var source = CreateSource([.. namespaces]);
        source.AppendLine($"internal sealed partial class {className}");
        source.OpenBlock();
        foreach (var longhand in group)
        {
            // The builder sets all properties, but the compiler cannot know that.
            var initializer = longhand.Field!.TypeName is ParsedValueType
                ? " = CssKeywordValue.Create(CssValueKeyword.Initial);"
                : "";
            source.AppendLine($"public {longhand.Field.TypeName} {longhand.Identifier} {{ get; set; }}{initializer}");
            source.AppendEmptyLine();
        }

        source.AppendLine($"public {className} Clone()");
        source.OpenBlock();
        source.AppendLine($"return ({className})MemberwiseClone();");
        source.CloseBlock();
        source.AppendEmptyLine();
        source.AppendLine($"public {ChangeType} Compare({className} other)");
        source.OpenBlock();
        source.AppendLine("if (ReferenceEquals(this, other))");
        source.OpenBlock();
        source.AppendLine($"return {ChangeType}.None;");
        source.CloseBlock();
        source.AppendEmptyLine();
        foreach (var effect in Effects)
        {
            AppendComparison(source, group.Where(longhand => longhand.Field!.Effect == effect), effect);
        }

        AppendComparison(source, group.Where(static longhand => !Effects.Contains(longhand.Field!.Effect)), InvisibleEffect);
        source.AppendLine($"return {ChangeType}.None;");
        source.CloseBlock();
        return CloseFile(source, className);
    }

    private static void AppendComparison(SourceBuilder source, IEnumerable<CssLonghand> longhands, string effect)
    {
        var conditions = longhands
            .Select(longhand => CreateDifference(longhand, longhand.Identifier, $"other.{longhand.Identifier}"))
            .ToList();
        if (conditions.Count == 0)
        {
            return;
        }

        for (var i = 0; i < conditions.Count; i++)
        {
            var start = i == 0
                ? "if ("
                : "    || ";
            var end = i == conditions.Count - 1
                ? ")"
                : "";
            source.AppendLine($"{start}{conditions[i]}{end}");
        }

        source.OpenBlock();
        source.AppendLine($"return {ChangeType}.{effect};");
        source.CloseBlock();
        source.AppendEmptyLine();
    }

    private GeneratedFile CreateStyleClass()
    {
        const string ClassName = "ComputedStyle";
        var source = CreateSource("System", "System.Diagnostics.CodeAnalysis", CssNamespace, CssValueNamespace, StyleValueNamespace);
        source.AppendLine($"internal sealed partial class {ClassName}");
        source.OpenBlock();
        foreach (var group in _groups)
        {
            source.AppendLine($"public {GetClassName(group.Key)} {group.Key} {{ get; private set; }}");
            source.AppendEmptyLine();
        }

        AppendAssignments(source, "CreateGroups()", group => $"new {GetClassName(group.Key)}()");
        AppendAssignments(source, "ShareGroups(StyleBuilder builder)", group => $"builder.{group.Key}");
        source.AppendLine($"private {ChangeType} CompareGroups({ClassName} other)");
        source.OpenBlock();
        source.AppendLine($"var change = {ChangeType}.None;");
        foreach (var group in _groups)
        {
            source.AppendLine($"change = StyleChanges.Max(change, {group.Key}.Compare(other.{group.Key}));");
        }

        source.AppendLine("return change;");
        source.CloseBlock();
        source.AppendEmptyLine();
        source.AppendComment("The computed value as a value of the parser, for its text.");
        AppendSwitch(source, "public CssValue GetValue", longhand =>
            $"return StyleValueWriter.{longhand.Field!.Writer}({longhand.Field.Group}.{longhand.Identifier});");
        return CloseFile(source, $"{ClassName}.Groups");
    }

    // A method that sets all groups.
    private void AppendAssignments(SourceBuilder source, string signature, Func<IGrouping<string, CssLonghand>, string> createValue)
    {
        source.AppendLine("[MemberNotNull(");
        source.Indent();
        source.AppendList(_groups.ConvertAll(group => $"nameof({group.Key})"), ",", ")]");
        source.Outdent();
        source.AppendLine($"private void {signature}");
        source.OpenBlock();
        foreach (var group in _groups)
        {
            source.AppendLine($"{group.Key} = {createValue(group)};");
        }

        source.CloseBlock();
        source.AppendEmptyLine();
    }

    private GeneratedFile CreateBuilderClass()
    {
        const string ClassName = "StyleBuilder";
        var source = CreateSource("System", "System.Diagnostics.CodeAnalysis", CssNamespace, CssValueNamespace);
        source.AppendLine($"internal sealed partial class {ClassName}");
        source.OpenBlock();
        foreach (var group in _groups)
        {
            source.AppendLine($"private bool _owns{group.Key};");
            source.AppendEmptyLine();
        }

        foreach (var group in _groups)
        {
            source.AppendLine($"public {GetClassName(group.Key)} {group.Key} {{ get; private set; }}");
            source.AppendEmptyLine();
        }

        AppendAssignments(source, "ShareGroups(ComputedStyle inherited, ComputedStyle initial)", SelectOrigin);
        foreach (var group in _groups)
        {
            AppendOwner(source, group.Key);
        }

        AppendSwitch(source, "private void SetValue", longhand => CreateAssignment(longhand, $"To{longhand.Field!.Type}(value)"), ", CssValue value");
        source.AppendEmptyLine();
        AppendSwitch(source, "private void CopyValue", longhand =>
            CreateAssignment(longhand, $"source.{longhand.Field!.Group}.{longhand.Identifier}"), ", ComputedStyle source");
        return CloseFile(source, $"{ClassName}.Groups");
    }

    // An element starts with the inherited groups of its parent and with the initial values of all
    // others.
    private static string SelectOrigin(IGrouping<string, CssLonghand> group)
    {
        return group.First().IsInherited
            ? $"inherited.{group.Key}"
            : $"initial.{group.Key}";
    }

    // The first change of a group creates a copy.
    private static void AppendOwner(SourceBuilder source, string group)
    {
        source.AppendLine($"public {GetClassName(group)} Change{group}()");
        source.OpenBlock();
        source.AppendLine($"if (!_owns{group})");
        source.OpenBlock();
        source.AppendLine($"{group} = {group}.Clone();");
        source.AppendLine($"_owns{group} = true;");
        source.CloseBlock();
        source.AppendEmptyLine();
        source.AppendLine($"return {group};");
        source.CloseBlock();
        source.AppendEmptyLine();
    }

    private static string CreateAssignment(CssLonghand longhand, string expression)
    {
        var group = longhand.Field!.Group;
        var condition = CreateDifference(longhand, $"{group}.{longhand.Identifier}", ToLocalName(longhand));
        return $"var {ToLocalName(longhand)} = {expression};|if ({condition})|{{"
            + $"|    Change{group}().{longhand.Identifier} = {ToLocalName(longhand)};|}}||break;";
    }

    // Values of the parser are objects, and equal ones can come from different places of a style
    // sheet.
    private static string CreateDifference(CssLonghand longhand, string first, string second)
    {
        return longhand.Field!.TypeName is ParsedValueType
            ? $"!{ParsedValueType}.AreEqual({first}, {second})"
            : $"{first} != {second}";
    }

    private static string ToLocalName(CssLonghand longhand)
    {
        // An identifier such as "float" would be a word of C#.
        return $"{char.ToLowerInvariant(longhand.Identifier[0])}{longhand.Identifier[1..]}Value";
    }

    private void AppendSwitch(SourceBuilder source, string signature, Func<CssLonghand, string> createBody, string parameters = "")
    {
        source.AppendLine($"{signature}({PropertyType} {PropertyParameter}{parameters})");
        source.OpenBlock();
        source.AppendLine($"switch ({PropertyParameter})");
        source.OpenBlock();
        foreach (var longhand in _table.Longhands.Where(longhand => longhand.Field is not null))
        {
            source.AppendLine($"case {PropertyType}.{longhand.Identifier}:");
            source.Indent();
            foreach (var line in createBody(longhand).Split('|'))
            {
                if (line.Length == 0)
                {
                    source.AppendEmptyLine();
                }
                else
                {
                    source.AppendLine(line);
                }
            }

            source.Outdent();
        }

        source.AppendLine("default:");
        source.Indent();
        source.AppendLine($"throw new ArgumentOutOfRangeException(nameof({PropertyParameter}), {PropertyParameter}, \"The style does not store the property.\");");
        source.Outdent();
        source.CloseBlock();
        source.CloseBlock();
    }

    private static string GetClassName(string group)
    {
        return $"{group}StyleGroup";
    }

    private static SourceBuilder CreateSource(params string[] namespaces)
    {
        var source = new SourceBuilder();
        source.AppendComment($"CodeGenerator produced this file from {CssPropertyTable.LonghandFile}. Change that file and run the tool again.");
        source.AppendEmptyLine();
        foreach (var name in namespaces)
        {
            source.AppendLine($"using {name};");
        }

        if (namespaces.Length > 0)
        {
            source.AppendEmptyLine();
        }

        source.AppendLine("namespace HyperText.Style;");
        source.AppendEmptyLine();
        return source;
    }

    private static GeneratedFile CloseFile(SourceBuilder source, string fileName)
    {
        source.CloseBlock();
        return new GeneratedFile($"{OutputDirectory}/{fileName}.cs", source.ToString());
    }
}
