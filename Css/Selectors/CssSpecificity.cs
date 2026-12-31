using System;

namespace HyperText.Css.Selectors;

// The weight of a selector: the number of IDs, then of classes and similar parts, then of types. A
// larger weight wins.
internal readonly struct CssSpecificity : IComparable<CssSpecificity>, IEquatable<CssSpecificity>
{
    private const int CountBits = 20;
    private const ulong MaximumCount = (1UL << CountBits) - 1;

    public static readonly CssSpecificity Zero = new(0, 0, 0);
    public static readonly CssSpecificity Id = new(1, 0, 0);
    public static readonly CssSpecificity Class = new(0, 1, 0);
    public static readonly CssSpecificity Type = new(0, 0, 1);

    // All three counts in one number, so that a single comparison is enough.
    public ulong Value { get; }

    public int IdCount => (int)(Value >> (2 * CountBits));

    public int ClassCount => (int)((Value >> CountBits) & MaximumCount);

    public int TypeCount => (int)(Value & MaximumCount);

    public CssSpecificity(int idCount, int classCount, int typeCount)
        : this((ulong)idCount, (ulong)classCount, (ulong)typeCount)
    {
    }

    // A count stops at its maximum. It must not become a part of the next one.
    private CssSpecificity(ulong idCount, ulong classCount, ulong typeCount)
    {
        Value = (ulong.Min(idCount, MaximumCount) << (2 * CountBits)) | (ulong.Min(classCount, MaximumCount) << CountBits) | ulong.Min(typeCount, MaximumCount);
    }

    public static CssSpecificity operator +(CssSpecificity left, CssSpecificity right)
    {
        return new CssSpecificity(left.IdCount + right.IdCount, left.ClassCount + right.ClassCount, left.TypeCount + right.TypeCount);
    }

    public static bool operator ==(CssSpecificity left, CssSpecificity right)
    {
        return left.Value == right.Value;
    }

    public static bool operator !=(CssSpecificity left, CssSpecificity right)
    {
        return left.Value != right.Value;
    }

    public static CssSpecificity Max(CssSpecificity left, CssSpecificity right)
    {
        return left.Value > right.Value
            ? left
            : right;
    }

    public int CompareTo(CssSpecificity other)
    {
        return Value.CompareTo(other.Value);
    }

    public bool Equals(CssSpecificity other)
    {
        return Value == other.Value;
    }

    public override bool Equals(object? other)
    {
        return other is CssSpecificity specificity && Equals(specificity);
    }

    public override int GetHashCode()
    {
        return Value.GetHashCode();
    }

    public override string ToString()
    {
        return $"{IdCount},{ClassCount},{TypeCount}";
    }
}
