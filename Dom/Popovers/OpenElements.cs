using System.Collections.Generic;
using HyperText.Dom.Elements;

namespace HyperText.Dom.Popovers;

// The popovers and modal dialog boxes of a document that are open. The newest one is at the end of
// each list.
internal sealed class OpenElements
{
    // Everything that is displayed in front of the rest of the document.
    public List<HtmlElement> TopLayer { get; } = [];

    // The popovers that an action of the user elsewhere closes.
    public List<HtmlElement> AutoPopovers { get; } = [];

    // The same for hints, which do not close the other popovers.
    public List<HtmlElement> HintPopovers { get; } = [];

    // The dialog box that prevents the use of the rest of the document, or null.
    public DialogElement? ModalDialog
    {
        get
        {
            for (var i = TopLayer.Count; i >= 1; i--)
            {
                if (TopLayer[i - 1] is DialogElement { IsModal: true } dialog)
                {
                    return dialog;
                }
            }

            return null;
        }
    }

    public void MoveToTop(HtmlElement element)
    {
        TopLayer.Remove(element);
        TopLayer.Add(element);
    }

    public void Remove(HtmlElement element)
    {
        TopLayer.Remove(element);
        AutoPopovers.Remove(element);
        HintPopovers.Remove(element);
    }
}
