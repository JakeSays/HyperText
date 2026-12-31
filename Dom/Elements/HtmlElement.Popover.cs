using HyperText.Dom.Popovers;

namespace HyperText.Dom.Elements;

// Elements that are displayed in front of the others while they are open.
public partial class HtmlElement
{
    internal PopoverState? PopoverState => Extras?.Popover;

    internal bool IsPopoverOpen => PopoverState is { IsOpen: true };

    /// <summary>Opens an element with the <c>popover</c> attribute.</summary>
    /// <param name="options">What opens it, or null.</param>
    /// <exception cref="DomException">
    /// The element lacks the attribute, is open already, or is not in a document.
    /// </exception>
    public void ShowPopover(ShowPopoverOptions? options = null)
    {
        RequirePopover(false);
        PopoverRules.Show(this, options?.Source);
    }

    /// <summary>Closes an element with the <c>popover</c> attribute.</summary>
    /// <exception cref="DomException">
    /// The element lacks the attribute, is closed already, or is not in a document.
    /// </exception>
    public void HidePopover()
    {
        RequirePopover(true);
        PopoverRules.Hide(this, true, true, null);
    }

    /// <summary>Opens an element with the <c>popover</c> attribute, or closes it.</summary>
    /// <param name="options">
    /// The element that opens the popover, and the state at the end, or null.
    /// </param>
    /// <returns>True if the element is open now.</returns>
    /// <exception cref="DomException">
    /// The element lacks the attribute, or it is not in a document.
    /// </exception>
    public bool TogglePopover(TogglePopoverOptions? options = null)
    {
        var isOpen = IsPopoverOpen;
        var isOpenAtEnd = options?.Force ?? !isOpen;
        if (isOpen && !isOpenAtEnd)
        {
            HidePopover();
        }
        else if (!isOpen && isOpenAtEnd)
        {
            ShowPopover(options);
        }
        else
        {
            RequirePopover(isOpen);
        }

        return IsPopoverOpen;
    }

    internal PopoverState CreatePopoverState()
    {
        return CreateExtras().Popover ??= new PopoverState(this);
    }

    private protected override void UpdateAfterAttributeChange(AttributeName name, string? oldValue)
    {
        base.UpdateAfterAttributeChange(name, oldValue);
        if (name.Attribute is HtmlAttribute.Popover && AttributeKeywords.Popover.Find(oldValue) != Popover)
        {
            PopoverRules.Hide(this, true, true, null);
        }
    }

    private void RequirePopover(bool isOpenExpected)
    {
        if (PopoverRules.FindError(this, isOpenExpected, out var kind) is { } message)
        {
            throw new DomException(kind, message);
        }
    }
}
