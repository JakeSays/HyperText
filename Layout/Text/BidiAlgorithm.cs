using System;
using System.Collections.Generic;

namespace HyperText.Layout.Text;

// Finds the direction of each character in a text with several directions, after the Unicode
// Standard Annex #9. The result is a level for each character: even levels are from left to right,
// and odd ones from right to left.
internal sealed class BidiAlgorithm
{
    private const int MaximumDepth = 125;
    private const byte RemovedLevel = byte.MaxValue;

    // More open brackets than this stop the search for pairs.
    private const int MaximumOpenBrackets = 63;

    private readonly string _text;

    // The classes of the characters, and the same after the rules changed them. The second half of
    // a pair has the class of the first one, but the rules skip it.
    private readonly BidiClass[] _originalClasses;
    private readonly BidiClass[] _classes;
    private readonly byte[] _levels;

    // The levels before the letters changed them. The start and the end of a sequence depend on
    // these.
    private readonly byte[] _explicitLevels;

    private BidiAlgorithm(string text)
    {
        _text = text;
        _originalClasses = new BidiClass[text.Length];
        _levels = new byte[text.Length];
        _explicitLevels = new byte[text.Length];
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                _originalClasses[i] = BidiClasses.Find(char.ConvertToUtf32(text[i], text[i + 1]));
                _originalClasses[i + 1] = BidiClass.BoundaryNeutral;
                i++;
                continue;
            }

            _originalClasses[i] = BidiClasses.Find(text[i]);
        }

        _classes = [.. _originalClasses];
    }

    // The base direction is null if each paragraph has the direction of its first letter.
    public static byte[] ComputeLevels(string text, bool? isRightToLeft)
    {
        var algorithm = new BidiAlgorithm(text);
        var start = 0;
        while (start < text.Length)
        {
            var end = start;
            while (end < text.Length && algorithm._originalClasses[end] is not BidiClass.ParagraphSeparator)
            {
                end++;
            }

            end = Math.Min(end + 1, text.Length);
            algorithm.ComputeParagraph(start, end, isRightToLeft);
            start = end;
        }

        return algorithm._levels;
    }

    // Whether nothing in the text is from right to left. Marks for embedded text from left to right
    // do not count.
    public static bool IsLeftToRight(string text)
    {
        var hasArabicNumber = false;
        var hasNeutral = false;
        foreach (var bidiClass in new BidiAlgorithm(text)._originalClasses)
        {
            if (bidiClass is
                BidiClass.RightToLeft or
                BidiClass.ArabicLetter or
                BidiClass.RightToLeftEmbedding or
                BidiClass.RightToLeftOverride or
                BidiClass.RightToLeftIsolate)
            {
                return false;
            }

            hasArabicNumber |= bidiClass is BidiClass.ArabicNumber;
            hasNeutral |= IsNeutral(bidiClass) || bidiClass is
                BidiClass.CommonSeparator or
                BidiClass.EuropeanSeparator or
                BidiClass.EuropeanTerminator;
        }

        return !hasArabicNumber || !hasNeutral;
    }

    // Whether the first letter of the text is from right to left.
    public static bool IsFirstLetterRightToLeft(string text, int start, int end)
    {
        return new BidiAlgorithm(text[start..end]).IsFirstLetterRightToLeft(0, end - start);
    }

    // Finds the order from the left to the right for parts of a line with the given levels. This is
    // the rule L2 of the annex.
    public static int[] FindVisualOrder(ReadOnlySpan<byte> levels)
    {
        var order = new int[levels.Length];
        byte highest = 0;
        for (var i = 0; i < levels.Length; i++)
        {
            order[i] = i;
            highest = Math.Max(highest, levels[i]);
        }

        // Each level turns its parts around, together with everything at a higher level inside.
        for (var level = highest; level > 0; level--)
        {
            var start = 0;
            while (start < levels.Length)
            {
                var end = start;
                while (end < levels.Length && levels[order[end]] >= level)
                {
                    end++;
                }

                Array.Reverse(order, start, end - start);
                start = end + 1;
            }
        }

        return order;
    }

    private static bool IsIsolateStart(BidiClass bidiClass)
    {
        return bidiClass is BidiClass.LeftToRightIsolate or BidiClass.RightToLeftIsolate or BidiClass.FirstStrongIsolate;
    }

    private static bool IsNeutral(BidiClass bidiClass)
    {
        return bidiClass is
            BidiClass.ParagraphSeparator or
            BidiClass.SegmentSeparator or
            BidiClass.WhiteSpace or
            BidiClass.OtherNeutral or
            BidiClass.EndOfIsolate
            || IsIsolateStart(bidiClass);
    }

    // Numbers count as text from right to left when neutral characters are beside them.
    private static BidiClass FindStrongClass(BidiClass bidiClass)
    {
        return bidiClass is BidiClass.LeftToRight
            ? BidiClass.LeftToRight
            : BidiClass.RightToLeft;
    }

    private static BidiClass GetDirection(int level)
    {
        return (level & 1) == 0
            ? BidiClass.LeftToRight
            : BidiClass.RightToLeft;
    }

    private bool IsFirstLetterRightToLeft(int start, int end)
    {
        var depth = 0;
        for (var i = start; i < end; i++)
        {
            var bidiClass = _originalClasses[i];
            if (IsIsolateStart(bidiClass))
            {
                depth++;
            }
            else if (bidiClass is BidiClass.EndOfIsolate)
            {
                if (depth == 0 && start > 0 && IsIsolateStart(_originalClasses[start - 1]))
                {
                    return false;
                }

                depth = Math.Max(depth - 1, 0);
            }
            else if (depth == 0 && bidiClass is BidiClass.LeftToRight)
            {
                return false;
            }
            else if (depth == 0 && bidiClass is BidiClass.RightToLeft or BidiClass.ArabicLetter)
            {
                return true;
            }
        }

        return false;
    }

    private void ComputeParagraph(int start, int end, bool? isRightToLeft)
    {
        var baseLevel = isRightToLeft ?? IsFirstLetterRightToLeft(start, end)
            ? (byte)1
            : (byte)0;
        FindExplicitLevels(start, end, baseLevel);
        Array.Copy(_levels, start, _explicitLevels, start, end - start);
        foreach (var sequence in FindSequences(start, end))
        {
            Resolve(sequence, start, end, baseLevel);
        }

        ResetSpaces(start, end, baseLevel);

        // Characters that the rules skipped have the level of the one after them. The standard
        // leaves this open, and browsers do the same.
        var level = baseLevel;
        for (var i = end - 1; i >= start; i--)
        {
            if (_levels[i] == RemovedLevel)
            {
                _levels[i] = level;
            }

            level = _levels[i];
        }

        for (var i = start + 1; i < end; i++)
        {
            if (char.IsSurrogatePair(_text[i - 1], _text[i]))
            {
                _levels[i] = _levels[i - 1];
            }
        }
    }

    // The rules X1 to X8: embeddings, overrides and isolates
    private void FindExplicitLevels(int start, int end, byte baseLevel)
    {
        var stack = new Stack<Status>();
        stack.Push(new Status(baseLevel, null, false));
        var isolateOverflow = 0;
        var embeddingOverflow = 0;
        var validIsolates = 0;
        for (var i = start; i < end; i++)
        {
            var bidiClass = _originalClasses[i];
            var status = stack.Peek();
            switch (bidiClass)
            {
                case BidiClass.LeftToRightEmbedding:
                case BidiClass.LeftToRightOverride:
                case BidiClass.RightToLeftEmbedding:
                case BidiClass.RightToLeftOverride:
                    var isRightToLeft = bidiClass is BidiClass.RightToLeftEmbedding or BidiClass.RightToLeftOverride;
                    var newLevel = GetNextLevel(status.Level, isRightToLeft);
                    _levels[i] = RemovedLevel;
                    if (newLevel <= MaximumDepth && isolateOverflow == 0 && embeddingOverflow == 0)
                    {
                        BidiClass? overrideClass = bidiClass switch
                        {
                            BidiClass.LeftToRightOverride => BidiClass.LeftToRight,
                            BidiClass.RightToLeftOverride => BidiClass.RightToLeft,
                            BidiClass.LeftToRightEmbedding or BidiClass.RightToLeftEmbedding => null,
                            _ => throw new InvalidOperationException("The character does not start an embedding."),
                        };
                        stack.Push(new Status((byte)newLevel, overrideClass, false));
                    }
                    else if (isolateOverflow == 0)
                    {
                        embeddingOverflow++;
                    }

                    break;
                case BidiClass.LeftToRightIsolate:
                case BidiClass.RightToLeftIsolate:
                case BidiClass.FirstStrongIsolate:
                    SetLevel(i, status);
                    var isInnerRightToLeft = bidiClass is BidiClass.RightToLeftIsolate
                        || (bidiClass is BidiClass.FirstStrongIsolate && IsFirstLetterRightToLeft(i + 1, end));
                    var innerLevel = GetNextLevel(status.Level, isInnerRightToLeft);
                    if (innerLevel <= MaximumDepth && isolateOverflow == 0 && embeddingOverflow == 0)
                    {
                        validIsolates++;
                        stack.Push(new Status((byte)innerLevel, null, true));
                    }
                    else
                    {
                        isolateOverflow++;
                    }

                    break;
                case BidiClass.EndOfIsolate:
                    if (isolateOverflow > 0)
                    {
                        isolateOverflow--;
                    }
                    else if (validIsolates > 0)
                    {
                        embeddingOverflow = 0;
                        while (!stack.Peek().IsIsolate)
                        {
                            stack.Pop();
                        }

                        stack.Pop();
                        validIsolates--;
                    }

                    SetLevel(i, stack.Peek());
                    break;
                case BidiClass.EndOfEmbedding:
                    _levels[i] = RemovedLevel;
                    if (isolateOverflow > 0)
                    {
                        break;
                    }

                    if (embeddingOverflow > 0)
                    {
                        embeddingOverflow--;
                    }
                    else if (!status.IsIsolate && stack.Count > 1)
                    {
                        stack.Pop();
                    }

                    break;
                case BidiClass.BoundaryNeutral:
                    _levels[i] = RemovedLevel;
                    break;
                case BidiClass.ParagraphSeparator:
                    _levels[i] = baseLevel;
                    break;
                case BidiClass.Unknown:
                case BidiClass.LeftToRight:
                case BidiClass.RightToLeft:
                case BidiClass.ArabicLetter:
                case BidiClass.EuropeanNumber:
                case BidiClass.EuropeanSeparator:
                case BidiClass.EuropeanTerminator:
                case BidiClass.ArabicNumber:
                case BidiClass.CommonSeparator:
                case BidiClass.NonSpacingMark:
                case BidiClass.SegmentSeparator:
                case BidiClass.WhiteSpace:
                case BidiClass.OtherNeutral:
                    SetLevel(i, status);
                    break;
                default:
                    throw new InvalidOperationException("The class of the character is not defined.");
            }
        }
    }

    private static int GetNextLevel(int level, bool isRightToLeft)
    {
        return isRightToLeft
            ? (level + 1) | 1
            : (level + 2) & ~1;
    }

    private void SetLevel(int index, Status status)
    {
        _levels[index] = status.Level;
        if (status.OverrideClass is { } overrideClass)
        {
            _classes[index] = overrideClass;
        }
    }

    // The rule X10: Characters of the same level form a sequence, even if an isolate interrupts
    // them.
    private List<List<int>> FindSequences(int start, int end)
    {
        var sequences = new List<List<int>>();
        var interrupted = new Stack<List<int>>();
        List<int>? current = null;
        var previous = -1;
        for (var i = start; i < end; i++)
        {
            if (_levels[i] == RemovedLevel)
            {
                continue;
            }

            var isNewRun = previous < 0 || _levels[previous] != _levels[i];
            if (isNewRun)
            {
                if (previous >= 0 && IsIsolateStart(_originalClasses[previous]))
                {
                    interrupted.Push(current!);
                }

                if (_originalClasses[i] is BidiClass.EndOfIsolate && interrupted.Count > 0)
                {
                    current = interrupted.Pop();
                }
                else
                {
                    current = [];
                    sequences.Add(current);
                }
            }

            current!.Add(i);
            previous = i;
        }

        return sequences;
    }

    private void Resolve(List<int> sequence, int start, int end, byte baseLevel)
    {
        var level = _levels[sequence[0]];
        var previousLevel = FindNeighborLevel(sequence[0] - 1, -1, start - 1, baseLevel);
        var last = sequence[^1];
        var nextLevel = IsIsolateStart(_originalClasses[last])
            ? baseLevel
            : FindNeighborLevel(last + 1, 1, end, baseLevel);
        var startClass = GetDirection(Math.Max(level, previousLevel));
        var endClass = GetDirection(Math.Max(level, nextLevel));
        ResolveWeakClasses(sequence, startClass);
        ResolveBrackets(sequence, startClass, GetDirection(level));
        ResolveNeutralClasses(sequence, startClass, endClass, GetDirection(level));

        // The rules I1 and I2
        foreach (var index in sequence)
        {
            var bidiClass = _classes[index];
            if ((level & 1) == 0)
            {
                if (bidiClass is BidiClass.RightToLeft)
                {
                    _levels[index] = (byte)(level + 1);
                }
                else if (bidiClass is BidiClass.ArabicNumber or BidiClass.EuropeanNumber)
                {
                    _levels[index] = (byte)(level + 2);
                }
            }
            else if (bidiClass is BidiClass.LeftToRight or BidiClass.EuropeanNumber or BidiClass.ArabicNumber)
            {
                _levels[index] = (byte)(level + 1);
            }
        }
    }

    private byte FindNeighborLevel(int index, int step, int limit, byte baseLevel)
    {
        while (index != limit)
        {
            if (_explicitLevels[index] != RemovedLevel)
            {
                return _explicitLevels[index];
            }

            index += step;
        }

        return baseLevel;
    }

    // The rules W1 to W7
    private void ResolveWeakClasses(List<int> sequence, BidiClass startClass)
    {
        var previous = startClass;
        var lastStrong = startClass;
        for (var i = 0; i < sequence.Count; i++)
        {
            var index = sequence[i];
            var bidiClass = _classes[index];
            if (bidiClass is BidiClass.NonSpacingMark)
            {
                bidiClass = IsIsolateStart(previous) || previous is BidiClass.EndOfIsolate
                    ? BidiClass.OtherNeutral
                    : previous;
            }

            if (bidiClass is BidiClass.EuropeanNumber && lastStrong is BidiClass.ArabicLetter)
            {
                bidiClass = BidiClass.ArabicNumber;
            }

            if (bidiClass is BidiClass.LeftToRight or BidiClass.RightToLeft or BidiClass.ArabicLetter)
            {
                lastStrong = bidiClass;
            }

            _classes[index] = bidiClass;
            previous = bidiClass;
        }

        ResolveNumberSeparators(sequence);
        lastStrong = startClass;
        foreach (var index in sequence)
        {
            var bidiClass = _classes[index];
            if (bidiClass is BidiClass.ArabicLetter)
            {
                bidiClass = BidiClass.RightToLeft;
            }

            if (bidiClass is BidiClass.LeftToRight or BidiClass.RightToLeft)
            {
                lastStrong = bidiClass;
            }

            if (bidiClass is BidiClass.EuropeanSeparator or BidiClass.EuropeanTerminator or BidiClass.CommonSeparator)
            {
                bidiClass = BidiClass.OtherNeutral;
            }

            if (bidiClass is BidiClass.EuropeanNumber && lastStrong is BidiClass.LeftToRight)
            {
                bidiClass = BidiClass.LeftToRight;
            }

            _classes[index] = bidiClass;
        }
    }

    private void ResolveNumberSeparators(List<int> sequence)
    {
        // A single separator between two numbers belongs to them.
        for (var i = 1; i + 1 < sequence.Count; i++)
        {
            var bidiClass = _classes[sequence[i]];
            var previous = _classes[sequence[i - 1]];
            var next = _classes[sequence[i + 1]];
            if (previous != next)
            {
                continue;
            }

            if ((previous is BidiClass.EuropeanNumber && bidiClass is BidiClass.EuropeanSeparator or BidiClass.CommonSeparator)
                || (previous is BidiClass.ArabicNumber && bidiClass is BidiClass.CommonSeparator))
            {
                _classes[sequence[i]] = previous;
            }
        }

        // So do the signs beside a number, such as those for a currency.
        for (var i = 0; i < sequence.Count; i++)
        {
            if (_classes[sequence[i]] is not BidiClass.EuropeanTerminator)
            {
                continue;
            }

            var end = i;
            while (end < sequence.Count && _classes[sequence[end]] is BidiClass.EuropeanTerminator)
            {
                end++;
            }

            var isBesideNumber = (i > 0 && _classes[sequence[i - 1]] is BidiClass.EuropeanNumber)
                || (end < sequence.Count && _classes[sequence[end]] is BidiClass.EuropeanNumber);
            for (var k = i; isBesideNumber && k < end; k++)
            {
                _classes[sequence[k]] = BidiClass.EuropeanNumber;
            }

            i = end - 1;
        }
    }

    // The rule N0: Both brackets of a pair have the same direction.
    private void ResolveBrackets(List<int> sequence, BidiClass startClass, BidiClass direction)
    {
        foreach (var pair in FindBracketPairs(sequence))
        {
            var hasDirection = false;
            var hasOpposite = false;
            for (var i = pair.Start + 1; i < pair.End; i++)
            {
                var bidiClass = _classes[sequence[i]];
                if (IsNeutral(bidiClass) || bidiClass is BidiClass.NonSpacingMark)
                {
                    continue;
                }

                if (FindStrongClass(bidiClass) == direction)
                {
                    hasDirection = true;
                    break;
                }

                hasOpposite = true;
            }

            if (hasDirection)
            {
                SetBracketClass(sequence, pair, direction);
                continue;
            }

            if (!hasOpposite)
            {
                continue;
            }

            // Only text in the other direction is between the brackets, so the text before them
            // decides.
            var context = startClass;
            for (var i = pair.Start - 1; i >= 0; i--)
            {
                if (!IsNeutral(_classes[sequence[i]]))
                {
                    context = FindStrongClass(_classes[sequence[i]]);
                    break;
                }
            }

            SetBracketClass(sequence, pair, context);
        }
    }

    private void SetBracketClass(List<int> sequence, BracketPair pair, BidiClass bidiClass)
    {
        SetBracketClass(sequence, pair.Start, bidiClass);
        SetBracketClass(sequence, pair.End, bidiClass);
    }

    // Marks on a bracket follow the bracket.
    private void SetBracketClass(List<int> sequence, int position, BidiClass bidiClass)
    {
        _classes[sequence[position]] = bidiClass;
        for (var i = position + 1; i < sequence.Count && _originalClasses[sequence[i]] is BidiClass.NonSpacingMark; i++)
        {
            _classes[sequence[i]] = bidiClass;
        }
    }

    private List<BracketPair> FindBracketPairs(List<int> sequence)
    {
        var pairs = new List<BracketPair>();
        var open = new List<BracketPair>();
        for (var i = 0; i < sequence.Count; i++)
        {
            if (_classes[sequence[i]] is not BidiClass.OtherNeutral)
            {
                continue;
            }

            var bracket = Normalize(_text[sequence[i]]);
            if (PairedBrackets.IsOpen(bracket))
            {
                if (open.Count == MaximumOpenBrackets)
                {
                    break;
                }

                open.Add(new BracketPair(i, PairedBrackets.FindPartner(bracket)));
                continue;
            }

            if (!PairedBrackets.IsClose(bracket))
            {
                continue;
            }

            for (var k = open.Count - 1; k >= 0; k--)
            {
                // Until the pair is complete, the second number is the closing bracket.
                if (open[k].End == bracket)
                {
                    pairs.Add(new BracketPair(open[k].Start, i));
                    open.RemoveRange(k, open.Count - k);
                    break;
                }
            }
        }

        pairs.Sort((first, second) => first.Start.CompareTo(second.Start));
        return pairs;
    }

    // These brackets have the same meaning as others.
    private static char Normalize(char bracket)
    {
        return bracket switch
        {
            '\u2329' => '\u3008',
            '\u232A' => '\u3009',
            _ => bracket,
        };
    }

    // The rules N1 and N2: Neutral characters have the direction of their neighbors, or that of the
    // embedding.
    private void ResolveNeutralClasses(List<int> sequence, BidiClass startClass, BidiClass endClass, BidiClass direction)
    {
        var i = 0;
        while (i < sequence.Count)
        {
            if (!IsNeutral(_classes[sequence[i]]))
            {
                i++;
                continue;
            }

            var end = i;
            while (end < sequence.Count && IsNeutral(_classes[sequence[end]]))
            {
                end++;
            }

            var before = i == 0
                ? startClass
                : FindStrongClass(_classes[sequence[i - 1]]);
            var after = end == sequence.Count
                ? endClass
                : FindStrongClass(_classes[sequence[end]]);
            var resolved = before == after
                ? before
                : direction;
            for (; i < end; i++)
            {
                _classes[sequence[i]] = resolved;
            }
        }
    }

    // The rule L1: Spaces before a tab and at the end of the paragraph have the direction of the
    // paragraph.
    private void ResetSpaces(int start, int end, byte baseLevel)
    {
        var isAtEnd = true;
        for (var i = end - 1; i >= start; i--)
        {
            var bidiClass = _originalClasses[i];
            if (bidiClass is BidiClass.ParagraphSeparator or BidiClass.SegmentSeparator)
            {
                _levels[i] = baseLevel;
                isAtEnd = true;
                continue;
            }

            if (_levels[i] == RemovedLevel)
            {
                if (isAtEnd)
                {
                    _levels[i] = baseLevel;
                }

                continue;
            }

            if (isAtEnd && (bidiClass is BidiClass.WhiteSpace or BidiClass.EndOfIsolate || IsIsolateStart(bidiClass)))
            {
                _levels[i] = baseLevel;
                continue;
            }

            isAtEnd = false;
        }
    }

    // An embedding or isolate that is still open
    private readonly struct Status
    {
        public byte Level { get; }

        public BidiClass? OverrideClass { get; }

        public bool IsIsolate { get; }

        public Status(byte level, BidiClass? overrideClass, bool isIsolate)
        {
            Level = level;
            OverrideClass = overrideClass;
            IsIsolate = isIsolate;
        }
    }

    private readonly struct BracketPair
    {
        public int Start { get; }

        public int End { get; }

        public BracketPair(int start, int end)
        {
            Start = start;
            End = end;
        }
    }
}
