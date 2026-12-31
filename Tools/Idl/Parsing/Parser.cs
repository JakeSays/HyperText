// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using HyperText.Idl.Diagnostics;
using HyperText.Idl.Syntax;
using HyperText.Idl.Text;

namespace HyperText.Idl.Parsing;

/// <summary>
/// Recursive descent over the WebIDL grammar, which the spec states is LL(1). One token of
/// lookahead, no backtracking. Pulls from the lexer as it goes.
/// </summary>
/// <remarks>
/// Parsing is per-file and resolves nothing: a type written as an identifier becomes a bare
/// <see cref="TypeNameSyntax"/>, so a document referencing types that exist nowhere still parses
/// clean. Working out what those names mean needs the whole set of documents and belongs to
/// lowering.
///
/// Conditional directives are read here rather than by a separate pass, so a region that is
/// switched off is still parsed and still has to be well formed. Each definition and member records
/// the directives it sits under; nothing is evaluated.
///
/// One document per instance.
/// </remarks>
internal sealed class Parser
{
    private static readonly FrozenDictionary<string, PrimitiveKind> Primitives =
        CreatePrimitives();

    private static readonly FrozenDictionary<string, StringKind> StringTypes =
        CreateStringTypes();

    private static readonly FrozenDictionary<string, BufferKind> BufferKinds =
        CreateBufferKinds();

    private static readonly FrozenSet<TokenKind> ArgumentNameKeywords =
        CreateArgumentNameKeywords();

    private readonly SourceDocument _document;
    private readonly DiagnosticBag _diagnostics;
    private readonly Lexer _lexer;
    private readonly List<ConditionalGuardSyntax> _guards = [];
    private readonly Stack<ConditionalFrame> _frames = new();

    private Token _current;

    /// <summary>End of the most recently consumed token, so a node's span can reach the end of the
    /// construct rather than stopping at its first token.</summary>
    private SourcePosition _lastEnd;

    public Parser(SourceDocument document, DiagnosticBag diagnostics)
    {
        _document = document;
        _diagnostics = diagnostics;
        _lexer = new Lexer(document, diagnostics);
        _current = _lexer.Next();
        _lastEnd = _current.Start;
    }

    public static DocumentSyntax Parse(SourceDocument document, DiagnosticBag diagnostics) =>
        new Parser(document, diagnostics).Parse();

    /// <summary>
    /// Parses the document. A tree always comes back, holding whatever was understood, so a caller
    /// can carry on after a bad file and report everything at once. Whether anything went wrong is
    /// the bag's business — unlike analysis, a partial syntax tree is still worth having.
    /// </summary>
    public DocumentSyntax Parse()
    {
        var start = _current;
        var definitions = ImmutableArray.CreateBuilder<DefinitionSyntax>();

        while (!Check(TokenKind.EndOfFile))
        {
            if (TryParseDirective())
            {
                continue;
            }

            var definition = ParseDefinition();

            if (definition is null)
            {
                if (!Recover())
                {
                    break;
                }

                continue;
            }

            definitions.Add(definition);
        }

        foreach (var frame in _frames)
        {
            Error("unterminated conditional directive", frame.Directive);
        }

        return new DocumentSyntax(Location(start), definitions.ToImmutable());
    }

    // ---- definitions -------------------------------------------------------------------------

    private DefinitionSyntax? ParseDefinition()
    {
        var start = _current;
        var attributes = ParseExtendedAttributeList();

        if (attributes is null)
        {
            return null;
        }

        return _current.Kind switch
        {
            TokenKind.Callback => ParseCallback(start, attributes.Value),
            TokenKind.Interface => ParseInterfaceOrMixin(start, attributes.Value, false),
            TokenKind.Partial => ParsePartial(start, attributes.Value),
            TokenKind.Dictionary => ParseDictionary(start, attributes.Value, false),
            TokenKind.Enum => ParseEnum(start, attributes.Value),
            TokenKind.Typedef => ParseTypedef(start, attributes.Value),
            TokenKind.Namespace => ParseNamespace(start, attributes.Value, false),
            TokenKind.Identifier => ParseIncludes(start, attributes.Value),
            _ => ErrorDefinition("a definition"),
        };
    }

    /// <summary>
    /// <c>CallbackRestOrInterface</c>: either <c>callback interface X { … };</c> or a callback
    /// function <c>callback X = T (args);</c>.
    /// </summary>
    private DefinitionSyntax? ParseCallback(Token start,
        ImmutableArray<ExtendedAttributeSyntax> attributes)
    {
        Advance();

        if (Match(TokenKind.Interface))
        {
            var interfaceName = ReadIdentifier();

            if (interfaceName is null || !Expect(TokenKind.OpenBrace))
            {
                return null;
            }

            var members = ParseMembers(MemberContext.CallbackInterface);

            if (members is null || !Expect(TokenKind.CloseBrace) || !Expect(TokenKind.Semicolon))
            {
                return null;
            }

            return new CallbackInterfaceDefinitionSyntax(Location(start), interfaceName,
                members.Value, attributes)
            { Guards = CurrentGuards() };
        }

        var name = ReadIdentifier();

        if (name is null || !Expect(TokenKind.Equals))
        {
            return null;
        }

        var returnType = ParseTypeUse(false);

        if (returnType is null || !Expect(TokenKind.OpenParen))
        {
            return null;
        }

        var arguments = ParseArgumentList();

        if (arguments is null || !Expect(TokenKind.CloseParen) || !Expect(TokenKind.Semicolon))
        {
            return null;
        }

        return new CallbackDefinitionSyntax(Location(start), name, returnType, arguments.Value,
            attributes)
        { Guards = CurrentGuards() };
    }

    /// <summary><c>InterfaceOrMixin</c>: <c>interface X : Base { … };</c> or
    /// <c>interface mixin X { … };</c>.</summary>
    private DefinitionSyntax? ParseInterfaceOrMixin(Token start,
        ImmutableArray<ExtendedAttributeSyntax> attributes, bool isPartial)
    {
        Advance();

        if (Match(TokenKind.Mixin))
        {
            return ParseMixinRest(start, attributes, isPartial);
        }

        var name = ReadIdentifier();

        if (name is null)
        {
            return null;
        }

        // PartialInterfaceRest carries no Inheritance.
        Identifier? inherits = null;

        if (!isPartial && Match(TokenKind.Colon))
        {
            inherits = ReadIdentifier();

            if (inherits is null)
            {
                return null;
            }
        }

        if (!Expect(TokenKind.OpenBrace))
        {
            return null;
        }

        var context = isPartial
            ? MemberContext.PartialInterface
            : MemberContext.Interface;

        var members = ParseMembers(context);

        if (members is null || !Expect(TokenKind.CloseBrace) || !Expect(TokenKind.Semicolon))
        {
            return null;
        }

        return new InterfaceDefinitionSyntax(Location(start), name, inherits, members.Value,
            attributes, isPartial)
        { Guards = CurrentGuards() };
    }

    /// <summary><c>MixinRest</c>, with <c>mixin</c> already consumed.</summary>
    private DefinitionSyntax? ParseMixinRest(Token start,
        ImmutableArray<ExtendedAttributeSyntax> attributes, bool isPartial)
    {
        var name = ReadIdentifier();

        if (name is null || !Expect(TokenKind.OpenBrace))
        {
            return null;
        }

        var members = ParseMembers(MemberContext.Mixin);

        if (members is null || !Expect(TokenKind.CloseBrace) || !Expect(TokenKind.Semicolon))
        {
            return null;
        }

        return new MixinDefinitionSyntax(Location(start), name, members.Value, attributes,
            isPartial)
        { Guards = CurrentGuards() };
    }

    private DefinitionSyntax? ParsePartial(Token start,
        ImmutableArray<ExtendedAttributeSyntax> attributes)
    {
        Advance();

        return _current.Kind switch
        {
            TokenKind.Interface => ParseInterfaceOrMixin(start, attributes, true),
            TokenKind.Dictionary => ParseDictionary(start, attributes, true),
            TokenKind.Namespace => ParseNamespace(start, attributes, true),
            _ => ErrorDefinition("'interface', 'dictionary' or 'namespace' after 'partial'"),
        };
    }

    private DefinitionSyntax? ParseDictionary(Token start,
        ImmutableArray<ExtendedAttributeSyntax> attributes, bool isPartial)
    {
        Advance();

        var name = ReadIdentifier();

        if (name is null)
        {
            return null;
        }

        // PartialDictionary carries no Inheritance.
        Identifier? inherits = null;

        if (!isPartial && Match(TokenKind.Colon))
        {
            inherits = ReadIdentifier();

            if (inherits is null)
            {
                return null;
            }
        }

        if (!Expect(TokenKind.OpenBrace))
        {
            return null;
        }

        var members = ParseDictionaryMembers();

        if (members is null || !Expect(TokenKind.CloseBrace) || !Expect(TokenKind.Semicolon))
        {
            return null;
        }

        return new DictionaryDefinitionSyntax(Location(start), name, inherits, members.Value,
            attributes, isPartial)
        { Guards = CurrentGuards() };
    }

    private DefinitionSyntax? ParseNamespace(Token start,
        ImmutableArray<ExtendedAttributeSyntax> attributes, bool isPartial)
    {
        Advance();

        var name = ReadIdentifier();

        if (name is null || !Expect(TokenKind.OpenBrace))
        {
            return null;
        }

        var members = ParseMembers(MemberContext.Namespace);

        if (members is null || !Expect(TokenKind.CloseBrace) || !Expect(TokenKind.Semicolon))
        {
            return null;
        }

        return new NamespaceDefinitionSyntax(Location(start), name, members.Value, attributes,
            isPartial)
        { Guards = CurrentGuards() };
    }

    /// <summary><c>Enum</c>. <c>EnumValueListComma</c> permits a trailing comma.</summary>
    private DefinitionSyntax? ParseEnum(Token start,
        ImmutableArray<ExtendedAttributeSyntax> attributes)
    {
        Advance();

        var name = ReadIdentifier();

        if (name is null || !Expect(TokenKind.OpenBrace))
        {
            return null;
        }

        var values = ImmutableArray.CreateBuilder<StringLiteralSyntax>();

        while (Check(TokenKind.StringLiteral))
        {
            var token = Advance();
            values.Add(new StringLiteralSyntax(Location(token), Unquote(token)));

            if (!Match(TokenKind.Comma))
            {
                break;
            }
        }

        if (!Expect(TokenKind.CloseBrace) || !Expect(TokenKind.Semicolon))
        {
            return null;
        }

        return new EnumDefinitionSyntax(Location(start), name, values.ToImmutable(), attributes)
        { Guards = CurrentGuards() };
    }

    private DefinitionSyntax? ParseTypedef(Token start,
        ImmutableArray<ExtendedAttributeSyntax> attributes)
    {
        Advance();

        var type = ParseTypeUse(true);

        if (type is null)
        {
            return null;
        }

        var name = ReadIdentifier();

        if (name is null || !Expect(TokenKind.Semicolon))
        {
            return null;
        }

        return new TypedefDefinitionSyntax(Location(start), name, type, attributes)
        { Guards = CurrentGuards() };
    }

    private DefinitionSyntax? ParseIncludes(Token start,
        ImmutableArray<ExtendedAttributeSyntax> attributes)
    {
        var interfaceName = ReadIdentifier();

        if (interfaceName is null || !Expect(TokenKind.Includes))
        {
            return null;
        }

        var mixinName = ReadIdentifier();

        if (mixinName is null || !Expect(TokenKind.Semicolon))
        {
            return null;
        }

        return new IncludesDefinitionSyntax(Location(start), interfaceName, mixinName, attributes)
        { Guards = CurrentGuards() };
    }

    // ---- members -----------------------------------------------------------------------------

    private ImmutableArray<InterfaceMemberSyntax>? ParseMembers(MemberContext context)
    {
        var members = ImmutableArray.CreateBuilder<InterfaceMemberSyntax>();

        while (!Check(TokenKind.CloseBrace) && !Check(TokenKind.EndOfFile))
        {
            if (TryParseDirective())
            {
                continue;
            }

            var member = ParseMember(context);

            if (member is null)
            {
                return null;
            }

            members.Add(member);
        }

        return members.ToImmutable();
    }

    private InterfaceMemberSyntax? ParseMember(MemberContext context)
    {
        var start = _current;
        var attributes = ParseExtendedAttributeList();

        if (attributes is null)
        {
            return null;
        }

        switch (_current.Kind)
        {
            case TokenKind.Const:
                return ParseConst(start, attributes.Value);

            case TokenKind.Constructor:
                if (!Allow(context, MemberContext.Interface, "a constructor"))
                {
                    return null;
                }

                return ParseConstructor(start, attributes.Value);

            case TokenKind.Stringifier:
                return ParseStringifier(start, attributes.Value, context);

            case TokenKind.Static:
                if (!Deny(context, MemberContext.Mixin, MemberContext.CallbackInterface,
                    MemberContext.Namespace, "a static member"))
                {
                    return null;
                }

                Advance();

                if (Match(TokenKind.ReadOnly))
                {
                    return ParseAttributeRest(start, attributes.Value, true, false, true, context);
                }

                if (Check(TokenKind.Attribute))
                {
                    return ParseAttributeRest(start, attributes.Value, false, false, true, context);
                }

                return ParseOperation(start, attributes.Value, SpecialOperation.None, true);

            case TokenKind.ReadOnly:
                Advance();

                if (Check(TokenKind.Maplike))
                {
                    return ParseMaplike(start, attributes.Value, true, context);
                }

                if (Check(TokenKind.Setlike))
                {
                    return ParseSetlike(start, attributes.Value, true, context);
                }

                return ParseAttributeRest(start, attributes.Value, true, false, false, context);

            case TokenKind.Inherit:
                if (!Deny(context, MemberContext.Mixin, MemberContext.CallbackInterface,
                    MemberContext.Namespace, "an inherit attribute"))
                {
                    return null;
                }

                Advance();
                return ParseAttributeRest(start, attributes.Value, false, true, false, context);

            case TokenKind.Attribute:
                return ParseAttributeRest(start, attributes.Value, false, false, false, context);

            case TokenKind.Iterable:
                if (!Allow(context, MemberContext.Interface, MemberContext.PartialInterface,
                    "an iterable declaration"))
                {
                    return null;
                }

                return ParseIterable(start, attributes.Value);

            case TokenKind.AsyncIterable:
                if (!Allow(context, MemberContext.Interface, MemberContext.PartialInterface,
                    "an async_iterable declaration"))
                {
                    return null;
                }

                return ParseAsyncIterable(start, attributes.Value);

            case TokenKind.Maplike:
                return ParseMaplike(start, attributes.Value, false, context);

            case TokenKind.Setlike:
                return ParseSetlike(start, attributes.Value, false, context);

            case TokenKind.Getter:
            case TokenKind.Setter:
            case TokenKind.Deleter:
                if (!Allow(context, MemberContext.Interface, MemberContext.PartialInterface,
                    "a special operation"))
                {
                    return null;
                }

                var special = _current.Kind switch
                {
                    TokenKind.Getter => SpecialOperation.Getter,
                    TokenKind.Setter => SpecialOperation.Setter,
                    _ => SpecialOperation.Deleter,
                };

                Advance();
                return ParseOperation(start, attributes.Value, special, false);

            default:
                return ParseOperation(start, attributes.Value, SpecialOperation.None, false);
        }
    }

    private InterfaceMemberSyntax? ParseConst(Token start,
        ImmutableArray<ExtendedAttributeSyntax> attributes)
    {
        Advance();

        // ConstType is a primitive or an identifier: no '?', no extended attributes.
        var typeStart = _current;
        var type = ParseDistinguishableType();

        if (type is null)
        {
            return null;
        }

        var typeUse = new TypeUseSyntax(Location(typeStart), type);
        var name = ReadIdentifier();

        if (name is null || !Expect(TokenKind.Equals))
        {
            return null;
        }

        var value = ParseConstValue();

        if (value is null || !Expect(TokenKind.Semicolon))
        {
            return null;
        }

        return new ConstMemberSyntax(Location(start), typeUse, name, value, attributes)
        { Guards = CurrentGuards() };
    }

    private InterfaceMemberSyntax? ParseConstructor(Token start,
        ImmutableArray<ExtendedAttributeSyntax> attributes)
    {
        Advance();

        if (!Expect(TokenKind.OpenParen))
        {
            return null;
        }

        var arguments = ParseArgumentList();

        if (arguments is null || !Expect(TokenKind.CloseParen) || !Expect(TokenKind.Semicolon))
        {
            return null;
        }

        return new ConstructorMemberSyntax(Location(start), arguments.Value, attributes)
        { Guards = CurrentGuards() };
    }

    /// <summary>
    /// <c>StringifierRest</c>, which is either a bare <c>;</c> or an attribute. The grammar has no
    /// stringifier operation.
    /// </summary>
    private InterfaceMemberSyntax? ParseStringifier(Token start,
        ImmutableArray<ExtendedAttributeSyntax> attributes, MemberContext context)
    {
        if (!Deny(context, MemberContext.CallbackInterface, MemberContext.Namespace,
            "a stringifier"))
        {
            return null;
        }

        Advance();

        if (Match(TokenKind.Semicolon))
        {
            return new StringifierMemberSyntax(Location(start), attributes)
            { Guards = CurrentGuards() };
        }

        var readOnly = Match(TokenKind.ReadOnly);
        return ParseAttributeRest(start, attributes, readOnly, false, false, context, true);
    }

    /// <summary><c>AttributeRest</c>, with any modifiers already consumed.</summary>
    private InterfaceMemberSyntax? ParseAttributeRest(Token start,
        ImmutableArray<ExtendedAttributeSyntax> attributes, bool readOnly, bool inherit,
        bool isStatic, MemberContext context, bool stringifier = false)
    {
        if (!Expect(TokenKind.Attribute))
        {
            return null;
        }

        if (context == MemberContext.Namespace && !readOnly)
        {
            Error("a namespace attribute must be readonly", start);
            return null;
        }

        if (context == MemberContext.CallbackInterface)
        {
            Error("a callback interface may not declare an attribute", start);
            return null;
        }

        var type = ParseTypeUse(true);

        if (type is null)
        {
            return null;
        }

        var name = ReadAttributeName();

        if (name is null || !Expect(TokenKind.Semicolon))
        {
            return null;
        }

        return new AttributeMemberSyntax(Location(start), type, name, attributes, readOnly, inherit,
            isStatic, stringifier)
        { Guards = CurrentGuards() };
    }

    /// <summary><c>RegularOperation</c> and the tail of <c>SpecialOperation</c>.</summary>
    private InterfaceMemberSyntax? ParseOperation(Token start,
        ImmutableArray<ExtendedAttributeSyntax> attributes, SpecialOperation special, bool isStatic)
    {
        var returnType = ParseTypeUse(false);

        if (returnType is null)
        {
            return null;
        }

        // OptionalOperationName: a special operation may be anonymous.
        Identifier? name = null;

        if (!Check(TokenKind.OpenParen))
        {
            name = ReadOperationName();

            if (name is null)
            {
                return null;
            }
        }

        if (!Expect(TokenKind.OpenParen))
        {
            return null;
        }

        var arguments = ParseArgumentList();

        if (arguments is null || !Expect(TokenKind.CloseParen) || !Expect(TokenKind.Semicolon))
        {
            return null;
        }

        return new OperationMemberSyntax(Location(start), returnType, name, arguments.Value,
            attributes, special, isStatic)
        { Guards = CurrentGuards() };
    }

    private InterfaceMemberSyntax? ParseIterable(Token start,
        ImmutableArray<ExtendedAttributeSyntax> attributes)
    {
        Advance();

        if (!Expect(TokenKind.LessThan))
        {
            return null;
        }

        var first = ParseTypeUse(true);

        if (first is null)
        {
            return null;
        }

        TypeUseSyntax? second = null;

        if (Match(TokenKind.Comma))
        {
            second = ParseTypeUse(true);

            if (second is null)
            {
                return null;
            }
        }

        if (!Expect(TokenKind.GreaterThan) || !Expect(TokenKind.Semicolon))
        {
            return null;
        }

        var (key, value) = SplitIterableTypes(first, second);
        return new IterableMemberSyntax(Location(start), key, value, attributes)
        { Guards = CurrentGuards() };
    }

    private InterfaceMemberSyntax? ParseAsyncIterable(Token start,
        ImmutableArray<ExtendedAttributeSyntax> attributes)
    {
        Advance();

        if (!Expect(TokenKind.LessThan))
        {
            return null;
        }

        var first = ParseTypeUse(true);

        if (first is null)
        {
            return null;
        }

        TypeUseSyntax? second = null;

        if (Match(TokenKind.Comma))
        {
            second = ParseTypeUse(true);

            if (second is null)
            {
                return null;
            }
        }

        if (!Expect(TokenKind.GreaterThan))
        {
            return null;
        }

        // OptionalArgumentList: an absent list and an empty one are different.
        var arguments = default(ImmutableArray<ArgumentSyntax>);

        if (Match(TokenKind.OpenParen))
        {
            var parsed = ParseArgumentList();

            if (parsed is null || !Expect(TokenKind.CloseParen))
            {
                return null;
            }

            arguments = parsed.Value;
        }

        if (!Expect(TokenKind.Semicolon))
        {
            return null;
        }

        var (key, value) = SplitIterableTypes(first, second);
        return new AsyncIterableMemberSyntax(Location(start), key, value, arguments, attributes)
        { Guards = CurrentGuards() };
    }

    /// <summary>
    /// Written with one type it is a value iterator; with two the first is the key. The choice
    /// follows from the arity alone, which is why collapsing <c>OptionalType</c> costs nothing.
    /// </summary>
    private static (TypeUseSyntax? Key, TypeUseSyntax Value) SplitIterableTypes(TypeUseSyntax first,
        TypeUseSyntax? second) =>
        second is null
            ? (null, first)
            : (first, second);

    private InterfaceMemberSyntax? ParseMaplike(Token start,
        ImmutableArray<ExtendedAttributeSyntax> attributes, bool readOnly, MemberContext context)
    {
        if (!Allow(context, MemberContext.Interface, MemberContext.PartialInterface,
            "a maplike declaration"))
        {
            return null;
        }

        Advance();

        if (!Expect(TokenKind.LessThan))
        {
            return null;
        }

        var key = ParseTypeUse(true);

        if (key is null || !Expect(TokenKind.Comma))
        {
            return null;
        }

        var value = ParseTypeUse(true);

        if (value is null || !Expect(TokenKind.GreaterThan) || !Expect(TokenKind.Semicolon))
        {
            return null;
        }

        return new MaplikeMemberSyntax(Location(start), key, value, attributes, readOnly)
        { Guards = CurrentGuards() };
    }

    private InterfaceMemberSyntax? ParseSetlike(Token start,
        ImmutableArray<ExtendedAttributeSyntax> attributes, bool readOnly, MemberContext context)
    {
        if (!Allow(context, MemberContext.Interface, MemberContext.PartialInterface,
            "a setlike declaration"))
        {
            return null;
        }

        Advance();

        if (!Expect(TokenKind.LessThan))
        {
            return null;
        }

        var value = ParseTypeUse(true);

        if (value is null || !Expect(TokenKind.GreaterThan) || !Expect(TokenKind.Semicolon))
        {
            return null;
        }

        return new SetlikeMemberSyntax(Location(start), value, attributes, readOnly)
        { Guards = CurrentGuards() };
    }

    private ImmutableArray<DictionaryMemberSyntax>? ParseDictionaryMembers()
    {
        var members = ImmutableArray.CreateBuilder<DictionaryMemberSyntax>();

        while (!Check(TokenKind.CloseBrace) && !Check(TokenKind.EndOfFile))
        {
            if (TryParseDirective())
            {
                continue;
            }

            var member = ParseDictionaryMember();

            if (member is null)
            {
                return null;
            }

            members.Add(member);
        }

        return members.ToImmutable();
    }

    private DictionaryMemberSyntax? ParseDictionaryMember()
    {
        var start = _current;
        var attributes = ParseExtendedAttributeList();

        if (attributes is null)
        {
            return null;
        }

        var required = Match(TokenKind.Required);
        var type = ParseTypeUse(required);

        if (type is null)
        {
            return null;
        }

        var name = ReadIdentifier();

        if (name is null)
        {
            return null;
        }

        // Only the non-required form takes a default.
        LiteralSyntax? defaultValue = null;

        if (Match(TokenKind.Equals))
        {
            if (required)
            {
                Error("a required dictionary member may not have a default value", start);
                return null;
            }

            defaultValue = ParseDefaultValue();

            if (defaultValue is null)
            {
                return null;
            }
        }

        if (!Expect(TokenKind.Semicolon))
        {
            return null;
        }

        return new DictionaryMemberSyntax(Location(start), type, name, attributes.Value, required,
            defaultValue)
        { Guards = CurrentGuards() };
    }

    // ---- arguments ---------------------------------------------------------------------------

    private ImmutableArray<ArgumentSyntax>? ParseArgumentList()
    {
        var arguments = ImmutableArray.CreateBuilder<ArgumentSyntax>();

        if (Check(TokenKind.CloseParen))
        {
            return arguments.ToImmutable();
        }

        while (true)
        {
            var argument = ParseArgument();

            if (argument is null)
            {
                return null;
            }

            arguments.Add(argument);

            if (!Match(TokenKind.Comma))
            {
                return arguments.ToImmutable();
            }
        }
    }

    private ArgumentSyntax? ParseArgument()
    {
        var start = _current;
        var attributes = ParseExtendedAttributeList();

        if (attributes is null)
        {
            return null;
        }

        var optional = Match(TokenKind.Optional);
        var type = ParseTypeUse(optional);

        if (type is null)
        {
            return null;
        }

        // Only the positional form may be variadic.
        var variadic = !optional && Match(TokenKind.Ellipsis);
        var name = ReadArgumentName();

        if (name is null)
        {
            return null;
        }

        LiteralSyntax? defaultValue = null;

        if (Match(TokenKind.Equals))
        {
            if (!optional)
            {
                Error("only an optional argument may have a default value", start);
                return null;
            }

            defaultValue = ParseDefaultValue();

            if (defaultValue is null)
            {
                return null;
            }
        }

        return new ArgumentSyntax(Location(start), type, name, attributes.Value, optional, variadic,
            defaultValue);
    }

    // ---- types -------------------------------------------------------------------------------

    /// <summary>
    /// <c>TypeWithExtendedAttributes</c> when <paramref name="allowAttributes"/>, otherwise the
    /// bare <c>Type</c> the grammar uses for a return type, a promise result and a variadic
    /// argument. Either way the node is a <see cref="TypeUseSyntax"/>.
    /// </summary>
    private TypeUseSyntax? ParseTypeUse(bool allowAttributes)
    {
        var start = _current;
        var attributes = ImmutableArray<ExtendedAttributeSyntax>.Empty;

        if (allowAttributes)
        {
            var parsed = ParseExtendedAttributeList();

            if (parsed is null)
            {
                return null;
            }

            attributes = parsed.Value;
        }
        else if (Check(TokenKind.OpenBracket))
        {
            Error("extended attributes are not allowed on this type");
            return null;
        }

        var type = ParseType();

        if (type is null)
        {
            return null;
        }

        return new TypeUseSyntax(Location(start), type, attributes);
    }

    private TypeSyntax? ParseType()
    {
        var start = _current;

        if (Check(TokenKind.OpenParen))
        {
            var union = ParseUnionType();

            if (union is null)
            {
                return null;
            }

            return new UnionSyntax(Location(start), union.Value, Match(TokenKind.QuestionMark));
        }

        if (MatchWord("any"))
        {
            return new AnySyntax(Location(start));
        }

        if (CheckWord("Promise"))
        {
            return ParsePromise();
        }

        return ParseDistinguishableType();
    }

    /// <summary><c>PromiseType</c>. The result is a bare <c>Type</c> and the whole thing takes no
    /// <c>?</c>.</summary>
    private TypeSyntax? ParsePromise()
    {
        var start = Advance();

        if (!Expect(TokenKind.LessThan))
        {
            return null;
        }

        var result = ParseTypeUse(false);

        if (result is null || !Expect(TokenKind.GreaterThan))
        {
            return null;
        }

        return new PromiseSyntax(Location(start), result);
    }

    private ImmutableArray<TypeUseSyntax>? ParseUnionType()
    {
        Advance();

        var members = ImmutableArray.CreateBuilder<TypeUseSyntax>();

        while (true)
        {
            var member = ParseUnionMemberType();

            if (member is null)
            {
                return null;
            }

            members.Add(member);

            if (!Match(TokenKind.Or))
            {
                break;
            }
        }

        if (!Expect(TokenKind.CloseParen))
        {
            return null;
        }

        if (members.Count < 2)
        {
            Error("a union needs at least two member types");
            return null;
        }

        return members.ToImmutable();
    }

    /// <summary>
    /// <c>UnionMemberType</c>: an attributed distinguishable type, or a nested union, which takes
    /// no attributes. Both arrive as a <see cref="TypeUseSyntax"/>.
    /// </summary>
    private TypeUseSyntax? ParseUnionMemberType()
    {
        var start = _current;

        if (Check(TokenKind.OpenParen))
        {
            var nested = ParseUnionType();

            if (nested is null)
            {
                return null;
            }

            var union = new UnionSyntax(Location(start), nested.Value,
                Match(TokenKind.QuestionMark));
            return new TypeUseSyntax(Location(start), union);
        }

        var attributes = ParseExtendedAttributeList();

        if (attributes is null)
        {
            return null;
        }

        var type = ParseDistinguishableType();

        if (type is null)
        {
            return null;
        }

        return new TypeUseSyntax(Location(start), type, attributes.Value);
    }

    /// <summary>
    /// Every type in the grammar that is not a union, <c>any</c> or a promise.
    /// </summary>
    /// <remarks>
    /// This is the only place a built-in type name is recognized, and it recognizes them the way it
    /// recognizes a user-declared one: by the text of an identifier that turned up where the
    /// grammar wants a type. Nothing earlier gets to decide that <c>DOMString</c> or
    /// <c>ArrayBuffer</c> is special, which is what leaves both of them usable as an argument name,
    /// an attribute name or an operation name — positions where they were only ever identifiers.
    ///
    /// A leading underscore has not been stripped yet, so <c>_sequence</c> misses every case below
    /// and reaches <see cref="ReadName"/>, which is the escape hatch doing its job: it names a user
    /// type called <c>sequence</c>.
    /// </remarks>
    private TypeSyntax? ParseDistinguishableType()
    {
        var start = _current;

        if (!Check(TokenKind.Identifier))
        {
            Error($"expected a type, found {Describe(_current)}");
            return null;
        }

        // One allocation per type buys a plain switch over the spelling, which is what recognizing
        // a type name is. The three tables below carry the rest, each keyed to the enum its syntax
        // node already holds rather than to a vocabulary invented here.
        var word = _current.Text.ToString();

        switch (word)
        {
            case "unsigned":
            case "short":
            case "long":
                return ParseIntegerType(start);

            case "unrestricted":
            case "float":
            case "double":
                return ParseFloatType(start);

            case "sequence":
            case "async_sequence":
            case "FrozenArray":
            case "ObservableArray":
                return ParseParameterizedType(start);

            case "record":
                return ParseRecordType(start);
        }

        if (Primitives.TryGetValue(word, out var primitive))
        {
            return ParsePrimitive(start, primitive);
        }

        if (StringTypes.TryGetValue(word, out var stringType))
        {
            Advance();
            return new StringSyntax(Location(start), stringType, Match(TokenKind.QuestionMark));
        }

        if (BufferKinds.TryGetValue(word, out var buffer))
        {
            Advance();
            return new BufferSyntax(Location(start), buffer, Match(TokenKind.QuestionMark));
        }

        var name = ReadName();

        return new TypeNameSyntax(Location(start), name, Match(TokenKind.QuestionMark));
    }

    private TypeSyntax ParsePrimitive(Token start, PrimitiveKind kind)
    {
        Advance();
        return new PrimitiveSyntax(Location(start), kind, Match(TokenKind.QuestionMark));
    }

    /// <summary><c>UnsignedIntegerType</c>, including <c>"long" OptionalLong</c>.</summary>
    private TypeSyntax? ParseIntegerType(Token start)
    {
        var unsigned = MatchWord("unsigned");

        if (MatchWord("short"))
        {
            return new IntegerSyntax(Location(start), IntegerKind.Short, unsigned,
                Match(TokenKind.QuestionMark));
        }

        if (!ExpectWord("long"))
        {
            return null;
        }

        var kind = MatchWord("long")
            ? IntegerKind.LongLong
            : IntegerKind.Long;

        return new IntegerSyntax(Location(start), kind, unsigned, Match(TokenKind.QuestionMark));
    }

    private TypeSyntax? ParseFloatType(Token start)
    {
        var unrestricted = MatchWord("unrestricted");

        if (MatchWord("float"))
        {
            return new FloatSyntax(Location(start), FloatKind.Float, unrestricted,
                Match(TokenKind.QuestionMark));
        }

        if (!ExpectWord("double"))
        {
            return null;
        }

        return new FloatSyntax(Location(start), FloatKind.Double, unrestricted,
            Match(TokenKind.QuestionMark));
    }

    /// <summary>
    /// <c>sequence</c>, <c>async_sequence</c>, <c>FrozenArray</c> and <c>ObservableArray</c>, which
    /// differ only in the node they produce. <paramref name="start"/> is the word itself, so the
    /// spelling is still to hand once the element type has been read.
    /// </summary>
    private TypeSyntax? ParseParameterizedType(Token start)
    {
        Advance();

        if (!Expect(TokenKind.LessThan))
        {
            return null;
        }

        var element = ParseTypeUse(true);

        if (element is null || !Expect(TokenKind.GreaterThan))
        {
            return null;
        }

        var nullable = Match(TokenKind.QuestionMark);
        var location = Location(start);

        if (start.Text.SequenceEqual("sequence"))
        {
            return new SequenceSyntax(location, element, nullable);
        }

        if (start.Text.SequenceEqual("async_sequence"))
        {
            return new AsyncSequenceSyntax(location, element, nullable);
        }

        if (start.Text.SequenceEqual("FrozenArray"))
        {
            return new FrozenArraySyntax(location, element, nullable);
        }

        return new ObservableArraySyntax(location, element, nullable);
    }

    /// <summary>
    /// <c>RecordType</c>. The grammar spells the key as a bare <c>StringType</c>, but the spec also
    /// states the rule in prose, so it is left to validation — see <see cref="RecordSyntax"/>.
    /// </summary>
    private TypeSyntax? ParseRecordType(Token start)
    {
        Advance();

        if (!Expect(TokenKind.LessThan))
        {
            return null;
        }

        var key = ParseDistinguishableType();

        if (key is null || !Expect(TokenKind.Comma))
        {
            return null;
        }

        var value = ParseTypeUse(true);

        if (value is null || !Expect(TokenKind.GreaterThan))
        {
            return null;
        }

        return new RecordSyntax(Location(start), key, value, Match(TokenKind.QuestionMark));
    }

    // ---- extended attributes -----------------------------------------------------------------

    private ImmutableArray<ExtendedAttributeSyntax>? ParseExtendedAttributeList()
    {
        if (!Match(TokenKind.OpenBracket))
        {
            return ImmutableArray<ExtendedAttributeSyntax>.Empty;
        }

        var attributes = ImmutableArray.CreateBuilder<ExtendedAttributeSyntax>();

        while (true)
        {
            var attribute = ParseExtendedAttribute();

            if (attribute is null)
            {
                return null;
            }

            attributes.Add(attribute);

            if (!Match(TokenKind.Comma))
            {
                break;
            }
        }

        if (!Expect(TokenKind.CloseBracket))
        {
            return null;
        }

        return attributes.ToImmutable();
    }

    /// <summary>
    /// One of the ten named forms. The grammar's own <c>ExtendedAttribute</c> production accepts
    /// any balanced run of tokens; the ten are what the spec asks implementations to accept, so
    /// anything else is reported rather than carried forward as token soup.
    /// </summary>
    private ExtendedAttributeSyntax? ParseExtendedAttribute()
    {
        var start = _current;
        var name = ReadIdentifier();

        if (name is null)
        {
            return null;
        }

        if (Match(TokenKind.OpenParen))
        {
            var arguments = ParseArgumentList();

            if (arguments is null || !Expect(TokenKind.CloseParen))
            {
                return null;
            }

            return new ExtendedAttributeArgListSyntax(Location(start), name, arguments.Value);
        }

        if (!Match(TokenKind.Equals))
        {
            return new ExtendedAttributeNoArgsSyntax(Location(start), name);
        }

        if (Match(TokenKind.Asterisk))
        {
            return new ExtendedAttributeWildcardSyntax(Location(start), name);
        }

        if (Match(TokenKind.OpenParen))
        {
            return ParseExtendedAttributeParenthesizedList(start, name);
        }

        switch (_current.Kind)
        {
            case TokenKind.StringLiteral:
                return new ExtendedAttributeStringSyntax(Location(start), name,
                    ParseStringLiteral());

            case TokenKind.IntegerLiteral:
                {
                    var literal = ParseIntegerLiteral();

                    if (literal is null)
                    {
                        return null;
                    }

                    return new ExtendedAttributeIntegerSyntax(Location(start), name, literal);
                }

            case TokenKind.DecimalLiteral:
                {
                    var literal = ParseDecimalLiteral();

                    if (literal is null)
                    {
                        return null;
                    }

                    return new ExtendedAttributeDecimalSyntax(Location(start), name, literal);
                }
        }

        var identity = ReadExtendedAttributeValue();

        if (identity is null)
        {
            return null;
        }

        if (!Match(TokenKind.OpenParen))
        {
            return new ExtendedAttributeIdentSyntax(Location(start), name, identity);
        }

        var namedArguments = ParseArgumentList();

        if (namedArguments is null || !Expect(TokenKind.CloseParen))
        {
            return null;
        }

        return new ExtendedAttributeNamedArgListSyntax(Location(start), name, identity,
            namedArguments.Value);
    }

    /// <summary><c>ExtendedAttributeIdentList</c> or <c>ExtendedAttributeIntegerList</c>,
    /// distinguished by the first element.</summary>
    private ExtendedAttributeSyntax? ParseExtendedAttributeParenthesizedList(Token start,
        Identifier name)
    {
        if (Check(TokenKind.IntegerLiteral))
        {
            var values = ImmutableArray.CreateBuilder<IntegerLiteralSyntax>();

            while (true)
            {
                if (!Check(TokenKind.IntegerLiteral))
                {
                    Error($"expected an integer, found {Describe(_current)}");
                    return null;
                }

                var literal = ParseIntegerLiteral();

                if (literal is null)
                {
                    return null;
                }

                values.Add(literal);

                if (!Match(TokenKind.Comma))
                {
                    break;
                }
            }

            if (!Expect(TokenKind.CloseParen))
            {
                return null;
            }

            return new ExtendedAttributeIntegerListSyntax(Location(start), name,
                values.ToImmutable());
        }

        var identities = ImmutableArray.CreateBuilder<Identifier>();

        while (true)
        {
            var identity = ReadExtendedAttributeValue();

            if (identity is null)
            {
                return null;
            }

            identities.Add(identity);

            if (!Match(TokenKind.Comma))
            {
                break;
            }
        }

        if (!Expect(TokenKind.CloseParen))
        {
            return null;
        }

        return new ExtendedAttributeIdentListSyntax(Location(start), name, identities.ToImmutable());
    }

    // ---- literals ----------------------------------------------------------------------------

    private LiteralSyntax? ParseDefaultValue()
    {
        var start = _current;

        if (Match(TokenKind.OpenBracket))
        {
            if (!Expect(TokenKind.CloseBracket))
            {
                return null;
            }

            return new EmptySequenceLiteralSyntax(Location(start));
        }

        if (Match(TokenKind.OpenBrace))
        {
            if (!Expect(TokenKind.CloseBrace))
            {
                return null;
            }

            return new EmptyDictionaryLiteralSyntax(Location(start));
        }

        if (Match(TokenKind.Null))
        {
            return new NullLiteralSyntax(Location(start));
        }

        // The grammar spells this one both as a type and as a default value, so it is a type name
        // here as much as anywhere else and reaches the parser as an identifier.
        if (MatchWord("undefined"))
        {
            return new UndefinedLiteralSyntax(Location(start));
        }

        if (Check(TokenKind.StringLiteral))
        {
            return new StringLiteralSyntax(Location(start), Unquote(Advance()));
        }

        return ParseConstValue();
    }

    /// <summary><c>ConstValue</c>: a boolean, a float literal or an integer.</summary>
    private LiteralSyntax? ParseConstValue()
    {
        var start = _current;

        if (Match(TokenKind.True))
        {
            return new BooleanLiteralSyntax(Location(start), true);
        }

        if (Match(TokenKind.False))
        {
            return new BooleanLiteralSyntax(Location(start), false);
        }

        if (Match(TokenKind.Infinity))
        {
            return new FloatLiteralSyntax(Location(start), double.PositiveInfinity);
        }

        if (Match(TokenKind.NegativeInfinity))
        {
            return new FloatLiteralSyntax(Location(start), double.NegativeInfinity);
        }

        if (Match(TokenKind.Nan))
        {
            return new FloatLiteralSyntax(Location(start), double.NaN);
        }

        if (Check(TokenKind.DecimalLiteral))
        {
            var token = Advance();

            if (!TryConvertDecimal(token, out var value))
            {
                return null;
            }

            return new FloatLiteralSyntax(Location(start), value);
        }

        if (Check(TokenKind.IntegerLiteral))
        {
            var token = Advance();

            if (!TryConvertInteger(token, out var value, out var numberBase))
            {
                return null;
            }

            return new IntegerLiteralSyntax(Location(start), value, numberBase);
        }

        Error($"expected a value, found {Describe(_current)}");
        return null;
    }

    private bool TryConvertDecimal(Token token, out double value)
    {
        if (double.TryParse(token.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
        {
            return true;
        }

        Error("decimal literal is out of range", token);
        return false;
    }

    /// <summary>
    /// Takes the current integer token and builds the literal node, so every place an integer can
    /// be written produces the same thing — value and base together.
    /// </summary>
    private IntegerLiteralSyntax? ParseIntegerLiteral()
    {
        var start = _current;
        var token = Advance();

        return TryConvertInteger(token, out var value, out var numberBase)
            ? new IntegerLiteralSyntax(Location(start), value, numberBase)
            : null;
    }

    private FloatLiteralSyntax? ParseDecimalLiteral()
    {
        var start = _current;
        var token = Advance();

        return TryConvertDecimal(token, out var value)
            ? new FloatLiteralSyntax(Location(start), value)
            : null;
    }

    private StringLiteralSyntax ParseStringLiteral()
    {
        var start = _current;
        return new StringLiteralSyntax(Location(start), Unquote(Advance()));
    }

    /// <summary>
    /// Decimal, hexadecimal and octal spellings, any of them signed. Which one it was comes back
    /// alongside the value, since the spelling is part of what the constant means.
    /// </summary>
    private bool TryConvertInteger(Token token, out long value, out NumberBase numberBase)
    {
        var text = token.Text;
        var negative = text[0] == '-';

        if (negative)
        {
            text = text[1..];
        }

        bool converted;

        if (text.Length > 1 && text[0] == '0' && text[1] is 'x' or 'X')
        {
            numberBase = NumberBase.Hexadecimal;
            converted = long.TryParse(text[2..], NumberStyles.HexNumber,
                CultureInfo.InvariantCulture, out value);
        }
        else
        {
            converted = TryConvertDecimalOrOctal(text, out value, out numberBase);
        }

        if (!converted)
        {
            Error("integer literal is out of range", token);
            return false;
        }

        if (negative)
        {
            value = -value;
        }

        return true;
    }

    private static bool TryConvertDecimalOrOctal(ReadOnlySpan<char> text, out long value,
        out NumberBase numberBase)
    {
        // A lone "0" matches the terminal's octal alternative but is written the same either way,
        // so it is reported as decimal rather than gaining a prefix on the way back out.
        if (text.Length <= 1 || text[0] != '0')
        {
            numberBase = NumberBase.Decimal;
            return long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }

        numberBase = NumberBase.Octal;
        value = 0;

        foreach (var c in text[1..])
        {
            value = value * 8 + (c - '0');
        }

        return true;
    }

    private static string Unquote(Token token) => token.Text[1..^1].ToString();

    // ---- conditional directives --------------------------------------------------------------

    /// <summary>
    /// Reads one directive if the current token opens one. Directives may appear wherever a
    /// definition or a member may, which is the one thing a parser-integrated conditional cannot do
    /// that a text pass could: a directive may not split a construct in half.
    /// </summary>
    private bool TryParseDirective()
    {
        if (!Check(TokenKind.Hash))
        {
            return false;
        }

        var hash = Advance();
        var line = hash.Start.Line;

        if (!OnLine(line) || !Check(TokenKind.Identifier))
        {
            Error("expected a directive name after '#'", hash);
            SkipToNextLine(line);
            return true;
        }

        var directive = Advance();
        var name = directive.Text.ToString();

        switch (name)
        {
            case "if":
                BeginBranch(hash, ParseCondition(line), false, true);
                break;

            case "ifdef":
                BeginBranch(hash, ParseDefinedCondition(directive, line), false, true);
                break;

            case "ifndef":
                BeginBranch(hash, ParseDefinedCondition(directive, line), true, true);
                break;

            case "elif":
                BeginBranch(hash, ParseCondition(line), false, false);
                break;

            case "else":
                BeginElse(hash);
                break;

            case "endif":
                EndConditional(hash);
                break;

            default:
                Error($"unknown directive '#{name}'", directive);
                break;
        }

        SkipToNextLine(line);
        return true;
    }

    private void BeginBranch(Token hash, ConditionSyntax? condition, bool negated, bool opening)
    {
        if (condition is null)
        {
            return;
        }

        if (opening)
        {
            _frames.Push(new ConditionalFrame(_guards.Count, hash));
        }
        else if (_frames.Count == 0)
        {
            Error("'#elif' without a matching '#if'", hash);
            return;
        }

        var frame = _frames.Peek();

        if (!opening && frame.SeenElse)
        {
            Error("'#elif' after '#else'", hash);
            return;
        }

        RewindToBranchStart(frame, hash);

        var guard = new ConditionalGuardSyntax(Location(hash), condition, negated);
        _guards.Add(guard);
        frame.BranchGuards.Add(guard);
    }

    private void BeginElse(Token hash)
    {
        if (_frames.Count == 0)
        {
            Error("'#else' without a matching '#if'", hash);
            return;
        }

        var frame = _frames.Peek();

        if (frame.SeenElse)
        {
            Error("duplicate '#else'", hash);
            return;
        }

        frame.SeenElse = true;
        RewindToBranchStart(frame, hash);
    }

    /// <summary>
    /// Drops the guards the previous branch contributed and re-states every earlier branch's
    /// condition inverted, which is what "none of the branches above matched" means.
    /// </summary>
    private void RewindToBranchStart(ConditionalFrame frame, Token hash)
    {
        _guards.RemoveRange(frame.GuardBaseCount, _guards.Count - frame.GuardBaseCount);

        foreach (var branch in frame.BranchGuards)
        {
            _guards.Add(new ConditionalGuardSyntax(Location(hash), branch.Condition,
                !branch.Negated));
        }
    }

    private void EndConditional(Token hash)
    {
        if (_frames.Count == 0)
        {
            Error("'#endif' without a matching '#if'", hash);
            return;
        }

        var frame = _frames.Pop();
        _guards.RemoveRange(frame.GuardBaseCount, _guards.Count - frame.GuardBaseCount);
    }

    /// <summary><c>'!'* ( 'defined' '(' name ')' | name )</c>.</summary>
    private ConditionSyntax? ParseCondition(int line)
    {
        if (!OnLine(line))
        {
            Error("expected a condition");
            return null;
        }

        if (IsBang(_current))
        {
            var bang = Advance();
            var operand = ParseCondition(line);

            if (operand is null)
            {
                return null;
            }

            return new NotConditionSyntax(Location(bang), operand);
        }

        var start = _current;

        if (Check(TokenKind.Identifier) && _current.Text.SequenceEqual("defined"))
        {
            Advance();
            return ParseDefinedCondition(start, line);
        }

        var symbol = ReadSymbolName(line);

        if (symbol is null)
        {
            return null;
        }

        return new SymbolConditionSyntax(Location(start), symbol);
    }

    /// <summary>
    /// The parenthesized operand of <c>defined(…)</c>, and the bare name of <c>#ifdef</c> and
    /// <c>#ifndef</c>, both of which test presence alone.
    /// </summary>
    private ConditionSyntax? ParseDefinedCondition(Token start, int line)
    {
        var parenthesized = Match(TokenKind.OpenParen);
        var name = ReadSymbolName(line);

        if (name is null)
        {
            return null;
        }

        if (parenthesized && !Expect(TokenKind.CloseParen))
        {
            return null;
        }

        return new DefinedConditionSyntax(Location(start), name);
    }

    private Identifier? ReadSymbolName(int line)
    {
        if (!OnLine(line) || !(Check(TokenKind.Identifier) || _current.IsKeyword))
        {
            Error("expected a symbol name");
            return null;
        }

        return ReadName();
    }

    private void SkipToNextLine(int line)
    {
        while (!Check(TokenKind.EndOfFile) && _current.Start.Line == line)
        {
            Error($"unexpected {Describe(_current)} after directive");
            Advance();
        }
    }

    private bool OnLine(int line) =>
        !Check(TokenKind.EndOfFile) && _current.Start.Line == line;

    private static bool IsBang(Token token) =>
        token.Kind == TokenKind.Other && token.Text.SequenceEqual("!");

    private ImmutableArray<ConditionalGuardSyntax> CurrentGuards() => [.. _guards];

    // ---- names -------------------------------------------------------------------------------

    /// <summary>
    /// The current token as an <see cref="Identifier"/>, spanning exactly that token. Every name in
    /// the tree comes through here, so a diagnostic can point at the word rather than at whatever
    /// construct contains it.
    /// </summary>
    /// <remarks>
    /// A leading underscore is an escape and is not part of the identifier: it lets a construct be
    /// called something that would otherwise read as a keyword, and the name is the token without
    /// it. The location still spans the token as written.
    /// </remarks>
    private Identifier ReadName()
    {
        var start = _current;
        var text = Advance().Text.ToString();
        if (text.StartsWith('_'))
        {
            text = text[1..];
        }

        return new Identifier(text, Location(start));
    }

    /// <summary>
    /// The current token as an <see cref="Identifier"/>, keeping a leading underscore.
    /// </summary>
    /// <remarks>
    /// The unescaping rule is written for declared names — interfaces, attributes, typedefs,
    /// dictionary members, constants and operations — and an extended attribute's value is none of
    /// those. <c>[ImplementedAs=_float]</c> names a C++ method, where the underscore is part of the
    /// name and dropping it produces a call to a keyword.
    /// </remarks>
    private Identifier ReadVerbatimName()
    {
        var start = _current;

        return new Identifier(Advance().Text.ToString(), Location(start));
    }

    private Identifier? ReadIdentifier()
    {
        if (!Check(TokenKind.Identifier))
        {
            Error($"expected an identifier, found {Describe(_current)}");
            return null;
        }

        return ReadName();
    }

    /// <summary>
    /// The name on the right of <c>=</c> in an extended attribute. The ten named forms all spell it
    /// <c>identifier</c>, but the general <c>ExtendedAttribute</c> production reaches keywords
    /// through <c>Other</c>, which lists <c>ArgumentNameKeyword</c> among its alternatives — so
    /// <c>[Reflect=readonly]</c> is valid, and rejecting it would be stricter than the grammar.
    /// </summary>
    private Identifier? ReadExtendedAttributeValue()
    {
        if (Check(TokenKind.Identifier) || _current.IsKeyword)
        {
            return ReadVerbatimName();
        }

        Error($"expected an extended attribute value, found {Describe(_current)}");
        return null;
    }

    /// <summary><c>AttributeName</c>, which also admits <c>required</c>.</summary>
    private Identifier? ReadAttributeName()
    {
        if (Check(TokenKind.Identifier) || Check(TokenKind.Required))
        {
            return ReadName();
        }

        Error($"expected an attribute name, found {Describe(_current)}");
        return null;
    }

    /// <summary><c>OperationName</c>, which also admits <c>includes</c>.</summary>
    private Identifier? ReadOperationName()
    {
        if (Check(TokenKind.Identifier) || Check(TokenKind.Includes))
        {
            return ReadName();
        }

        Error($"expected an operation name, found {Describe(_current)}");
        return null;
    }

    /// <summary><c>ArgumentName</c>, which admits the 24 <c>ArgumentNameKeyword</c> spellings.
    /// </summary>
    private Identifier? ReadArgumentName()
    {
        if (Check(TokenKind.Identifier) || ArgumentNameKeywords.Contains(_current.Kind))
        {
            return ReadName();
        }

        Error($"expected an argument name, found {Describe(_current)}");
        return null;
    }

    // ---- plumbing ----------------------------------------------------------------------------

    private bool Check(TokenKind kind) => _current.Kind == kind;

    /// <summary>
    /// Whether the current token is an identifier spelled exactly <paramref name="word"/>.
    /// </summary>
    /// <remarks>
    /// The grammar has words that are terminals only where it is already expecting one — every type
    /// name, and the modifiers <c>unsigned</c> and <c>unrestricted</c>. They reach the parser as
    /// identifiers, so recognizing one is a comparison against its text rather than a check of its
    /// kind. That is the same single token of lookahead either way.
    /// </remarks>
    private bool CheckWord(string word) =>
        _current.Kind == TokenKind.Identifier && _current.Text.SequenceEqual(word);

    private bool MatchWord(string word)
    {
        if (!CheckWord(word))
        {
            return false;
        }

        Advance();
        return true;
    }

    private bool ExpectWord(string word)
    {
        if (MatchWord(word))
        {
            return true;
        }

        Error($"expected '{word}', found {Describe(_current)}");
        return false;
    }

    private Token Advance()
    {
        var consumed = _current;
        _lastEnd = consumed.End;

        if (consumed.Kind != TokenKind.EndOfFile)
        {
            _current = _lexer.Next();
        }

        return consumed;
    }

    private bool Match(TokenKind kind)
    {
        if (!Check(kind))
        {
            return false;
        }

        Advance();
        return true;
    }

    private bool Expect(TokenKind kind)
    {
        if (Match(kind))
        {
            return true;
        }

        Error($"expected {Describe(kind)}, found {Describe(_current)}");
        return false;
    }

    /// <summary>Skips ahead to somewhere a new definition could plausibly start.</summary>
    private bool Recover()
    {
        while (!Check(TokenKind.EndOfFile))
        {
            if (Check(TokenKind.Hash))
            {
                return true;
            }

            if (Match(TokenKind.Semicolon))
            {
                return true;
            }

            Advance();
        }

        return false;
    }

    private bool Allow(MemberContext context, MemberContext allowed, string what)
    {
        if (context == allowed)
        {
            return true;
        }

        Error($"{what} is not allowed in {Describe(context)}");
        return false;
    }

    private bool Allow(MemberContext context, MemberContext first, MemberContext second,
        string what)
    {
        if (context == first || context == second)
        {
            return true;
        }

        Error($"{what} is not allowed in {Describe(context)}");
        return false;
    }

    private bool Deny(MemberContext context, MemberContext first, MemberContext second,
        string what)
    {
        if (context != first && context != second)
        {
            return true;
        }

        Error($"{what} is not allowed in {Describe(context)}");
        return false;
    }

    private bool Deny(MemberContext context, MemberContext first, MemberContext second,
        MemberContext third, string what)
    {
        if (context != first && context != second && context != third)
        {
            return true;
        }

        Error($"{what} is not allowed in {Describe(context)}");
        return false;
    }

    private DefinitionSyntax? ErrorDefinition(string expected)
    {
        Error($"expected {expected}, found {Describe(_current)}");
        return null;
    }

    private void Error(string message) => Error(message, _current);

    private void Error(string message, Token token) =>
        _diagnostics.AddError(message, _document, token.Start, token.End);

    /// <summary>
    /// The span from <paramref name="token"/> to whatever was consumed last. Every caller builds a
    /// node once the construct is complete, so the end of the previous token is the end of the
    /// construct — which makes a node's location a real extent rather than a point.
    /// </summary>
    private SourceLocation Location(Token token)
    {
        var end = _lastEnd.Offset > token.End.Offset
            ? _lastEnd
            : token.End;

        return new SourceLocation(token.Document, token.Start, end);
    }

    private static string Describe(Token token) => token.Kind switch
    {
        TokenKind.EndOfFile => "end of file",
        TokenKind.Identifier => $"identifier '{token.Text}'",
        TokenKind.StringLiteral => $"string {token.Text}",
        TokenKind.IntegerLiteral => $"integer {token.Text}",
        TokenKind.DecimalLiteral => $"decimal {token.Text}",
        _ => $"'{token.Text}'",
    };

    private static string Describe(TokenKind kind) => kind switch
    {
        TokenKind.Identifier => "an identifier",
        TokenKind.StringLiteral => "a string",
        TokenKind.OpenParen => "'('",
        TokenKind.CloseParen => "')'",
        TokenKind.OpenBracket => "'['",
        TokenKind.CloseBracket => "']'",
        TokenKind.OpenBrace => "'{'",
        TokenKind.CloseBrace => "'}'",
        TokenKind.Comma => "','",
        TokenKind.Colon => "':'",
        TokenKind.Semicolon => "';'",
        TokenKind.LessThan => "'<'",
        TokenKind.GreaterThan => "'>'",
        TokenKind.Equals => "'='",
        _ => $"'{kind}'",
    };

    private static string Describe(MemberContext context) => context switch
    {
        MemberContext.Interface => "an interface",
        MemberContext.PartialInterface => "a partial interface",
        MemberContext.Mixin => "a mixin",
        MemberContext.CallbackInterface => "a callback interface",
        _ => "a namespace",
    };

    private static FrozenDictionary<string, PrimitiveKind> CreatePrimitives()
    {
        var kinds = new Dictionary<string, PrimitiveKind>(StringComparer.Ordinal)
        {
            ["boolean"] = PrimitiveKind.Boolean,
            ["byte"] = PrimitiveKind.Byte,
            ["octet"] = PrimitiveKind.Octet,
            ["bigint"] = PrimitiveKind.BigInt,
            ["object"] = PrimitiveKind.Object,
            ["symbol"] = PrimitiveKind.Symbol,
            ["undefined"] = PrimitiveKind.Undefined,
        };

        return kinds.ToFrozenDictionary(StringComparer.Ordinal);
    }

    private static FrozenDictionary<string, StringKind> CreateStringTypes()
    {
        var kinds = new Dictionary<string, StringKind>(StringComparer.Ordinal)
        {
            ["ByteString"] = StringKind.ByteString,
            ["DOMString"] = StringKind.DomString,
            ["USVString"] = StringKind.UsvString,
        };

        return kinds.ToFrozenDictionary(StringComparer.Ordinal);
    }

    private static FrozenDictionary<string, BufferKind> CreateBufferKinds()
    {
        var kinds = new Dictionary<string, BufferKind>(StringComparer.Ordinal)
        {
            ["ArrayBuffer"] = BufferKind.ArrayBuffer,
            ["SharedArrayBuffer"] = BufferKind.SharedArrayBuffer,
            ["DataView"] = BufferKind.DataView,
            ["Int8Array"] = BufferKind.Int8Array,
            ["Int16Array"] = BufferKind.Int16Array,
            ["Int32Array"] = BufferKind.Int32Array,
            ["Uint8Array"] = BufferKind.Uint8Array,
            ["Uint16Array"] = BufferKind.Uint16Array,
            ["Uint32Array"] = BufferKind.Uint32Array,
            ["Uint8ClampedArray"] = BufferKind.Uint8ClampedArray,
            ["BigInt64Array"] = BufferKind.BigInt64Array,
            ["BigUint64Array"] = BufferKind.BigUint64Array,
            ["Float16Array"] = BufferKind.Float16Array,
            ["Float32Array"] = BufferKind.Float32Array,
            ["Float64Array"] = BufferKind.Float64Array,
        };

        return kinds.ToFrozenDictionary(StringComparer.Ordinal);
    }

    /// <summary>
    /// The 24 words <c>ArgumentNameKeyword</c> lists, less <c>unrestricted</c>, which is a type
    /// modifier and so arrives as an identifier already.
    /// </summary>
    private static FrozenSet<TokenKind> CreateArgumentNameKeywords() =>
        new[]
        {
            TokenKind.Attribute, TokenKind.Callback, TokenKind.Const, TokenKind.Constructor,
            TokenKind.Deleter, TokenKind.Dictionary, TokenKind.Enum, TokenKind.Getter,
            TokenKind.Includes, TokenKind.Inherit, TokenKind.Interface, TokenKind.Iterable,
            TokenKind.Maplike, TokenKind.Mixin, TokenKind.Namespace, TokenKind.Partial,
            TokenKind.ReadOnly, TokenKind.Required, TokenKind.Setlike, TokenKind.Setter,
            TokenKind.Static, TokenKind.Stringifier, TokenKind.Typedef,
        }.ToFrozenSet();
}
