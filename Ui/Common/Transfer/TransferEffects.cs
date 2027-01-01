using System;

namespace HyperText.Ui.Common.Transfer;

// What happens to content that the user drags to another place
[Flags]
internal enum TransferEffects
{
    None = 0,
    Copy = 1,
    Move = 2,
    Link = 4,
}
