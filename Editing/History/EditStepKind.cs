namespace HyperText.Editing.History;

// Which steps can join the one before them, so that the user reverses all of them at once.
internal enum EditStepKind
{
    // A step of its own
    Command,

    // A change by the host. Before the first step, it belongs to the original state of the message.
    Preparation,

    // Characters that the user types
    Typing,

    // Characters that the user deletes one after the other
    DeletingBackward,
    DeletingForward,
}
