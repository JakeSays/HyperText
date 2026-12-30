// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Diagnostics;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// One use of a type: what is referred to, whether this use is nullable, and the extended
/// attributes written at this use site.
/// </summary>
/// <remarks>
/// This is where the two-tree split earns itself. <c>long</c> and <c>long?</c> are the same
/// <see cref="IdlType"/> reached through two references, so a type can be a shared singleton while
/// the reference carries everything that varies from one use to the next.
///
/// A reference written as a bare identifier resolves on first read rather than at construction.
/// Interfaces refer to each other — <c>Node.ownerDocument</c> is a <c>Document</c> and
/// <c>Document.firstChild</c> is a <c>Node</c> — so no build order gives both a finished target.
/// Deferring the lookup confines that to this one type and leaves every declaration immutable.
/// </remarks>
internal sealed class TypeReference : LocatedSymbol
{
    private readonly TypeManager? _types;
    private IdlType? _target;

    /// <summary>The identifier this was written as, or null when the type needed no looking up —
    /// a primitive, or something structural like <c>sequence&lt;long&gt;</c>.</summary>
    public Identifier? Name { get; }

    /// <summary>
    /// What this refers to. On a compilation the analyzer returned this is always the real type,
    /// because analysis resolves every reference and returns nothing if any failed. On any other
    /// tree an unresolved reference reads as <see cref="Unresolved"/> rather than something
    /// plausible.
    /// </summary>
    public IdlType Target => _target ?? Unresolved.Instance;

    public bool Nullable { get; init; }

    public ExtendedAttributeList ExtendedAttributes { get; init; } = ExtendedAttributeList.Empty;

    /// <summary>For a target already in hand: a primitive, or a structural type just built.
    /// </summary>
    [SetsRequiredMembers]
    public TypeReference(SourceLocation location, IdlType target, bool nullable,
        ImmutableArray<ExtendedAttribute> extendedAttributes)
    {
        Location = location;
        _target = target;
        Nullable = nullable;
        ExtendedAttributes = extendedAttributes;
    }

    [SetsRequiredMembers]
    public TypeReference(SourceLocation location, IdlType target)
        : this(location, target, false, [])
    {
    }

    /// <summary>
    /// For a name whose declaration may not exist yet. The analyzer checks that every name resolves
    /// before anything reads a target, so <see cref="Resolve"/> failing means analysis was skipped
    /// or its errors ignored.
    /// </summary>
    [SetsRequiredMembers]
    public TypeReference(SourceLocation location, TypeManager types, Identifier name, bool nullable,
        ImmutableArray<ExtendedAttribute> extendedAttributes)
    {
        Location = location;
        _types = types;
        Name = name;
        Nullable = nullable;
        ExtendedAttributes = extendedAttributes;
    }

    /// <summary>
    /// Binds the target, reporting into <paramref name="diagnostics"/> if the name does not name a
    /// type. The analyzer calls this for every reference it built and refuses to hand back a
    /// compilation if any failed, so a returned one is fully resolved.
    /// </summary>
    /// <remarks>
    /// A name can be present and still fail here: a mixin and a namespace are declarations but not
    /// types, so <c>attribute SomeMixin x;</c> resolves to a declaration that cannot be a target.
    ///
    /// A name the set never declares is offered to the compilation's <see cref="ITypeResolver"/>
    /// before it is called unknown, which is how a consumer's dialect types resolve.
    /// </remarks>
    /// <param name="diagnostics">Where the failure is reported.</param>
    /// <param name="allowUnknown">
    /// Reports an undeclared name as a warning rather than an error, leaving the target reading
    /// <see cref="Unresolved"/>. A name that *is* declared but names something that is not a type
    /// stays an error regardless: that is a mistake in the IDL, not a gap in what was handed over.
    /// </param>
    public bool Resolve(DiagnosticBag diagnostics, bool allowUnknown)
    {
        if (_target is not null)
        {
            return true;
        }

        if (Name is null || _types is null)
        {
            diagnostics.AddError("type reference has no target and no name to look one up by",
                Location.Document, Location.Start, Location.End);
            return false;
        }

        _target = _types.FindType(Name.Text);

        if (_target is not null)
        {
            return true;
        }

        if (_types.Contains(Name.Text))
        {
            diagnostics.AddError($"'{Name}' is not a type", Location.Document, Location.Start,
                Location.End);
            return false;
        }

        var message = $"unknown type '{Name}'";

        if (allowUnknown)
        {
            diagnostics.AddWarning(message, Location.Document, Location.Start, Location.End);
        }
        else
        {
            diagnostics.AddError(message, Location.Document, Location.Start, Location.End);
        }

        return false;
    }

    public override string ToString() => Nullable
        ? $"{Target}?"
        : Target.ToString();
}
