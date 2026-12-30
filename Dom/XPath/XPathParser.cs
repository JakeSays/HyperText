using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace HyperText.Dom.XPath;

// Reads an expression and checks everything that does not depend on a tree.
internal sealed class XPathParser
{
    // From the operators that bind least to those that bind most.
    private const int OrLevel = 0;
    private const int AndLevel = 1;
    private const int EqualityLevel = 2;
    private const int RelationLevel = 3;
    private const int SumLevel = 4;
    private const int ProductLevel = 5;

    // A longer operator comes before the one that it starts with.
    private static readonly ImmutableArray<ImmutableArray<KeyValuePair<string, XPathOperator>>> OperatorLevels =
    [
        [KeyValuePair.Create("or", XPathOperator.Or)],
        [KeyValuePair.Create("and", XPathOperator.And)],
        [KeyValuePair.Create("=", XPathOperator.Equal), KeyValuePair.Create("!=", XPathOperator.NotEqual)],
        [
            KeyValuePair.Create("<=", XPathOperator.LessOrEqual), KeyValuePair.Create("<", XPathOperator.Less),
            KeyValuePair.Create(">=", XPathOperator.GreaterOrEqual), KeyValuePair.Create(">", XPathOperator.Greater),
        ],
        [KeyValuePair.Create("+", XPathOperator.Add), KeyValuePair.Create("-", XPathOperator.Subtract)],
        [KeyValuePair.Create("*", XPathOperator.Multiply), KeyValuePair.Create("div", XPathOperator.Divide), KeyValuePair.Create("mod", XPathOperator.Modulo)],
    ];

    private static readonly FrozenDictionary<string, XPathAxis> Axes = new Dictionary<string, XPathAxis>
    {
        ["ancestor"] = XPathAxis.Ancestor,
        ["ancestor-or-self"] = XPathAxis.AncestorOrSelf,
        ["attribute"] = XPathAxis.Attribute,
        ["child"] = XPathAxis.Child,
        ["descendant"] = XPathAxis.Descendant,
        ["descendant-or-self"] = XPathAxis.DescendantOrSelf,
        ["following"] = XPathAxis.Following,
        ["following-sibling"] = XPathAxis.FollowingSibling,
        ["namespace"] = XPathAxis.Namespace,
        ["parent"] = XPathAxis.Parent,
        ["preceding"] = XPathAxis.Preceding,
        ["preceding-sibling"] = XPathAxis.PrecedingSibling,
        ["self"] = XPathAxis.Self,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    private static readonly FrozenDictionary<string, XPathNodeTestKind> NodeTests = new Dictionary<string, XPathNodeTestKind>
    {
        ["comment"] = XPathNodeTestKind.Comment,
        ["node"] = XPathNodeTestKind.AnyNode,
        ["processing-instruction"] = XPathNodeTestKind.Instruction,
        ["text"] = XPathNodeTestKind.Text,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    private readonly string _text;
    private readonly Func<string, string?>? _findNamespace;

    // Parentheses, conditions and arguments inside of each other. The evaluation is recursive, so the stack limits them.
    private readonly int _maximumDepth;
    private int _position;
    private int _depth;

    private ReadOnlySpan<char> Rest => _text.AsSpan(_position);

    private XPathParser(string text, Func<string, string?>? findNamespace, int maximumDepth)
    {
        _text = text;
        _findNamespace = findNamespace;
        _maximumDepth = maximumDepth;
    }

    public static XPathTerm Parse(string text, Func<string, string?>? findNamespace, int maximumDepth)
    {
        var parser = new XPathParser(text, findNamespace, maximumDepth);
        var term = parser.ParseExpression();
        return parser._position == text.Length
            ? term
            : throw parser.CreateException("There is something after the end of the expression.");
    }

    private XPathTerm ParseExpression()
    {
        _depth++;
        if (_depth > _maximumDepth)
        {
            throw CreateException("The expression has too many parts inside of each other.");
        }

        var term = ParseOperation(OrLevel);
        _depth--;
        SkipSpaces();
        return term;
    }

    private XPathTerm ParseOperation(int level)
    {
        if (level == OperatorLevels.Length)
        {
            return ParseNegation();
        }

        var first = ParseOperation(level + 1);
        if (!ReadOperator(level, out var firstOperator))
        {
            return first;
        }

        var operands = ImmutableArray.CreateBuilder<XPathTerm>();
        var operators = ImmutableArray.CreateBuilder<XPathOperator>();
        operands.Add(first);
        operators.Add(firstOperator);
        operands.Add(ParseOperation(level + 1));
        while (ReadOperator(level, out var nextOperator))
        {
            operators.Add(nextOperator);
            operands.Add(ParseOperation(level + 1));
        }

        return level switch
        {
            OrLevel or AndLevel => new XPathCondition(operands.ToImmutable(), operators.ToImmutable()),
            EqualityLevel or RelationLevel => new XPathComparison(operands.ToImmutable(), operators.ToImmutable()),
            SumLevel or ProductLevel => new XPathCalculation(operands.ToImmutable(), operators.ToImmutable()),
            _ => throw new ArgumentOutOfRangeException(nameof(level), level, "The level does not exist."),
        };
    }

    private bool ReadOperator(int level, out XPathOperator foundOperator)
    {
        SkipSpaces();
        foreach (var (text, candidate) in OperatorLevels[level])
        {
            // A word like "order" does not start with an operator.
            var isFound = char.IsAsciiLetter(text[0])
                ? Rest[..GetNameLength(_position)].SequenceEqual(text)
                : Rest.StartsWith(text);
            if (isFound)
            {
                _position += text.Length;
                foundOperator = candidate;
                return true;
            }
        }

        foundOperator = default;
        return false;
    }

    private XPathTerm ParseNegation()
    {
        var count = 0;
        SkipSpaces();
        while (SkipText("-"))
        {
            count++;
            SkipSpaces();
        }

        var operand = ParseUnion();
        return count == 0
            ? operand
            : new XPathNegation(operand, count % 2 == 1);
    }

    private XPathTerm ParseUnion()
    {
        var first = ParsePath();
        SkipSpaces();
        if (!SkipText("|"))
        {
            return first;
        }

        var operands = ImmutableArray.CreateBuilder<XPathTerm>();
        operands.Add(RequireNodes(first));
        do
        {
            operands.Add(RequireNodes(ParsePath()));
            SkipSpaces();
        }
        while (SkipText("|"));

        return new XPathUnion(operands.ToImmutable());
    }

    private XPathTerm ParsePath()
    {
        SkipSpaces();
        if (!IsAtPrimary())
        {
            return ParseLocationPath();
        }

        var term = ParsePrimary();
        var predicates = ParsePredicates();
        if (!predicates.IsEmpty)
        {
            term = new XPathFilter(RequireNodes(term), predicates);
        }

        SkipSpaces();
        if (Rest is not ['/', ..])
        {
            return term;
        }

        var steps = ImmutableArray.CreateBuilder<XPathStep>();
        ParseNextSteps(steps);
        return new XPathPath(RequireNodes(term), steps.ToImmutable());
    }

    private XPathPath ParseLocationPath()
    {
        var steps = ImmutableArray.CreateBuilder<XPathStep>();
        var isAbsolute = Rest is ['/', ..];
        if (!isAbsolute)
        {
            steps.Add(ParseStep());
        }
        else if (Rest is not ['/', '/', ..])
        {
            // A slash alone stands for the root.
            _position++;
            SkipSpaces();
            if (Rest is not ['.' or '@' or '*', ..] && GetNameLength(_position) == 0)
            {
                return new XPathPath(true, []);
            }

            steps.Add(ParseStep());
        }

        ParseNextSteps(steps);
        return new XPathPath(isAbsolute, steps.ToImmutable());
    }

    // Reads the steps that have a slash in front of them.
    private void ParseNextSteps(ImmutableArray<XPathStep>.Builder steps)
    {
        SkipSpaces();
        while (SkipText("/"))
        {
            if (SkipText("/"))
            {
                steps.Add(new XPathStep(XPathAxis.DescendantOrSelf, XPathNodeTest.AnyNode, []));
            }

            steps.Add(ParseStep());
            SkipSpaces();
        }
    }

    private XPathStep ParseStep()
    {
        SkipSpaces();
        if (SkipText(".."))
        {
            return new XPathStep(XPathAxis.Parent, XPathNodeTest.AnyNode, []);
        }

        if (SkipText("."))
        {
            return new XPathStep(XPathAxis.Self, XPathNodeTest.AnyNode, []);
        }

        var axis = ParseAxis();
        var test = ParseNodeTest();
        return new XPathStep(axis, test, ParsePredicates());
    }

    private XPathAxis ParseAxis()
    {
        if (SkipText("@"))
        {
            SkipSpaces();
            return XPathAxis.Attribute;
        }

        var nameLength = GetNameLength(_position);
        var end = FindNextToken(_position + nameLength);
        if (nameLength == 0 || !_text.AsSpan(end).StartsWith("::"))
        {
            return XPathAxis.Child;
        }

        var name = _text.Substring(_position, nameLength);
        if (!Axes.TryGetValue(name, out var axis))
        {
            throw CreateException($"The axis '{name}' does not exist.");
        }

        _position = end + "::".Length;
        SkipSpaces();
        return axis;
    }

    private XPathNodeTest ParseNodeTest()
    {
        if (SkipText("*"))
        {
            return new XPathNodeTest(null, false, null);
        }

        if (FindNodeTest() is { } kind)
        {
            return ParseNodeTest(kind);
        }

        var name = ReadName("The name of an element or attribute is missing.");
        if (!SkipText(":"))
        {
            return new XPathNodeTest(name, false, null);
        }

        var localName = SkipText("*")
            ? null
            : ReadName("A name is missing after the prefix.");
        return new XPathNodeTest(localName, true, FindNamespaceAddress(name));
    }

    private XPathNodeTest ParseNodeTest(XPathNodeTestKind kind)
    {
        _position += GetNameLength(_position);
        SkipSpaces();
        Require("(");
        SkipSpaces();
        string? target = null;
        if (kind is XPathNodeTestKind.Instruction && Rest is ['"' or '\'', ..])
        {
            target = ReadLiteral();
            SkipSpaces();
        }

        Require(")");
        return new XPathNodeTest(kind, target);
    }

    private ImmutableArray<XPathPredicate> ParsePredicates()
    {
        SkipSpaces();
        if (Rest is not ['[', ..])
        {
            return [];
        }

        var predicates = ImmutableArray.CreateBuilder<XPathPredicate>();
        while (SkipText("["))
        {
            predicates.Add(new XPathPredicate(ParseExpression()));
            Require("]");
            SkipSpaces();
        }

        return predicates.ToImmutable();
    }

    // Whether there is a value and not the first step of a path.
    private bool IsAtPrimary()
    {
        return Rest is ['(' or '"' or '\'' or '$', ..] || XPathNumbers.GetNumberLength(Rest) > 0 || (FindNodeTest() is null && IsAtFunction());
    }

    private bool IsAtFunction()
    {
        var end = _position + GetNameLength(_position);
        if (end == _position)
        {
            return false;
        }

        // Functions with a prefix do not exist, but have another message than a wrong path.
        if (end < _text.Length && _text[end] is ':')
        {
            end += 1 + GetNameLength(end + 1);
        }

        end = FindNextToken(end);
        return end < _text.Length && _text[end] is '(';
    }

    // Such a test looks like a function with an empty list of arguments.
    private XPathNodeTestKind? FindNodeTest()
    {
        var length = GetNameLength(_position);
        var end = FindNextToken(_position + length);
        var isPossible = end < _text.Length && _text[end] is '(';
        return isPossible && NodeTests.TryGetValue(Rest[..length].ToString(), out var kind)
            ? kind
            : null;
    }

    private XPathTerm ParsePrimary()
    {
        if (SkipText("("))
        {
            var term = ParseExpression();
            Require(")");
            return term;
        }

        if (Rest is ['"' or '\'', ..])
        {
            return new XPathConstant(new XPathValue(ReadLiteral()));
        }

        if (Rest is ['$', ..])
        {
            throw CreateException("Variables are not supported.");
        }

        var numberLength = XPathNumbers.GetNumberLength(Rest);
        if (numberLength > 0)
        {
            var number = XPathNumbers.Parse(_text.Substring(_position, numberLength));
            _position += numberLength;
            return new XPathConstant(new XPathValue(number));
        }

        return ParseFunctionCall();
    }

    private XPathFunctionCall ParseFunctionCall()
    {
        var name = ReadName("The name of a function is missing.");
        if (SkipText(":"))
        {
            name = $"{name}:{ReadName("The name of a function is missing.")}";
        }

        var definition = XPathFunctionDefinition.Find(name) ?? throw CreateException($"The function '{name}' does not exist.");
        SkipSpaces();
        Require("(");
        var arguments = ParseArguments();
        if (arguments.Length < definition.MinimumArgumentCount || arguments.Length > definition.MaximumArgumentCount)
        {
            throw CreateException($"The number of arguments of the function '{name}' cannot be {arguments.Length}.");
        }

        if (arguments.IsEmpty && definition.UsesContextNode)
        {
            var contextStep = new XPathStep(XPathAxis.Self, XPathNodeTest.AnyNode, []);
            arguments = [new XPathPath(false, [contextStep])];
        }

        if (definition.RequiresNodes)
        {
            RequireNodes(arguments[0]);
        }

        return new XPathFunctionCall(definition, arguments);
    }

    private ImmutableArray<XPathTerm> ParseArguments()
    {
        SkipSpaces();
        if (SkipText(")"))
        {
            return [];
        }

        var arguments = ImmutableArray.CreateBuilder<XPathTerm>();
        do
        {
            arguments.Add(ParseExpression());
        }
        while (SkipText(","));

        Require(")");
        return arguments.ToImmutable();
    }

    private string? FindNamespaceAddress(string prefix)
    {
        var address = _findNamespace?.Invoke(prefix);
        if (address is null)
        {
            // This prefix always has the same meaning.
            return prefix is "xml"
                ? NamespaceAddresses.Xml
                : throw new DomException(DomErrorKind.Namespace, $"The prefix '{prefix}' in the expression '{_text}' does not have a namespace.");
        }

        return address is ""
            ? null
            : address;
    }

    private XPathTerm RequireNodes(XPathTerm term)
    {
        return term.Kind is XPathResultKind.Nodes
            ? term
            : throw CreateException("Only a list of nodes is possible in front of this place.");
    }

    private string ReadLiteral()
    {
        var length = Rest[1..].IndexOf(Rest[0]);
        if (length < 0)
        {
            throw CreateException("A quotation mark is missing.");
        }

        var value = _text.Substring(_position + 1, length);
        _position += length + 2;
        return value;
    }

    private string ReadName(string message)
    {
        var length = GetNameLength(_position);
        if (length == 0)
        {
            throw CreateException(message);
        }

        var name = _text.Substring(_position, length);
        _position += length;
        return name;
    }

    // The length of a name up to a colon, or 0 if there is something else.
    private int GetNameLength(int position)
    {
        var rest = _text.AsSpan(position);
        var length = XmlCharacters.GetNameLength(rest);
        var colon = rest[..length].IndexOf(':');
        return colon < 0
            ? length
            : colon;
    }

    private int FindNextToken(int position)
    {
        var offset = _text.AsSpan(position).IndexOfAnyExcept(XmlCharacters.WhiteSpace);
        return offset < 0
            ? _text.Length
            : position + offset;
    }

    private void SkipSpaces()
    {
        _position = FindNextToken(_position);
    }

    private bool SkipText(string text)
    {
        if (!Rest.StartsWith(text))
        {
            return false;
        }

        _position += text.Length;
        return true;
    }

    private void Require(string text)
    {
        if (!SkipText(text))
        {
            throw CreateException($"The character '{text}' is missing.");
        }
    }

    private DomException CreateException(string message)
    {
        return new DomException(DomErrorKind.Syntax, $"{message} The place is character {_position + 1} of the expression '{_text}'.");
    }
}
