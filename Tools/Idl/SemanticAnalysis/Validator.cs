// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Idl.Diagnostics;
using HyperText.Idl.Semantics;
using HyperText.Idl.Text;

namespace HyperText.Idl.SemanticAnalysis;

/// <summary>
/// Checks the rules the spec states in prose rather than in the grammar, over a compilation the
/// analyzer has already bound.
/// </summary>
/// <remarks>
/// Separate from the analyzer because these need the finished graph: a cycle is invisible until
/// every base is resolved, a duplicate member cannot be seen until mixins have been folded in, and
/// a record's key is a name that binds only after the whole set is built.
///
/// **Not covered: union distinguishability.** The spec's algorithm at index line 3293 ends in a
/// category table of pairwise compatibility, which is a piece of work in itself rather than a
/// check that fits here.
/// </remarks>
internal sealed class Validator
{
    private readonly DiagnosticBag _diagnostics;

    public Validator(DiagnosticBag diagnostics)
    {
        _diagnostics = diagnostics;
    }

    public static bool Validate(Compilation compilation, DiagnosticBag diagnostics) =>
        new Validator(diagnostics).Validate(compilation);

    /// <summary>Whether the compilation passed. The findings are in the bag either way.</summary>
    public bool Validate(Compilation compilation)
    {
        var errorsBefore = _diagnostics.ErrorCount;

        foreach (var definition in compilation.Definitions)
        {
            switch (definition)
            {
                case InterfaceDefinition type:
                    CheckInterface(type);
                    break;

                case DictionaryDefinition dictionary:
                    CheckDictionary(dictionary);
                    break;

                case EnumDefinition enumeration:
                    CheckEnum(enumeration);
                    break;

                case CallbackInterfaceDefinition callback:
                    CheckMembers(callback.Members, callback.Name);
                    break;

                case CallbackDefinition callback:
                    CheckType(callback.ReturnType, callback.Name);
                    CheckParameters(callback.Parameters, callback.Name);
                    break;
            }
        }

        foreach (var mixin in compilation.Mixins)
        {
            CheckMembers(mixin.Members, mixin.Name);
        }

        foreach (var declaration in compilation.Namespaces)
        {
            CheckMembers(declaration.Members, declaration.Name);
        }

        return _diagnostics.ErrorCount == errorsBefore;
    }

    // ---- inheritance
    // -----------------------------------------------------------------------------

    /// <summary>
    /// A rule that needs to know what a type is has nothing to say about one that never resolved.
    /// Reporting anyway would turn a single missing name into a second, misleading complaint.
    /// </summary>
    private static bool IsUnknown(TypeReference reference) => reference.Target is Unresolved;

    private void CheckInterface(InterfaceDefinition type)
    {
        if (type.Inherits is not null && !IsUnknown(type.Inherits))
        {
            if (type.Inherits.Target is not InterfaceDefinition)
            {
                Error($"'{type.Name}' inherits from '{type.Inherits.Name}', which is not an "
                    + "interface", type.Inherits.Location);
            }
            else
            {
                CheckInterfaceCycle(type);
            }
        }

        CheckMembers(type.Members, type.Name);
    }

    /// <summary>
    /// Index line 703: "an interface A cannot inherit from itself, nor can it inherit from another
    /// interface that inherits from A".
    /// </summary>
    private void CheckInterfaceCycle(InterfaceDefinition start)
    {
        var seen = new HashSet<InterfaceDefinition> { start };
        var current = start.Inherits?.Target as InterfaceDefinition;

        while (current is not null)
        {
            if (!seen.Add(current))
            {
                Error($"'{start.Name}' has a cycle in its inheritance hierarchy", start.Location);
                return;
            }

            current = current.Inherits?.Target as InterfaceDefinition;
        }
    }

    private void CheckDictionary(DictionaryDefinition dictionary)
    {
        if (dictionary.Inherits is not null && !IsUnknown(dictionary.Inherits))
        {
            if (dictionary.Inherits.Target is not DictionaryDefinition)
            {
                Error($"'{dictionary.Name}' inherits from '{dictionary.Inherits.Name}', which is "
                    + "not a dictionary", dictionary.Inherits.Location);
            }
            else
            {
                CheckDictionaryCycle(dictionary);
            }
        }

        foreach (var member in dictionary.Members)
        {
            CheckType(member.Type, dictionary.Name);
        }

        CheckDuplicateNames(dictionary.Members.Select(m => m.Name), dictionary.Name,
            "dictionary member");
    }

    /// <summary>Index line 4621, the same rule for dictionaries.</summary>
    private void CheckDictionaryCycle(DictionaryDefinition start)
    {
        var seen = new HashSet<DictionaryDefinition> { start };
        var current = start.Inherits?.Target as DictionaryDefinition;

        while (current is not null)
        {
            if (!seen.Add(current))
            {
                Error($"'{start.Name}' has a cycle in its inheritance hierarchy", start.Location);
                return;
            }

            current = current.Inherits?.Target as DictionaryDefinition;
        }
    }

    /// <summary>Index line 5422: an enumeration's values "must not include duplicates".</summary>
    private void CheckEnum(EnumDefinition enumeration)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var value in enumeration.Values)
        {
            if (!seen.Add(value.Value))
            {
                Error($"enum '{enumeration.Name}' repeats the value \"{value.Value}\"",
                    value.Location);
            }
        }
    }

    // ---- members
    // ---------------------------------------------------------------------------------

    private void CheckMembers(ImmutableArray<MemberDefinition> members, Identifier owner)
    {
        CheckMemberNameClashes(members, owner);

        foreach (var member in members)
        {
            foreach (var reference in TypesOf(member))
            {
                CheckType(reference, owner);
            }

            switch (member)
            {
                case AttributeDefinition attribute:
                    CheckAttributeType(attribute, owner);
                    break;

                case OperationDefinition operation:
                    CheckParameters(operation.Parameters, owner);
                    break;

                case ConstructorDefinition constructor:
                    CheckParameters(constructor.Parameters, owner);
                    break;

                case ConstantDefinition constant:
                    CheckConstant(constant);
                    break;
            }
        }
    }

    /// <summary>
    /// The types a member writes itself. Argument types are left out because
    /// <see cref="CheckParameters"/> walks them alongside the rules that are about arguments.
    /// </summary>
    private static IEnumerable<TypeReference> TypesOf(MemberDefinition member)
    {
        switch (member)
        {
            case ConstantDefinition constant:
                yield return constant.Type;
                break;

            case AttributeDefinition attribute:
                yield return attribute.Type;
                break;

            case OperationDefinition operation:
                yield return operation.ReturnType;
                break;

            case IterableDefinition iterable:
                if (iterable.KeyType is not null)
                {
                    yield return iterable.KeyType;
                }

                yield return iterable.ValueType;
                break;

            case AsyncIterableDefinition iterable:
                if (iterable.KeyType is not null)
                {
                    yield return iterable.KeyType;
                }

                yield return iterable.ValueType;
                break;

            case MaplikeDefinition maplike:
                yield return maplike.KeyType;
                yield return maplike.ValueType;
                break;

            case SetlikeDefinition setlike:
                yield return setlike.ValueType;
                break;
        }
    }

    /// <summary>
    /// Two members may share a name only if both are operations, which is an overload. Anything
    /// else is a clash — and after mixin folding the two sides can come from different files, so
    /// the message says where each was written.
    /// </summary>
    private void CheckMemberNameClashes(ImmutableArray<MemberDefinition> members, Identifier owner)
    {
        foreach (var group in members.Where(m => m.Name is not null)
            .GroupBy(m => m.Name!.Text, StringComparer.Ordinal))
        {
            if (group.Count() < 2 || group.All(m => m is OperationDefinition))
            {
                continue;
            }

            var first = group.First();

            foreach (var clash in group.Skip(1))
            {
                Error($"'{owner}' already has a member named '{group.Key}'{From(first)}",
                    clash.Location);
            }
        }
    }

    private static string From(MemberDefinition member) => member.Origin is null
        ? $", declared at {member.Location}"
        : $", included from mixin '{member.Origin.Name}'";

    /// <summary>
    /// Index line 1688: an attribute's type, after resolving typedefs, must not be a sequence,
    /// async sequence, dictionary or record, nullable or not — nor a union with one of those among
    /// its flattened member types.
    /// </summary>
    private void CheckAttributeType(AttributeDefinition attribute, Identifier owner)
    {
        var forbidden = ForbiddenAttributeType(attribute.Type.Target);

        if (forbidden is null)
        {
            return;
        }

        Error($"'{owner}.{attribute.Name}' is an attribute, so its type may not be {forbidden}",
            attribute.Location);
    }

    private static string? ForbiddenAttributeType(IdlType type) => type switch
    {
        Sequence => "a sequence",
        AsyncSequence => "an async sequence",
        DictionaryDefinition => "a dictionary",
        Record => "a record",
        Union union => FlattenedMemberTypes(union)
            .Select(ForbiddenAttributeType)
            .FirstOrDefault(reason => reason is not null) is { } inner
            ? $"a union containing {inner}"
            : null,
        _ => null,
    };

    /// <summary>
    /// The spec's "flattened member types": a union's members with nested unions spliced in. The
    /// analyzer keeps nesting as written, so flattening happens where a rule needs it.
    /// </summary>
    private static IEnumerable<IdlType> FlattenedMemberTypes(Union union)
    {
        foreach (var member in union.MemberTypes)
        {
            if (member.Target is Union nested)
            {
                foreach (var inner in FlattenedMemberTypes(nested))
                {
                    yield return inner;
                }

                continue;
            }

            yield return member.Target;
        }
    }

    /// <summary>
    /// A restricted floating point type holds finite values only, so <c>Infinity</c>,
    /// <c>-Infinity</c> and <c>NaN</c> are assignable only to an <c>unrestricted</c> one.
    /// </summary>
    private void CheckConstant(ConstantDefinition constant)
    {
        if (constant.Value is not FloatConstant number || number.IsFinite)
        {
            return;
        }

        if (IsUnknown(constant.Type) || constant.Type.Target is FloatType { Restricted: false })
        {
            return;
        }

        Error($"'{constant.Name}' is {number}, which needs an unrestricted floating point type, "
            + $"not {constant.Type}", constant.Value.Location);
    }

    // ---- types
    // -----------------------------------------------------------------------------------

    /// <summary>
    /// Walks a type's structure, applying the rules that hold wherever the type is written.
    /// </summary>
    /// <remarks>
    /// It stops at a named definition, and that is what keeps it finite: a structural type is built
    /// out of its parts, so only a name can close a cycle. Following one would put us back on
    /// <c>Node.ownerDocument</c> to <c>Document.firstChild</c> and around forever.
    /// </remarks>
    private void CheckType(TypeReference reference, Identifier owner)
    {
        switch (reference.Target)
        {
            case Record record:
                CheckRecordKey(record, owner);
                CheckType(record.ValueType, owner);
                break;

            case Sequence sequence:
                CheckType(sequence.ElementType, owner);
                break;

            case AsyncSequence sequence:
                CheckType(sequence.ElementType, owner);
                break;

            case FrozenArray array:
                CheckType(array.ElementType, owner);
                break;

            case ObservableArray array:
                CheckType(array.ElementType, owner);
                break;

            case Promise promise:
                CheckType(promise.ResultType, owner);
                break;

            case Union union:
                foreach (var member in union.MemberTypes)
                {
                    CheckType(member, owner);
                }

                break;
        }
    }

    /// <summary>
    /// Index line 6301: a record's key must be <c>DOMString</c>, <c>USVString</c> or
    /// <c>ByteString</c>.
    /// </summary>
    /// <remarks>
    /// Tested by category rather than against the three singletons, so a string type an
    /// <see cref="ITypeResolver"/> supplied is accepted on the same terms. An enumeration is
    /// deliberately not one: the spec groups it with the string types for conversion, but it is not
    /// one of the three the key rule lists.
    /// </remarks>
    private void CheckRecordKey(Record record, Identifier owner)
    {
        if (IsUnknown(record.KeyType) || record.KeyType.Target is StringType)
        {
            return;
        }

        Error($"'{owner}': a record key must be DOMString, USVString or ByteString, not "
            + $"{record.KeyType}", record.KeyType.Location);
    }

    // ---- parameters
    // ------------------------------------------------------------------------------

    /// <summary>
    /// Index lines 2000, 2054 and 2067: only the final argument may be variadic, that argument must
    /// not also be declared <c>optional</c>, and it must not carry a default.
    /// </summary>
    private void CheckParameters(ImmutableArray<ParameterDefinition> parameters, Identifier owner)
    {
        if (parameters.IsDefaultOrEmpty)
        {
            return;
        }

        for (var index = 0; index < parameters.Length; index++)
        {
            var parameter = parameters[index];

            CheckType(parameter.Type, owner);

            if (!parameter.Variadic)
            {
                continue;
            }

            if (index != parameters.Length - 1)
            {
                Error($"'{owner}': only the final argument may be variadic, and '{parameter.Name}' "
                    + "is not", parameter.Location);
            }

            if (parameter.Optional)
            {
                Error($"'{owner}': a variadic argument is already optional, so '{parameter.Name}' "
                    + "may not say so", parameter.Location);
            }

            if (parameter.Default is not null)
            {
                Error($"'{owner}': a variadic argument may not have a default value, but "
                    + $"'{parameter.Name}' does", parameter.Location);
            }
        }
    }

    /// <summary>
    /// Reports each repeat against the name that repeated, which an <see cref="Identifier"/> can
    /// say for itself — the location no longer has to be threaded alongside.
    /// </summary>
    private void CheckDuplicateNames(IEnumerable<Identifier> named, Identifier owner, string what)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var name in named)
        {
            if (!seen.Add(name.Text))
            {
                Error($"'{owner}' already has a {what} named '{name}'", name.Location);
            }
        }
    }

    private void Error(string message, SourceLocation location) =>
        _diagnostics.AddError(message, location.Document, location.Start, location.End);
}
