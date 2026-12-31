using System.Collections.Generic;
using System.IO;
using System.Linq;
using HyperText.Idl;
using HyperText.Idl.Diagnostics;
using HyperText.Idl.Semantics;

namespace HyperText.CodeGenerator;

// The interfaces from the published IDL files, complete with their partial definitions and mixins.
internal sealed class InterfaceSet
{
    private const string FilePattern = "*.idl";

    private readonly Dictionary<string, InterfaceDefinition> _interfaces;
    private readonly Dictionary<string, MixinDefinition> _mixins;

    public List<InterfaceDefinition> Interfaces => [.. _interfaces.Values];

    public List<DictionaryDefinition> Dictionaries { get; }

    private InterfaceSet(Dictionary<string, InterfaceDefinition> interfaces, Dictionary<string, MixinDefinition> mixins, List<DictionaryDefinition> dictionaries)
    {
        _interfaces = interfaces;
        _mixins = mixins;
        Dictionaries = dictionaries;
    }

    // The files refer to some interfaces of other standards, which are not needed here. Those names
    // stay unknown.
    public static InterfaceSet Read(string directory)
    {
        var diagnostics = new DiagnosticBag();
        var compiler = new IdlCompiler();
        string[] paths = [.. Directory.GetFiles(directory, FilePattern).Order()];
        var compilation = compiler.Compile(paths, diagnostics, null, true)
            ?? throw new InvalidDataException($"The interface files are not valid:\n{string.Join('\n', diagnostics)}");
        var interfaces = compilation.Definitions
            .OfType<InterfaceDefinition>()
            .ToDictionary(definition => definition.Name.Text);
        var mixins = compilation.Mixins.ToDictionary(definition => definition.Name.Text);
        List<DictionaryDefinition> dictionaries = [.. compilation.Definitions.OfType<DictionaryDefinition>()];
        return new InterfaceSet(interfaces, mixins, dictionaries);
    }

    public InterfaceDefinition GetInterface(string name)
    {
        return _interfaces.GetValueOrDefault(name)
            ?? throw new InvalidDataException($"The interface '{name}' is not in the interface files");
    }

    public MixinDefinition? FindMixin(string name)
    {
        return _mixins.GetValueOrDefault(name);
    }
}
