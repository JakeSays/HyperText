using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HyperText.Dom;
using HyperText.Idl.Semantics;
using HyperText.Parsing;
using Xunit;

namespace HyperText.CodeGenerator.Tests;

// Compares the public classes with the interfaces that the standards publish. Every member has to
// be there, unless the file Differences.txt contains a reason.
public sealed class InterfaceCompletenessTests
{
    private const string DefinitionDirectory = "Tools/CodeGenerator/Definitions";
    private const string HtmlPrefix = "HTML";
    private const string DictionarySuffix = "Init";
    private const string OptionSuffix = "Options";

    private readonly InterfaceDifferences _differences = InterfaceDifferences.Read(GetCompletenessPath("Differences.txt"));
    private readonly Dictionary<string, string> _typeNames = [];
    private readonly MemberNameMap _memberNames;
    private readonly InterfaceSet _interfaces;
    private readonly List<string> _problems = [];

    public InterfaceCompletenessTests()
    {
        var directory = Path.Combine(GetRepositoryDirectory(), DefinitionDirectory);
        _interfaces = InterfaceSet.Read(Path.Combine(directory, "Interfaces"));
        _memberNames = MemberNameMap.Read(Path.Combine(directory, "MemberNames.txt"));
        foreach (var item in ElementClassReader.Read(directory))
        {
            _typeNames.Add(item.InterfaceName, item.ClassName);
        }

        foreach (var line in DefinitionLine.ReadAll(GetCompletenessPath("TypeNames.txt")))
        {
            var parts = line.Text.Split(' ');
            _typeNames.Add(parts[0], parts[1]);
        }
    }

    [Fact]
    public void EveryPublishedMemberExists()
    {
        foreach (var definition in _interfaces.Interfaces)
        {
            CheckInterface(definition);
        }

        foreach (var definition in _interfaces.Dictionaries)
        {
            CheckDictionary(definition);
        }

        _problems.AddRange(_differences.UnusedEntries.Select(entry => $"The difference '{entry}' is not necessary"));
        Assert.True(_problems.Count == 0, string.Join('\n', _problems));
    }

    private static string GetRepositoryDirectory()
    {
        return typeof(InterfaceCompletenessTests).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key is "RepositoryDirectory")
            .Value!;
    }

    private static string GetCompletenessPath(string file)
    {
        return Path.Combine(AppContext.BaseDirectory, "Completeness", file);
    }

    // The standards do not have namespaces, so the type can be in any of ours.
    private static Type? FindType(string name)
    {
        return typeof(Document).Assembly.GetExportedTypes()
            .Concat(typeof(HtmlParser).Assembly.GetExportedTypes())
            .FirstOrDefault(type => type.Name == name && !type.IsNested);
    }

    // An extension property consists of two methods, which start with "get_" and "set_".
    private static MemberInfo? FindMember(Type type, string name)
    {
        const BindingFlags Flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy;
        return type.GetMember(name, Flags).FirstOrDefault() ?? type.GetMember($"get_{name}", Flags).FirstOrDefault();
    }

    // An attribute such as "onclick" contains a script.
    private static bool IsHandler(MemberDefinition member, string name)
    {
        return member is AttributeDefinition && name.StartsWith("on", StringComparison.Ordinal) && name.All(char.IsAsciiLetterLower);
    }

    private void CheckInterface(InterfaceDefinition definition)
    {
        var name = definition.Name.Text;
        if (GetType(name) is not { } type)
        {
            return;
        }

        var knownNames = new HashSet<string>();
        foreach (var member in definition.Members)
        {
            // Constants are the values of an enum in C#, and an operation that lacks a name is an
            // indexer.
            if (member is ConstantDefinition || member.Name?.Text is not { } memberName || !knownNames.Add(memberName) || IsHandler(member, memberName))
            {
                continue;
            }

            var needsSetter = member is AttributeDefinition { ReadOnly: false };
            CheckMember(type, name, memberName, needsSetter);
        }
    }

    private void CheckDictionary(DictionaryDefinition definition)
    {
        var name = definition.Name.Text;
        if (GetType(name) is not { } type)
        {
            return;
        }

        foreach (var member in definition.Members)
        {
            CheckMember(type, name, member.Name.Text, false);
        }
    }

    // The result is null if the interface is left out or missing.
    private Type? GetType(string interfaceName)
    {
        if (_differences.Find(interfaceName, out _))
        {
            return null;
        }

        var name = _typeNames.GetValueOrDefault(interfaceName);
        if (name is null)
        {
            name = interfaceName.StartsWith(HtmlPrefix, StringComparison.Ordinal)
                ? interfaceName[HtmlPrefix.Length..]
                : interfaceName;
            name = name.EndsWith(DictionarySuffix, StringComparison.Ordinal)
                ? name[..^DictionarySuffix.Length] + OptionSuffix
                : name;
        }

        var type = FindType(name);
        if (type is null)
        {
            _problems.Add($"{interfaceName}: the class {name} is missing");
        }

        return type;
    }

    private void CheckMember(Type type, string interfaceName, string memberName, bool needsSetter)
    {
        var fullName = $"{interfaceName}.{memberName}";
        var name = _memberNames.GetName(interfaceName, memberName);
        if (_differences.Find(fullName, out var replacement))
        {
            if (replacement is null)
            {
                return;
            }

            var parts = replacement.Split('.');
            if (FindType(parts[0]) is not { } otherType || FindMember(otherType, parts[1]) is null)
            {
                _problems.Add($"{fullName}: its replacement {replacement} is missing");
            }

            return;
        }

        var member = FindMember(type, name);
        if (member is null)
        {
            _problems.Add($"{fullName}: {type.Name}.{name} is missing");
        }
        else if (needsSetter && member is PropertyInfo property && property.GetSetMethod() is null)
        {
            _problems.Add($"{fullName}: {type.Name}.{name} does not have a setter");
        }
    }
}
