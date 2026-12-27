using System;

namespace Std.Html.TableGenerator;

[Flags]
internal enum ElementClassOptions
{
    None = 0,

    // Only the properties for attributes are generated.
    Members = 1,

    // The class has its own constructor.
    Constructor = 2,

    Abstract = 4,

    // Other classes can be based on this one.
    Open = 8,
}
