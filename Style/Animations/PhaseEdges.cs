using System;

namespace HyperText.Style.Animations;

// The ends of an animation that do not belong to it anymore, so that only "animation-fill-mode"
// decides about them
[Flags]
internal enum PhaseEdges
{
    None = 0,
    Start = 1,
    End = 2,
}
