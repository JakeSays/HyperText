using System;
using HyperText.Dom.Events;

namespace HyperText.Dom.Elements;

// Properties whose value depends on more than one attribute. Several of them are inherited from the
// ancestors.
public partial class HtmlElement
{
    private const string TrueKeyword = "true";
    private const string FalseKeyword = "false";
    private const string YesKeyword = "yes";
    private const string NoKeyword = "no";
    private const string OnKeyword = "on";
    private const string OffKeyword = "off";
    private const string UntilFoundKeyword = "until-found";
    private const string PlainTextKeyword = "plaintext-only";
    private const string NoCapitalization = "none";
    private const string SentenceCapitalization = "sentences";

    /// <summary>
    /// Whether a translation program can translate the content. The <c>translate</c> attribute of
    /// the element or of its closest ancestor decides.
    /// </summary>
    public bool IsTranslated
    {
        get
        {
            for (Element? element = this; element is not null; element = element.ParentElement)
            {
                switch (element.GetKeyword(HtmlAttribute.Translate))
                {
                    case "" or YesKeyword:
                        return true;
                    case NoKeyword:
                        return false;
                }
            }

            return true;
        }

        set
        {
            var keyword = value
                ? YesKeyword
                : NoKeyword;
            SetAttribute(HtmlAttribute.Translate, keyword);
        }
    }

    /// <summary>Whether the <c>hidden</c> attribute hides the element.</summary>
    public HiddenState Hidden
    {
        get => GetKeyword(HtmlAttribute.Hidden) switch
        {
            null => HiddenState.Visible,
            UntilFoundKeyword => HiddenState.UntilFound,
            _ => HiddenState.Hidden,
        };
        set
        {
            var text = value switch
            {
                HiddenState.Visible => null,
                HiddenState.Hidden => "",
                HiddenState.UntilFound => UntilFoundKeyword,
                _ => throw new ArgumentOutOfRangeException(nameof(value), value, "The state is not defined."),
            };
            SetOptionalAttribute(HtmlAttribute.Hidden, text);
        }
    }

    /// <summary>
    /// Whether the user can drag the element. If the <c>draggable</c> attribute is missing, this is
    /// true for images and links.
    /// </summary>
    public bool IsDraggable
    {
        get => GetKeyword(HtmlAttribute.Draggable) switch
        {
            TrueKeyword => true,
            FalseKeyword => false,
            _ => this is ImageElement || (this is AnchorElement && HasAttribute(HtmlAttribute.Href)),
        };
        set => SetTruth(HtmlAttribute.Draggable, value);
    }

    /// <summary>
    /// Whether an editor marks misspelled words in the content. The <c>spellcheck</c> attribute of
    /// the element or of its closest ancestor decides.
    /// </summary>
    public bool IsSpellChecked
    {
        get => FindInheritedFlag(HtmlAttribute.Spellcheck);
        set => SetTruth(HtmlAttribute.Spellcheck, value);
    }

    /// <summary>
    /// Whether an editor offers suggestions while the user types. The <c>writingsuggestions</c>
    /// attribute of the element or of its closest ancestor decides.
    /// </summary>
    public bool AllowsWritingSuggestions
    {
        get
        {
            Element? element = this;
            while (element is not null && !element.HasAttribute(HtmlAttribute.Writingsuggestions))
            {
                element = element.ParentElement;
            }

            return element?.GetKeyword(HtmlAttribute.Writingsuggestions) is not FalseKeyword;
        }

        set => SetTruth(HtmlAttribute.Writingsuggestions, value);
    }

    /// <summary>
    /// Which letters a keyboard on the screen writes in upper case: <c>none</c>, <c>sentences</c>,
    /// <c>words</c> or <c>characters</c>. This is an empty string if neither the
    /// <c>autocapitalize</c> attribute of the element nor the one of its form decides.
    /// </summary>
    public string Capitalization
    {
        get
        {
            var own = GetOwnCapitalization();
            return own is "" && InheritsFromForm
                ? FormOwner?.GetOwnCapitalization() ?? ""
                : own;
        }

        set => SetAttribute(HtmlAttribute.Autocapitalize, value);
    }

    /// <summary>
    /// Whether an editor corrects words automatically. The <c>autocorrect</c> attribute of the
    /// element or of its form decides. Fields for URIs, mail addresses and passwords are never
    /// corrected.
    /// </summary>
    public bool IsAutocorrected
    {
        get
        {
            if (this is InputElement { Type: "url" or "email" or "password" })
            {
                return false;
            }

            var source = !HasAttribute(HtmlAttribute.Autocorrect) && InheritsFromForm
                ? FormOwner
                : this;
            return source?.GetKeyword(HtmlAttribute.Autocorrect) is not OffKeyword;
        }

        set
        {
            var keyword = value
                ? OnKeyword
                : OffKeyword;
            SetAttribute(HtmlAttribute.Autocorrect, keyword);
        }
    }

    /// <summary>What the <c>contenteditable</c> attribute of this element says.</summary>
    public EditingMode ContentEditable
    {
        get => GetKeyword(HtmlAttribute.Contenteditable) switch
        {
            "" or TrueKeyword => EditingMode.Editable,
            PlainTextKeyword => EditingMode.PlainText,
            FalseKeyword => EditingMode.ReadOnly,
            _ => EditingMode.Inherit,
        };
        set
        {
            var text = value switch
            {
                EditingMode.Inherit => null,
                EditingMode.Editable => TrueKeyword,
                EditingMode.PlainText => PlainTextKeyword,
                EditingMode.ReadOnly => FalseKeyword,
                _ => throw new ArgumentOutOfRangeException(nameof(value), value, "The mode is not defined."),
            };
            SetOptionalAttribute(HtmlAttribute.Contenteditable, text);
        }
    }

    /// <summary>
    /// Whether the user can edit the content, because of an attribute of this element or of an
    /// ancestor, or because the whole document is in design mode.
    /// </summary>
    public bool IsContentEditable
    {
        get
        {
            for (Element? element = this; element is not null; element = element.ParentElement)
            {
                switch ((element as HtmlElement)?.ContentEditable)
                {
                    case EditingMode.Editable or EditingMode.PlainText:
                        return true;
                    case EditingMode.ReadOnly:
                        return false;
                    case EditingMode.Inherit or null:
                        break;
                    default:
                        throw new InvalidOperationException("The mode is not defined.");
                }
            }

            return Document.IsDesignMode && IsConnected;
        }
    }

    // Buttons, fields and similar elements follow some attributes of their form.
    private bool InheritsFromForm => Tag is HtmlTag.Button or HtmlTag.Fieldset or HtmlTag.Input or HtmlTag.Output or HtmlTag.Select or HtmlTag.Textarea;

    /// <summary>
    /// Does the same as a click of the user. The event <c>click</c> is not trusted, but what the
    /// element usually does still happens. A disabled form field does nothing.
    /// </summary>
    public void Click()
    {
        // Options and their groups can be disabled too, but they still get clicks.
        if (IsActuallyDisabled && Tag is not (HtmlTag.Option or HtmlTag.Optgroup))
        {
            return;
        }

        // A listener could call this method again.
        var extras = CreateExtras();
        if (extras.IsClicking)
        {
            return;
        }

        extras.IsClicking = true;
        try
        {
            var options = new PointerEventOptions
            {
                Bubbles = true,
                IsCancelable = true,
                IsComposed = true,
            };
            DispatchEvent(new PointerEvent("click", options));
        }
        finally
        {
            extras.IsClicking = false;
        }
    }

    private void SetTruth(HtmlAttribute attribute, bool value)
    {
        var keyword = value
            ? TrueKeyword
            : FalseKeyword;
        SetAttribute(attribute, keyword);
    }

    private bool FindInheritedFlag(HtmlAttribute attribute)
    {
        for (Element? element = this; element is not null; element = element.ParentElement)
        {
            switch (element.GetKeyword(attribute))
            {
                case "" or TrueKeyword:
                    return true;
                case FalseKeyword:
                    return false;
            }
        }

        return true;
    }

    private string GetOwnCapitalization()
    {
        return GetKeyword(HtmlAttribute.Autocapitalize) switch
        {
            null or "" => "",
            NoCapitalization or OffKeyword => NoCapitalization,
            "words" => "words",
            "characters" => "characters",
            _ => SentenceCapitalization,
        };
    }
}
