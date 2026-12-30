// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl;

/// <summary>
/// How an integer literal was written. The grammar's <c>integer</c> terminal admits three
/// spellings for the same value, and a consumer emitting C++ has to put back the one the author
/// chose — <c>0xFFFFFFFF</c> reads as a bit mask where <c>4294967295</c> does not.
/// </summary>
/// <remarks>
/// Shared by both trees, and a member of neither: the syntax node records what was scanned and the
/// semantic constant carries it through, so putting it in either namespace would make the other
/// depend on it.
/// </remarks>
internal enum NumberBase
{
    Decimal,

    /// <summary>A <c>0x</c> or <c>0X</c> prefix.</summary>
    Hexadecimal,

    /// <summary>A leading <c>0</c> followed by octal digits.</summary>
    Octal,
}
