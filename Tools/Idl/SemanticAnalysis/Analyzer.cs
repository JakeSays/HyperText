// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Idl.Diagnostics;
using HyperText.Idl.Semantics;
using HyperText.Idl.Syntax;
using HyperText.Idl.Text;

namespace HyperText.Idl.SemanticAnalysis;

/// <summary>
/// Turns a set of parsed documents into one <see cref="Compilation"/>: names bound, conditionals
/// evaluated, typedefs resolved through, partials merged and mixins folded in.
/// </summary>
/// <remarks>
/// The unit is the set. A name may be declared in one file and used in another, and — worse for
/// anyone hoping to work per-file — a <c>partial interface</c> or an <c>includes</c> statement in
/// one file *modifies* an interface declared in another. Those edges point from the extension to
/// the target, so no per-file dependency list could find them; only scanning the whole set can.
///
/// Three passes. **Collect** buckets the surviving syntax by name and reports duplicates.
/// **Build** constructs every declaration, mixins first so that folding has something to copy.
/// **Check** confirms every referenced name resolved, which is what makes it safe for anything
/// afterwards to read a <see cref="TypeReference.Target"/>.
/// </remarks>
internal sealed class Analyzer
{
    private readonly DiagnosticBag _diagnostics;
    private readonly ConditionEvaluator _conditions;

    private readonly TypeManager _types;
    private readonly Dictionary<string, TypeUseSyntax> _typedefs = new(StringComparer.Ordinal);
    private readonly List<TypeReference> _references = [];
    private readonly HashSet<string> _typedefsInProgress = new(StringComparer.Ordinal);

    private readonly Dictionary<string, DefinitionGroup> _groups = new(StringComparer.Ordinal);
    private readonly List<IncludesDefinitionSyntax> _includes = [];
    private readonly HashSet<string> _unresolved = new(StringComparer.Ordinal);
    private readonly bool _allowUnresolved;

    public Analyzer(DiagnosticBag diagnostics, IReadOnlyDictionary<string, string> defines,
        ITypeResolver? resolver = null, bool allowUnresolved = false)
    {
        _diagnostics = diagnostics;
        _conditions = new ConditionEvaluator(defines);
        _types = new TypeManager(resolver);
        _allowUnresolved = allowUnresolved;
    }

    public static Compilation? Analyze(IEnumerable<DocumentSyntax> documents,
        IReadOnlyDictionary<string, string> defines, DiagnosticBag diagnostics,
        ITypeResolver? resolver = null, bool allowUnresolved = false) =>
        new Analyzer(diagnostics, defines, resolver, allowUnresolved).Analyze(documents);

    /// <summary>
    /// Produces a compilation in which **every** reference is bound, or null if any name failed —
    /// there is no partially resolved result. Anything less would let a generator run against a
    /// tree with holes and emit plausible, wrong output.
    /// </summary>
    /// <remarks>
    /// Null is the whole failure signal; the errors are in the bag. A separate boolean would be a
    /// second way to say the same thing, and two signals for one condition eventually disagree.
    ///
    /// With unresolved names allowed, an undeclared one becomes a warning and the compilation
    /// comes back with the name listed in <see cref="Compilation.UnresolvedNames"/>. What makes
    /// that safe is that every reference to it reads <see cref="Unresolved"/>, which no consumer
    /// can mistake for a type it asked for. Everything else still fails the same way.
    /// </remarks>
    public Compilation? Analyze(IEnumerable<DocumentSyntax> documents)
    {
        var errorsBefore = _diagnostics.ErrorCount;

        foreach (var document in documents)
        {
            Collect(document);
        }

        var mixins = BuildMixins();
        var namespaces = BuildNamespaces();
        var types = BuildTypes();

        ResolveReferences();

        if (_diagnostics.ErrorCount != errorsBefore)
        {
            return null;
        }

        return new Compilation
        {
            Types = _types,
            Definitions = types,
            Mixins = mixins,
            Namespaces = namespaces,
            UnresolvedNames = [.. _unresolved.Order(StringComparer.Ordinal)],
        };
    }

    // ---- collect -------------------------------------------------------------------------------

    private void Collect(DocumentSyntax document)
    {
        foreach (var definition in document.Definitions)
        {
            if (!_conditions.IsActive(definition.Guards))
            {
                continue;
            }

            switch (definition)
            {
                case IncludesDefinitionSyntax includes:
                    _includes.Add(includes);
                    break;

                case TypedefDefinitionSyntax typedef:
                    AddTypedef(typedef);
                    break;

                default:
                    AddToGroup(definition);
                    break;
            }
        }
    }

    private void AddTypedef(TypedefDefinitionSyntax typedef)
    {
        if (!_typedefs.TryAdd(typedef.Name.Text, typedef.Type))
        {
            Error($"'{typedef.Name}' is declared more than once", typedef.Location);
        }
    }

    private void AddToGroup(DefinitionSyntax definition)
    {
        var name = NameOf(definition);

        if (name is null)
        {
            return;
        }

        if (!_groups.TryGetValue(name.Text, out var group))
        {
            group = new DefinitionGroup(name);
            _groups.Add(name.Text, group);
        }

        if (IsPartial(definition))
        {
            group.Partials.Add(definition);
            return;
        }

        if (group.Primary is not null)
        {
            Error($"'{name}' is declared more than once", definition.Location);
            return;
        }

        group.Primary = definition;
    }

    private static Identifier? NameOf(DefinitionSyntax definition) => definition switch
    {
        InterfaceDefinitionSyntax i => i.Name,
        MixinDefinitionSyntax m => m.Name,
        CallbackInterfaceDefinitionSyntax c => c.Name,
        CallbackDefinitionSyntax c => c.Name,
        DictionaryDefinitionSyntax d => d.Name,
        EnumDefinitionSyntax e => e.Name,
        NamespaceDefinitionSyntax n => n.Name,
        _ => null,
    };

    private static bool IsPartial(DefinitionSyntax definition) => definition switch
    {
        InterfaceDefinitionSyntax i => i.IsPartial,
        MixinDefinitionSyntax m => m.IsPartial,
        DictionaryDefinitionSyntax d => d.IsPartial,
        NamespaceDefinitionSyntax n => n.IsPartial,
        _ => false,
    };

    // ---- build ---------------------------------------------------------------------------------

    /// <summary>
    /// Every extended attribute written on the group, primary first and then each partial in the
    /// order its document was given.
    /// </summary>
    /// <remarks>
    /// A partial may carry its own — <c>[Exposed=Worker] partial interface</c> is how a spec adds a
    /// surface to one global without touching the primary — so taking only the primary's would drop
    /// them.
    /// </remarks>
    private ExtendedAttributeList GroupExtendedAttributes(DefinitionGroup group)
    {
        var attributes = ImmutableArray.CreateBuilder<ExtendedAttribute>();

        foreach (var part in group.InOrder())
        {
            foreach (var attribute in part.ExtendedAttributes)
            {
                attributes.Add(ConvertExtendedAttribute(attribute));
            }
        }

        return new ExtendedAttributeList(attributes.ToImmutable());
    }

    /// <summary>
    /// Mixins go first. Folding copies a mixin's members into every interface that includes it, so
    /// they have to exist by then — and nothing a mixin contains can point back at an interface
    /// except through a <see cref="TypeReference"/>, which resolves later anyway.
    /// </summary>
    private ImmutableArray<MixinDefinition> BuildMixins()
    {
        var mixins = ImmutableArray.CreateBuilder<MixinDefinition>();

        foreach (var group in Groups<MixinDefinitionSyntax>())
        {
            var members = ImmutableArray.CreateBuilder<MemberDefinition>();

            foreach (var part in group.InOrder())
            {
                AppendMembers(members, ((MixinDefinitionSyntax)part).Members, null);
            }

            var mixin = new MixinDefinition(group.PrimaryLocation, group.Name, members.ToImmutable())
            {
                PartialLocations = group.PartialLocations(),
                ExtendedAttributes = GroupExtendedAttributes(group),
            };

            mixins.Add(mixin);
            Declare(group.Name, mixin, group.PrimaryLocation);
        }

        return mixins.ToImmutable();
    }

    private ImmutableArray<NamespaceDefinition> BuildNamespaces()
    {
        var namespaces = ImmutableArray.CreateBuilder<NamespaceDefinition>();

        foreach (var group in Groups<NamespaceDefinitionSyntax>())
        {
            var members = ImmutableArray.CreateBuilder<MemberDefinition>();

            foreach (var part in group.InOrder())
            {
                AppendMembers(members, ((NamespaceDefinitionSyntax)part).Members, null);
            }

            var declaration = new NamespaceDefinition(group.PrimaryLocation, group.Name,
                members.ToImmutable())
            {
                PartialLocations = group.PartialLocations(),
                ExtendedAttributes = GroupExtendedAttributes(group),
            };

            namespaces.Add(declaration);
            Declare(group.Name, declaration, group.PrimaryLocation);
        }

        return namespaces.ToImmutable();
    }

    private ImmutableArray<NamedDefinition> BuildTypes()
    {
        var types = ImmutableArray.CreateBuilder<NamedDefinition>();

        foreach (var group in _groups.Values)
        {
            var built = BuildType(group);

            if (built is null)
            {
                continue;
            }

            types.Add(built);
            Declare(group.Name, built, group.PrimaryLocation);
        }

        return types.ToImmutable();
    }

    private NamedDefinition? BuildType(DefinitionGroup group) => group.Primary switch
    {
        InterfaceDefinitionSyntax => BuildInterface(group),
        DictionaryDefinitionSyntax => BuildDictionary(group),
        EnumDefinitionSyntax e => BuildEnum(group, e),
        CallbackDefinitionSyntax c => BuildCallback(group, c),
        CallbackInterfaceDefinitionSyntax c => BuildCallbackInterface(group, c),
        _ => null,
    };

    private InterfaceDefinition BuildInterface(DefinitionGroup group)
    {
        var members = ImmutableArray.CreateBuilder<MemberDefinition>();
        TypeReference? inherits = null;

        foreach (var part in group.InOrder())
        {
            var syntax = (InterfaceDefinitionSyntax)part;

            if (syntax.Inherits is not null)
            {
                inherits = NamedReference(syntax.Inherits, syntax.Location);
            }

            var attributes = syntax.IsPartial
                ? syntax.ExtendedAttributes
                : default;
            AppendMembers(members, syntax.Members, null, attributes);
        }

        // Mixin members land after everything the interface declared itself. The statements are
        // taken in file-path order for the same reason the partials are: an interface's includes
        // are spread across files — Document has five in DOM/Document.idl and a sixth in
        // XPath/XPathEvaluator.idl — and between files there is no order to preserve.
        var statements = _includes
            .Where(includes => includes.InterfaceName == group.Name)
            .OrderBy(includes => includes.Location.Document.Path, StringComparer.Ordinal);

        foreach (var includes in statements)
        {
            AppendMixinMembers(members, includes);
        }

        return new InterfaceDefinition(group.PrimaryLocation, group.Name, members.ToImmutable())
        {
            Inherits = inherits,
            PartialLocations = group.PartialLocations(),
            ExtendedAttributes = GroupExtendedAttributes(group),
        };
    }

    /// <summary>
    /// Re-converts the mixin's syntax rather than copying its built members, so each including
    /// interface owns its own objects and can record where they came from.
    /// </summary>
    private void AppendMixinMembers(ImmutableArray<MemberDefinition>.Builder members,
        IncludesDefinitionSyntax includes)
    {
        if (!_conditions.IsActive(includes.Guards))
        {
            return;
        }

        if (!_groups.TryGetValue(includes.MixinName.Text, out var group))
        {
            // Nothing in the set declares it. That is the same kind of gap as an undeclared type,
            // so it is allowed on the same terms — the difference being that its members are simply
            // absent, since a missing mixin has no Unresolved to stand in for it.
            if (_allowUnresolved)
            {
                _unresolved.Add(includes.MixinName.Text);
                Warning($"'{includes.MixinName}' is not declared, so '{includes.InterfaceName}' "
                    + "is missing the members it includes", includes.Location);
                return;
            }

            Error($"'{includes.MixinName}' is not declared", includes.Location);
            return;
        }

        if (group.Primary is not MixinDefinitionSyntax)
        {
            Error($"'{includes.MixinName}' is not a mixin", includes.Location);
            return;
        }

        var mixin = _types.Find<MixinDefinition>(includes.MixinName.Text);

        foreach (var part in group.InOrder())
        {
            AppendMembers(members, ((MixinDefinitionSyntax)part).Members, mixin);
        }
    }

    private DictionaryDefinition BuildDictionary(DefinitionGroup group)
    {
        var members = ImmutableArray.CreateBuilder<DictionaryMemberDefinition>();
        TypeReference? inherits = null;

        foreach (var part in group.InOrder())
        {
            var syntax = (DictionaryDefinitionSyntax)part;

            if (syntax.Inherits is not null)
            {
                inherits = NamedReference(syntax.Inherits, syntax.Location);
            }

            foreach (var member in syntax.Members)
            {
                if (!_conditions.IsActive(member.Guards))
                {
                    continue;
                }

                members.Add(new DictionaryMemberDefinition(member.Location, member.Name,
                    ConvertTypeUse(member.Type), member.Required, Convert(member.Default),
                    ConvertExtendedAttributes(member.ExtendedAttributes)));
            }
        }

        // A dictionary's members are ordered lexicographically by identifier, across the primary
        // definition and its partials alike, because that is the order the spec gives them: the
        // conversion visits them in it, so it is the dictionary's order and not a reading of it.
        var ordered = members.OrderBy(member => member.Name.Text, StringComparer.Ordinal);

        return new DictionaryDefinition(group.PrimaryLocation, group.Name, [.. ordered])
        {
            Inherits = inherits,
            PartialLocations = group.PartialLocations(),
            ExtendedAttributes = GroupExtendedAttributes(group),
        };
    }

    private EnumDefinition BuildEnum(DefinitionGroup group, EnumDefinitionSyntax syntax) =>
        new(group.PrimaryLocation, group.Name, [.. syntax.Values.Select(ConvertString)])
        {
            ExtendedAttributes = GroupExtendedAttributes(group),
        };

    private CallbackDefinition BuildCallback(DefinitionGroup group,
        CallbackDefinitionSyntax syntax) =>
        new(group.PrimaryLocation, group.Name, ConvertTypeUse(syntax.ReturnType),
            ConvertParameters(syntax.Arguments))
        {
            ExtendedAttributes = GroupExtendedAttributes(group),
        };

    private CallbackInterfaceDefinition BuildCallbackInterface(DefinitionGroup group,
        CallbackInterfaceDefinitionSyntax syntax)
    {
        var members = ImmutableArray.CreateBuilder<MemberDefinition>();
        AppendMembers(members, syntax.Members, null);

        return new CallbackInterfaceDefinition(group.PrimaryLocation, group.Name,
            members.ToImmutable())
        {
            ExtendedAttributes = GroupExtendedAttributes(group),
        };
    }

    // ---- members -------------------------------------------------------------------------------

    /// <summary>
    /// A member's extended attributes, plus those its partial annotated it with.
    /// </summary>
    /// <remarks>
    /// Index line 10015: putting <c>[Exposed]</c> on a partial interface "is shorthand for
    /// annotating each of its members". The member's own is kept when it names the same attribute,
    /// since the more specific one is the one that was written about it.
    /// </remarks>
    private static ImmutableArray<ExtendedAttributeSyntax> WithInherited(
        ImmutableArray<ExtendedAttributeSyntax> own,
        ImmutableArray<ExtendedAttributeSyntax> inherited)
    {
        if (inherited.IsDefaultOrEmpty)
        {
            return own;
        }

        var combined = ImmutableArray.CreateBuilder<ExtendedAttributeSyntax>();

        foreach (var attribute in inherited)
        {
            var overridden = own.Any(candidate =>
                string.Equals(candidate.Name.Text, attribute.Name.Text, StringComparison.Ordinal));

            if (!overridden)
            {
                combined.Add(attribute);
            }
        }

        combined.AddRange(own);

        return combined.ToImmutable();
    }

    // The inherited ones are the extended attributes of the partial that contains these members.
    // Web IDL makes them shorthand for annotating each member, and a member's own one wins on
    // conflict.
    private void AppendMembers(ImmutableArray<MemberDefinition>.Builder members,
        ImmutableArray<InterfaceMemberSyntax> syntax, MixinDefinition? origin,
        ImmutableArray<ExtendedAttributeSyntax> inherited = default)
    {
        foreach (var member in syntax)
        {
            if (!_conditions.IsActive(member.Guards))
            {
                continue;
            }

            var converted = ConvertMember(member, origin, inherited);

            if (converted is not null)
            {
                members.Add(converted);
            }
        }
    }

    private MemberDefinition? ConvertMember(InterfaceMemberSyntax member, MixinDefinition? origin,
        ImmutableArray<ExtendedAttributeSyntax> inherited = default)
    {
        var attributes = ConvertExtendedAttributes(
            WithInherited(member.ExtendedAttributes, inherited));

        return member switch
        {
            ConstMemberSyntax c => new ConstantDefinition(c.Location, c.Name,
                ConvertTypeUse(c.Type), Convert(c.Value)!, attributes)
            { Origin = origin },

            AttributeMemberSyntax a => new AttributeDefinition(a.Location, a.Name,
                ConvertTypeUse(a.Type), attributes, a.ReadOnly, a.Inherit, a.Static, a.Stringifier)
            { Origin = origin },

            OperationMemberSyntax o => new OperationDefinition(o.Location, o.Name,
                ConvertTypeUse(o.ReturnType), ConvertParameters(o.Arguments), attributes, o.Special,
                o.Static)
            { Origin = origin },

            ConstructorMemberSyntax c => new ConstructorDefinition(c.Location,
                ConvertParameters(c.Arguments), attributes)
            { Origin = origin },

            StringifierMemberSyntax s => new StringifierDefinition(s.Location, attributes)
            { Origin = origin },

            IterableMemberSyntax i => new IterableDefinition(i.Location, ConvertOptional(i.KeyType),
                ConvertTypeUse(i.ValueType), attributes)
            { Origin = origin },

            // The parameters of a member without a list stay undefined.
            AsyncIterableMemberSyntax { HasArgumentList: false } a => new AsyncIterableDefinition(a.Location,
                ConvertOptional(a.KeyType), ConvertTypeUse(a.ValueType), default, attributes)
            { Origin = origin },

            AsyncIterableMemberSyntax a => new AsyncIterableDefinition(a.Location,
                ConvertOptional(a.KeyType), ConvertTypeUse(a.ValueType), ConvertParameters(a.Arguments), attributes)
            { Origin = origin },

            MaplikeMemberSyntax m => new MaplikeDefinition(m.Location, ConvertTypeUse(m.KeyType),
                ConvertTypeUse(m.ValueType), attributes, m.ReadOnly)
            { Origin = origin },

            SetlikeMemberSyntax s => new SetlikeDefinition(s.Location, ConvertTypeUse(s.ValueType),
                attributes, s.ReadOnly)
            { Origin = origin },

            _ => null,
        };
    }

    private ImmutableArray<ParameterDefinition> ConvertParameters(
        ImmutableArray<ArgumentSyntax> arguments) =>
        [.. arguments.Select(argument => new ParameterDefinition(argument.Location, argument.Name,
            ConvertTypeUse(argument.Type), argument.Optional, argument.Variadic,
            Convert(argument.Default), ConvertExtendedAttributes(argument.ExtendedAttributes)))];

    // ---- types ---------------------------------------------------------------------------------

    private TypeReference? ConvertOptional(TypeUseSyntax? use) => use is null
        ? null
        : ConvertTypeUse(use);

    private TypeReference ConvertTypeUse(TypeUseSyntax use) =>
        ConvertType(use.Type, use.Location, ConvertExtendedAttributes(use.ExtendedAttributes));

    private TypeReference ConvertType(TypeSyntax type, SourceLocation location,
        ImmutableArray<ExtendedAttribute> attributes)
    {
        switch (type)
        {
            case TypeNameSyntax name:
                return ConvertNamedType(name, location, attributes);

            case PrimitiveSyntax primitive:
                return new TypeReference(location, MapPrimitive(primitive.Kind),
                    primitive.Nullable, attributes);

            case IntegerSyntax integer:
                return new TypeReference(location, MapInteger(integer), integer.Nullable,
                    attributes);

            case FloatSyntax real:
                return new TypeReference(location, MapFloat(real), real.Nullable, attributes);

            case StringSyntax text:
                return new TypeReference(location, MapString(text.Kind), text.Nullable, attributes);

            case BufferSyntax buffer:
                return new TypeReference(location, MapBuffer(buffer.Kind), buffer.Nullable,
                    attributes);

            case AnySyntax:
                return new TypeReference(location, Any.Instance, false, attributes);

            case SequenceSyntax sequence:
                return new TypeReference(location,
                    new Sequence(ConvertTypeUse(sequence.ElementType)), sequence.Nullable,
                    attributes);

            case AsyncSequenceSyntax sequence:
                return new TypeReference(location,
                    new AsyncSequence(ConvertTypeUse(sequence.ElementType)), sequence.Nullable,
                    attributes);

            case FrozenArraySyntax array:
                return new TypeReference(location,
                    new FrozenArray(ConvertTypeUse(array.ElementType)), array.Nullable, attributes);

            case ObservableArraySyntax array:
                return new TypeReference(location,
                    new ObservableArray(ConvertTypeUse(array.ElementType)), array.Nullable,
                    attributes);

            case PromiseSyntax promise:
                return new TypeReference(location,
                    new Promise(ConvertTypeUse(promise.ResultType)), false, attributes);

            case RecordSyntax record:
                return new TypeReference(location, ConvertRecord(record), record.Nullable,
                    attributes);

            case UnionSyntax union:
                return new TypeReference(location,
                    new Union(location, [.. union.MemberTypes.Select(ConvertTypeUse)]),
                    union.Nullable, attributes);

            default:
                Error("unrecognized type", location);
                return new TypeReference(location, Any.Instance, false, attributes);
        }
    }

    /// <summary>
    /// A bare identifier. A typedef is substituted here and disappears; anything else becomes a
    /// deferred lookup, since the declaration it names may not be built yet.
    /// </summary>
    private TypeReference ConvertNamedType(TypeNameSyntax name, SourceLocation location,
        ImmutableArray<ExtendedAttribute> attributes)
    {
        if (_typedefs.TryGetValue(name.Name.Text, out var target))
        {
            if (!_typedefsInProgress.Add(name.Name.Text))
            {
                Error($"typedef '{name.Name}' is defined in terms of itself", location);
                return new TypeReference(location, Any.Instance, false, attributes);
            }

            var resolved = ConvertTypeUse(target);
            _typedefsInProgress.Remove(name.Name.Text);

            // The use site's own '?' and attributes are added to whatever the typedef carried.
            var merged = ImmutableArray<ExtendedAttribute>.Empty
                .AddRange(resolved.ExtendedAttributes)
                .AddRange(attributes);

            // A typedef whose right-hand side is itself a name produces a fresh reference here, and
            // it needs registering like any other: the one built while expanding the typedef is
            // discarded, so resolving that one leaves this one bound to nothing.
            return resolved.Name is null
                ? new TypeReference(location, resolved.Target,
                    resolved.Nullable || name.Nullable, merged)
                : Deferred(new TypeReference(location, _types, resolved.Name,
                    resolved.Nullable || name.Nullable, merged));
        }

        return Deferred(new TypeReference(location, _types, name.Name, name.Nullable, attributes));
    }

    private TypeReference NamedReference(Identifier name, SourceLocation location) =>
        Deferred(new TypeReference(location, _types, name, false, []));

    /// <summary>Records a reference so the final pass can bind it once every declaration exists.
    /// </summary>
    private TypeReference Deferred(TypeReference reference)
    {
        _references.Add(reference);
        return reference;
    }

    /// <summary>
    /// The key is kept as a reference and checked in validation. Deciding here whether it is a
    /// string would mean reading its target mid-build, which for a name not yet bound — including
    /// every type an <see cref="ITypeResolver"/> supplies — reads as unresolved.
    /// </summary>
    private Record ConvertRecord(RecordSyntax record) =>
        new(ConvertType(record.KeyType, record.Location, []), ConvertTypeUse(record.ValueType));

    // ---- constants and extended attributes
    // -------------------------------------------------------

    private static IntegerConstant ConvertInteger(IntegerLiteralSyntax literal) =>
        new(literal.Location, literal.Value, literal.Base);

    private static FloatConstant ConvertFloat(FloatLiteralSyntax literal) =>
        new(literal.Location, literal.Value);

    private static StringConstant ConvertString(StringLiteralSyntax literal) =>
        new(literal.Location, literal.Value);

    private Constant? Convert(LiteralSyntax? literal) => literal switch
    {
        null => null,
        BooleanLiteralSyntax b => new BooleanConstant(b.Location, b.Value),
        IntegerLiteralSyntax i => ConvertInteger(i),
        FloatLiteralSyntax f => ConvertFloat(f),
        StringLiteralSyntax s => ConvertString(s),
        EmptySequenceLiteralSyntax e => new EmptySequenceConstant(e.Location),
        EmptyDictionaryLiteralSyntax e => new EmptyDictionaryConstant(e.Location),
        NullLiteralSyntax n => new NullConstant(n.Location),
        _ => new UndefinedConstant(literal.Location),
    };

    private ImmutableArray<ExtendedAttribute> ConvertExtendedAttributes(
        ImmutableArray<ExtendedAttributeSyntax> attributes) =>
        attributes.IsDefaultOrEmpty
            ? []
            : [.. attributes.Select(ConvertExtendedAttribute)];

    private ExtendedAttribute ConvertExtendedAttribute(ExtendedAttributeSyntax attribute) =>
        attribute switch
        {
            ExtendedAttributeArgListSyntax a => new ExtendedAttributeArgList(a.Location, a.Name,
                ConvertParameters(a.Arguments)),
            ExtendedAttributeIdentSyntax a =>
                new ExtendedAttributeIdent(a.Location, a.Name, a.Identity),
            ExtendedAttributeStringSyntax a =>
                new ExtendedAttributeString(a.Location, a.Name, ConvertString(a.Value)),
            ExtendedAttributeIntegerSyntax a =>
                new ExtendedAttributeInteger(a.Location, a.Name, ConvertInteger(a.Value)),
            ExtendedAttributeDecimalSyntax a =>
                new ExtendedAttributeDecimal(a.Location, a.Name, ConvertFloat(a.Value)),
            ExtendedAttributeWildcardSyntax a => new ExtendedAttributeWildcard(a.Location, a.Name),
            ExtendedAttributeIdentListSyntax a =>
                new ExtendedAttributeIdentList(a.Location, a.Name, a.Identities),
            ExtendedAttributeIntegerListSyntax a => new ExtendedAttributeIntegerList(a.Location,
                a.Name, [.. a.Values.Select(ConvertInteger)]),
            ExtendedAttributeNamedArgListSyntax a => new ExtendedAttributeNamedArgList(a.Location,
                a.Name, a.Identity, ConvertParameters(a.Arguments)),
            _ => new ExtendedAttributeNoArgs(attribute.Location, attribute.Name),
        };

    // ---- checking ------------------------------------------------------------------------------

    /// <summary>
    /// Binds every reference that was deferred while building, reporting the ones that fail. This
    /// is what makes a returned compilation fully resolved: nothing later has to check, and nothing
    /// later can be surprised.
    /// </summary>
    private void ResolveReferences()
    {
        foreach (var reference in _references)
        {
            if (reference.Resolve(_diagnostics, _allowUnresolved) || reference.Name is null)
            {
                continue;
            }

            _unresolved.Add(reference.Name.Text);
        }
    }

    private void Declare(Identifier name, Symbol declaration, SourceLocation location)
    {
        if (!_types.TryAdd(name.Text, declaration))
        {
            Error($"'{name}' is declared more than once", location);
        }
    }

    private IEnumerable<DefinitionGroup> Groups<T>()
        where T : DefinitionSyntax =>
        _groups.Values.Where(group => group.Primary is T);

    private void Error(string message, SourceLocation location) =>
        _diagnostics.AddError(message, location.Document, location.Start, location.End);

    private void Warning(string message, SourceLocation location) =>
        _diagnostics.AddWarning(message, location.Document, location.Start, location.End);

    // ---- type mapping
    // ----------------------------------------------------------------------------

    private static IdlType MapPrimitive(PrimitiveKind kind) => kind switch
    {
        PrimitiveKind.Boolean => Bool.Instance,
        PrimitiveKind.Byte => SignedOctet.Instance,
        PrimitiveKind.Octet => Octet.Instance,
        PrimitiveKind.BigInt => BigInt.Instance,
        PrimitiveKind.Object => ObjectRef.Instance,
        PrimitiveKind.Symbol => JavaScriptSymbol.Instance,
        _ => Undefined.Instance,
    };

    private static IdlType MapInteger(IntegerSyntax integer) => (integer.Kind, integer.Unsigned)
        switch
    {
        (IntegerKind.Short, false) => Short.Instance,
        (IntegerKind.Short, true) => UnsignedShort.Instance,
        (IntegerKind.Long, false) => Long.Instance,
        (IntegerKind.Long, true) => UnsignedLong.Instance,
        (_, false) => LongLong.Instance,
        _ => UnsignedLongLong.Instance,
    };

    private static IdlType MapFloat(FloatSyntax real) => (real.Kind, real.Unrestricted) switch
    {
        (FloatKind.Float, false) => Float32.Instance,
        (FloatKind.Float, true) => UnrestrictedFloat32.Instance,
        (_, false) => Float64.Instance,
        _ => UnrestrictedFloat64.Instance,
    };

    private static StringType MapString(StringKind kind) => kind switch
    {
        StringKind.ByteString => ByteString.Instance,
        StringKind.DomString => DomString.Instance,
        _ => UsvString.Instance,
    };

    private static IdlType MapBuffer(BufferKind kind) => kind switch
    {
        BufferKind.ArrayBuffer => ArrayBuffer.Instance,
        BufferKind.SharedArrayBuffer => SharedArrayBuffer.Instance,
        BufferKind.DataView => DataView.Instance,
        BufferKind.Int8Array => Int8Array.Instance,
        BufferKind.Int16Array => Int16Array.Instance,
        BufferKind.Int32Array => Int32Array.Instance,
        BufferKind.Uint8Array => Uint8Array.Instance,
        BufferKind.Uint16Array => Uint16Array.Instance,
        BufferKind.Uint32Array => Uint32Array.Instance,
        BufferKind.Uint8ClampedArray => Uint8ClampedArray.Instance,
        BufferKind.BigInt64Array => BigInt64Array.Instance,
        BufferKind.BigUint64Array => BigUint64Array.Instance,
        BufferKind.Float16Array => Float16Array.Instance,
        BufferKind.Float32Array => Float32Array.Instance,
        _ => Float64Array.Instance,
    };
}
