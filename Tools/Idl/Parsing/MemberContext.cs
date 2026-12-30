// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Parsing;

/// <summary>
/// Which body a member is being read from. The four member productions overlap heavily, so one
/// dispatcher reads all of them and uses this to reject the combinations the grammar does not
/// allow — a <c>constructor</c> in a partial interface, an <c>iterable</c> in a namespace.
/// </summary>
internal enum MemberContext
{
    Interface,
    PartialInterface,
    Mixin,
    CallbackInterface,
    Namespace,
}
