using HyperText.Dom.Focus;

namespace HyperText.Dom;

// What the elements of HTML, SVG and MathML have in common.
public partial class Element
{
    /// <summary>
    /// The secret word that lets a script or style sheet run in spite of the security rules of a
    /// web page. The markup of the attribute can be empty, so that other scripts cannot find the
    /// word there.
    /// </summary>
    public string Nonce
    {
        get => _extras?.Nonce ?? GetAttribute(HtmlAttribute.Nonce) ?? "";
        set => CreateExtras().Nonce = value;
    }

    /// <summary>
    /// The place of the element in the order of the Tab key. 0 means the order of the document, and
    /// a negative number that the key skips the element.
    /// </summary>
    public int TabIndex
    {
        get => GetInteger(HtmlAttribute.Tabindex, FocusRules.GetDefaultTabIndex(this));
        set => SetInteger(HtmlAttribute.Tabindex, value);
    }

    /// <summary>
    /// Whether the user can work with the element, for example because it is a link or a form
    /// field.
    /// </summary>
    public bool IsFocusable => FocusRules.IsFocusable(this);

    /// <summary>
    /// Moves the focus to the element. If it cannot have the focus, nothing happens. For some
    /// elements with a shadow root, the first suitable element inside of the shadow tree gets the
    /// focus.
    /// </summary>
    /// <param name="options">The details, or null for the usual behavior.</param>
    public void Focus(FocusOptions? options = null)
    {
        if (FocusRules.FindTarget(this) is { } target)
        {
            Document.MoveFocus(target, options);
        }
    }

    /// <summary>
    /// Removes the focus from the element. If another element has the focus, nothing happens.
    /// </summary>
    public void Blur()
    {
        if (Document.FocusTarget == this)
        {
            Document.MoveFocus(null, null);
        }
    }
}
