namespace HyperText.Ui.Common.Hosting;

// When a later action runs
internal enum PostPriority
{
    Normal,

    // After the next layout, but before the next key or movement of the mouse
    Loaded,

    // After everything else that is waiting
    Background,
}
