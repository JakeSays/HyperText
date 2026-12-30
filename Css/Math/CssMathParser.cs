// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Css.Properties;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Math;

// Reads the mathematical functions, such as "calc()". A result of null means that the calculation is not valid. The stream
// can be anywhere then, so the caller goes back to the start.
internal sealed partial class CssMathParser
{
    private readonly CssValueReader _reader;
    private readonly CssTokenStream _stream;
    private readonly CssMathOptions _options;
    private readonly int _maximumDepth;

    // The channels of the original color in a relative color.
    private readonly CssColorChannels? _channels;

    public CssMathParser(
        CssValueReader reader,
        CssTokenStream stream,
        CssMathOptions options,
        int maximumDepth,
        CssColorChannels? channels = null)
    {
        _reader = reader;
        _stream = stream;
        _options = options;
        _maximumDepth = maximumDepth;
        _channels = channels;
    }

    // The next token is the start of the function. The stream is behind its end after that.
    public CssMathNode? Read()
    {
        return ReadFunction(default);
    }

    private CssMathNode? ReadFunction(State state)
    {
        var function = _reader.PeekFunction();
        CssMathNode? result;
        using (_stream.EnterBlock())
        {
            _stream.SkipWhiteSpace();
            result = function is null
                ? null
                : ReadArguments(function.Value, state.WithoutNoLimit());
        }

        return result;
    }

    private CssMathNode? ReadArguments(CssValueKeyword function, State state)
    {
        switch (function)
        {
            case CssValueKeyword.Calc:
            case CssValueKeyword.WebkitCalc:
                return ReadSingle(state) is { } value && !CssMathBuilder.IsCalculatedSize(value)
                    ? value
                    : null;
            case CssValueKeyword.Min:
                return ReadList(state, 1, int.MaxValue) is { } minimumOperands
                    ? CssMathBuilder.CreateMinimum(minimumOperands)
                    : null;
            case CssValueKeyword.Max:
                return ReadList(state, 1, int.MaxValue) is { } maximumOperands
                    ? CssMathBuilder.CreateMaximum(maximumOperands)
                    : null;
            case CssValueKeyword.Clamp:
                return ReadList(state.WithNoLimit(), 3, 3) is { } clampOperands
                    ? CssMathBuilder.CreateClamp(clampOperands[0], clampOperands[1], clampOperands[2])
                    : null;
            case CssValueKeyword.Round:
                return ReadRound(state);
            case CssValueKeyword.Mod:
                return ReadStepped(CssMathOperator.Modulo, state);
            case CssValueKeyword.Rem:
                return ReadStepped(CssMathOperator.Remainder, state);
            case CssValueKeyword.Sin:
                return ReadTrigonometric(CssMathOperator.Sine, state);
            case CssValueKeyword.Cos:
                return ReadTrigonometric(CssMathOperator.Cosine, state);
            case CssValueKeyword.Tan:
                return ReadTrigonometric(CssMathOperator.Tangent, state);
            case CssValueKeyword.Asin:
                return ReadInverseTrigonometric(CssMathOperator.ArcSine, state);
            case CssValueKeyword.Acos:
                return ReadInverseTrigonometric(CssMathOperator.ArcCosine, state);
            case CssValueKeyword.Atan:
                return ReadInverseTrigonometric(CssMathOperator.ArcTangent, state);
            case CssValueKeyword.Atan2:
                return ReadList(state, 2, 2) is { } coordinates
                    ? CssMathBuilder.CreatePointAngle(coordinates[0], coordinates[1])
                    : null;
            case CssValueKeyword.Pow:
                return ReadList(state, 2, 2) is { } powerOperands
                    ? CssMathBuilder.CreatePower(powerOperands[0], powerOperands[1])
                    : null;
            case CssValueKeyword.Sqrt:
                return ReadSingle(state) is { } square
                    ? CssMathBuilder.CreateSquareRoot(square)
                    : null;
            case CssValueKeyword.Hypot:
                return ReadList(state, 1, _maximumDepth) is { } sides
                    ? CssMathBuilder.CreateHypotenuse(sides)
                    : null;
            case CssValueKeyword.Log:
                return ReadList(state, 1, 2) is { } logarithmOperands
                    ? CssMathBuilder.CreateLogarithm(logarithmOperands)
                    : null;
            case CssValueKeyword.Exp:
                return ReadSingle(state) is { } exponent
                    ? CssMathBuilder.CreateExponential(exponent)
                    : null;
            case CssValueKeyword.Abs:
                return ReadSingle(state) is { } signedValue
                    ? CssMathBuilder.CreateAbsoluteValue(signedValue)
                    : null;
            case CssValueKeyword.Sign:
                return ReadSingle(state) is { } signOperand
                    ? CssMathBuilder.CreateSign(signOperand)
                    : null;
            case CssValueKeyword.Progress:
                return ReadList(state, 3, 3) is { } progressOperands
                    ? CssMathBuilder.CreateProgress(progressOperands[0], progressOperands[1], progressOperands[2])
                    : null;
            case CssValueKeyword.CalcSize:
                return ReadCalculatedSize(state);
            case CssValueKeyword.Anchor:
                return ReadAnchor(false);
            case CssValueKeyword.AnchorSize:
                return ReadAnchor(true);
            case CssValueKeyword.SiblingCount:
                return ReadSibling(true);
            case CssValueKeyword.SiblingIndex:
                return ReadSibling(false);
            case CssValueKeyword.Random:
                return ReadRandom(state);
            default:
                // All other functions are not a calculation.
                return null;
        }
    }

    private CssMathNode? ReadSingle(State state)
    {
        return ReadList(state, 1, 1) is { } operands
            ? operands[0]
            : null;
    }

    // Reads calculations with commas between them, up to the end of the function.
    private CssMathNode[]? ReadList(State state, int minimumCount, int maximumCount)
    {
        var operands = new List<CssMathNode>();
        while (!_stream.IsAtEnd)
        {
            if (operands.Count == maximumCount || (operands.Count > 0 && !_reader.SkipComma()))
            {
                return null;
            }

            if (ReadSum(state) is not { } operand)
            {
                return null;
            }

            operands.Add(operand);
        }

        return operands.Count < minimumCount
            ? null
            : [.. operands];
    }

    private CssMathNode? ReadTrigonometric(CssMathOperator mathOperator, State state)
    {
        return ReadSingle(state) is { } operand
            ? CssMathBuilder.CreateTrigonometric(mathOperator, operand)
            : null;
    }

    private CssMathNode? ReadInverseTrigonometric(CssMathOperator mathOperator, State state)
    {
        return ReadSingle(state) is { } operand
            ? CssMathBuilder.CreateInverseTrigonometric(mathOperator, operand)
            : null;
    }

    private CssMathNode? ReadStepped(CssMathOperator mathOperator, State state)
    {
        return ReadList(state, 2, 2) is { } operands
            ? CssMathBuilder.CreateStepped(mathOperator, operands[0], operands[1])
            : null;
    }

    private CssMathNode? ReadRound(State state)
    {
        var direction = _reader.PeekKeyword() switch
        {
            CssValueKeyword.Nearest => CssMathOperator.RoundNearest,
            CssValueKeyword.Up => CssMathOperator.RoundUp,
            CssValueKeyword.Down => CssMathOperator.RoundDown,
            CssValueKeyword.ToZero => CssMathOperator.RoundToZero,
            _ => default(CssMathOperator?),
        };
        if (direction is not null)
        {
            _stream.ReadAndSkipWhiteSpace();
            if (!_reader.SkipComma())
            {
                return null;
            }
        }

        if (ReadList(state, 1, 2) is not { } operands)
        {
            return null;
        }

        // Only numbers have a default for the step.
        var step = operands switch
        {
            [_, var second] => second,
            [{ Category: CssMathCategory.Number }] => CssMathNumber.Create(1, CssUnit.Number),
            _ => null,
        };
        return step is null
            ? null
            : CssMathBuilder.CreateStepped(direction ?? CssMathOperator.RoundNearest, operands[0], step);
    }

    private CssMathNode? ReadCalculatedSize(State state)
    {
        if ((_options & CssMathOptions.ContentSize) == 0)
        {
            return null;
        }

        CssMathNode? basis;
        var keyword = _reader.PeekKeyword();
        if (keyword is not null && IsSizeKeyword(keyword.Value))
        {
            if ((_options & CssMathOptions.FlexBasisSize) != 0 && !IsFlexBasisKeyword(keyword.Value))
            {
                return null;
            }

            _stream.ReadAndSkipWhiteSpace();
            basis = new CssMathKeyword(keyword.Value, CssMathKeywordKind.Size);
        }
        else
        {
            basis = ReadSum(state);
        }

        // The word "any" stands for a size that the calculation does not use.
        if (basis is null || !_reader.SkipComma() || ReadSum(state.WithSize(keyword is not CssValueKeyword.Any)) is not { } calculation)
        {
            return null;
        }

        return CssMathBuilder.CreateCalculatedSize(basis, calculation);
    }

    private bool IsSizeKeyword(CssValueKeyword keyword)
    {
        return keyword switch
        {
            CssValueKeyword.Any => true,
            CssValueKeyword.Auto => (_options & CssMathOptions.AutoSize) != 0,
            CssValueKeyword.Content => (_options & CssMathOptions.FlexBasisSize) != 0,
            _ => CssValueReader.IsContentSize(keyword),
        };
    }

    // The property "flex-basis" does not support the old keywords.
    private static bool IsFlexBasisKeyword(CssValueKeyword keyword)
    {
        return keyword is
            CssValueKeyword.Any or
            CssValueKeyword.Auto or
            CssValueKeyword.Content or
            CssValueKeyword.MinContent or
            CssValueKeyword.MaxContent or
            CssValueKeyword.FitContent or
            CssValueKeyword.Stretch;
    }

    private CssMathNode? ReadAnchor(bool isSize)
    {
        var option = isSize
            ? CssMathOptions.AnchorSize
            : CssMathOptions.Anchor;
        if ((_options & option) == 0)
        {
            return null;
        }

        var name = _reader.ReadDashedIdentifier();
        var side = isSize
            ? ReadAnchorSize()
            : ReadAnchorSide();
        if (side is null && !isSize)
        {
            return null;
        }

        // The name can also come after the side.
        name ??= _reader.ReadDashedIdentifier();
        CssValue? fallback = null;
        var isEmpty = name is null && side is null;
        if (isEmpty || _reader.SkipComma())
        {
            const CssMathOptions AnchorOptions = CssMathOptions.Anchor | CssMathOptions.AnchorSize;
            fallback = _reader.ReadLengthOrPercentage(CssNumberRange.All, options: _options & AnchorOptions);
            if (fallback is null && !isEmpty)
            {
                return null;
            }
        }

        return _stream.IsAtEnd
            ? new CssMathAnchor(isSize, name, side, fallback)
            : null;
    }

    private CssValue? ReadAnchorSide()
    {
        return (CssValue?)_reader.ReadKeyword(
            CssValueKeyword.Inside,
            CssValueKeyword.Outside,
            CssValueKeyword.Top,
            CssValueKeyword.Left,
            CssValueKeyword.Right,
            CssValueKeyword.Bottom,
            CssValueKeyword.Start,
            CssValueKeyword.End,
            CssValueKeyword.SelfStart,
            CssValueKeyword.SelfEnd,
            CssValueKeyword.Center) ?? _reader.ReadPercentage(CssNumberRange.All);
    }

    private CssKeywordValue? ReadAnchorSize()
    {
        return _reader.ReadKeyword(
            CssValueKeyword.Width,
            CssValueKeyword.Height,
            CssValueKeyword.Block,
            CssValueKeyword.Inline,
            CssValueKeyword.SelfBlock,
            CssValueKeyword.SelfInline);
    }

    private CssMathSibling? ReadSibling(bool isCount)
    {
        return _reader.HasElement && _stream.IsAtEnd
            ? new CssMathSibling(isCount)
            : null;
    }

    private CssMathNode? ReadSum(State outerState)
    {
        // The parser is recursive, and each operator adds a level to the tree of the result.
        var state = outerState.WithNextLevel();
        if (state.Depth > _maximumDepth || ReadProduct(state, out var hasSpace) is not { } result)
        {
            return null;
        }

        var resultDepth = state.Depth + 1;
        while (!_stream.IsAtEnd)
        {
            CssMathOperator mathOperator;
            if (_stream.Peek().IsDelimiter('+'))
            {
                mathOperator = CssMathOperator.Add;
            }
            else if (_stream.Peek().IsDelimiter('-'))
            {
                mathOperator = CssMathOperator.Subtract;
            }
            else
            {
                break;
            }

            // Both signs need a space on each side, because "1px+2px" consists of two numbers.
            if (!hasSpace)
            {
                return null;
            }

            _stream.Read();
            if (_stream.Peek().Kind is not CssTokenKind.WhiteSpace)
            {
                return null;
            }

            _stream.SkipWhiteSpace();
            if (ReadProduct(state, out hasSpace) is not { } operand
                || CssMathBuilder.CreateArithmetic(result, operand, mathOperator) is not { } sum)
            {
                return null;
            }

            result = sum;
            if (!CheckDepth(result, state, ref resultDepth))
            {
                return null;
            }
        }

        return CssMathBuilder.Simplify(result);
    }

    // Also reports whether there was a space after the last operand.
    private CssMathNode? ReadProduct(State state, out bool hasSpace)
    {
        if (ReadOperand(state, out hasSpace) is not { } result)
        {
            return null;
        }

        var resultDepth = state.Depth + 1;
        while (!_stream.IsAtEnd)
        {
            CssMathOperator mathOperator;
            if (_stream.Peek().IsDelimiter('*'))
            {
                mathOperator = CssMathOperator.Multiply;
            }
            else if (_stream.Peek().IsDelimiter('/'))
            {
                mathOperator = CssMathOperator.Divide;
            }
            else
            {
                break;
            }

            _stream.ReadAndSkipWhiteSpace();
            if (ReadOperand(state, out hasSpace) is not { } operand
                || CssMathBuilder.CreateArithmetic(result, operand, mathOperator) is not { } product)
            {
                return null;
            }

            result = product;
            if (!CheckDepth(result, state, ref resultDepth))
            {
                return null;
            }
        }

        return result is CssMathOperation { IsProduct: true }
            ? CssMathBuilder.Simplify(result)
            : result;
    }

    private bool CheckDepth(CssMathNode result, State state, ref int resultDepth)
    {
        resultDepth = result is CssMathOperation
            ? resultDepth + 1
            : state.Depth + 1;
        return resultDepth <= _maximumDepth;
    }

    private CssMathNode? ReadOperand(State state, out bool hasSpace)
    {
        hasSpace = false;
        if (_stream.IsAtEnd)
        {
            return null;
        }

        CssMathNode? result;
        if (_stream.Peek().Kind is CssTokenKind.LeftParenthesis || _reader.PeekFunction() is CssValueKeyword.Calc)
        {
            result = ReadParentheses(state);
        }
        else if (_stream.Peek().Kind is CssTokenKind.Function)
        {
            result = ReadFunction(state);
        }
        else if (_stream.Peek().BlockKind is CssBlockKind.None)
        {
            result = ReadValue(state);
        }
        else
        {
            return null;
        }

        hasSpace = _stream.Peek().Kind is CssTokenKind.WhiteSpace;
        _stream.SkipWhiteSpace();
        return result;
    }

    private CssMathNode? ReadParentheses(State state)
    {
        using var block = _stream.EnterBlock();
        _stream.SkipWhiteSpace();
        return ReadSum(state) is { } result && _stream.IsAtEnd && !CssMathBuilder.IsNoLimit(result)
            ? result
            : null;
    }

    private CssMathNode? ReadValue(State state)
    {
        var keyword = _reader.PeekKeyword();
        var token = _stream.Read();
        if (keyword is not null)
        {
            return CreateKeyword(keyword.Value, state);
        }

        var isNumber = token.Kind is CssTokenKind.Number or CssTokenKind.Dimension
            || (token.Kind is CssTokenKind.Percentage && (_options & CssMathOptions.Percentage) != 0);
        return isNumber && CssUnits.GetCategory(token.Unit) is not CssMathCategory.Other
            ? CssMathNumber.Create(token.Number, token.Unit)
            : null;
    }

    private CssMathNode? CreateKeyword(CssValueKeyword keyword, State state)
    {
        double? number = keyword switch
        {
            CssValueKeyword.Infinity => double.PositiveInfinity,
            CssValueKeyword.NegativeInfinity => double.NegativeInfinity,
            CssValueKeyword.Nan => CssMathFunctions.NotANumber,
            CssValueKeyword.Pi => double.Pi,
            CssValueKeyword.E => double.E,
            _ => null,
        };
        if (number is not null)
        {
            return CssMathNumber.Create(number.Value, CssUnit.Number);
        }

        if (state.AllowsSize && keyword is CssValueKeyword.Size)
        {
            return new CssMathKeyword(keyword, CssMathKeywordKind.Size);
        }

        if (state.AllowsNoLimit && keyword is CssValueKeyword.None)
        {
            return new CssMathKeyword(keyword, CssMathKeywordKind.NoLimit);
        }

        return _channels?.Find(keyword);
    }

    // What is possible at a place in the calculation.
    private readonly struct State
    {
        public int Depth { get; }

        // The word "size" in "calc-size()".
        public bool AllowsSize { get; }

        // The word "none" in "clamp()".
        public bool AllowsNoLimit { get; }

        private State(int depth, bool allowsSize, bool allowsNoLimit)
        {
            Depth = depth;
            AllowsSize = allowsSize;
            AllowsNoLimit = allowsNoLimit;
        }

        public State WithNextLevel()
        {
            return new State(Depth + 1, AllowsSize, AllowsNoLimit);
        }

        public State WithSize(bool isAllowed)
        {
            return new State(Depth, isAllowed, AllowsNoLimit);
        }

        public State WithNoLimit()
        {
            return new State(Depth, AllowsSize, true);
        }

        public State WithoutNoLimit()
        {
            return new State(Depth, AllowsSize, false);
        }
    }
}
