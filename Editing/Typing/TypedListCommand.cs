using Std.Html.Dom;
using Std.Html.Editing.Commands;
using Std.Html.Editing.Paragraphs;

namespace Std.Html.Editing.Typing;

// Turns the paragraph with the caret into a list. The characters that the user has typed for it disappear.
internal sealed class TypedListCommand : ContentCommand
{
    private readonly HtmlTag _listTag;

    public TypedListCommand(HtmlTag listTag)
    {
        _listTag = listTag;
    }

    internal override int CountAddedLevels(EditSession session)
    {
        return ListCommand.AddedLevelCount;
    }

    protected override void Change(EditSession session)
    {
        new ContentRemover(session).RemoveParagraphContent();
        ListCommand.Toggle(session, _listTag);
    }
}
