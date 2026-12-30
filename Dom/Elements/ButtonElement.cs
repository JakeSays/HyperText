using System;
using HyperText.Dom.Events;
using HyperText.Dom.Popovers;

namespace HyperText.Dom.Elements;

public sealed partial class ButtonElement
{
    private const string SubmitType = "submit";
    private const string ResetType = "reset";
    private const string ButtonType = "button";
    private const string HostCommandPrefix = "--";

    /// <summary>
    /// What the button does: <c>submit</c>, <c>reset</c> or <c>button</c>. If the <c>type</c> attribute is missing, a button
    /// submits its form, unless it has a command for another element.
    /// </summary>
    public string Type
    {
        get
        {
            var type = GetKeyword(HtmlAttribute.Type);
            if (type is SubmitType or ResetType or ButtonType)
            {
                return type;
            }

            var hasCommand = HasAttribute(HtmlAttribute.Command) || HasAttribute(HtmlAttribute.Commandfor);
            return hasCommand || Parent is SelectElement
                ? ButtonType
                : SubmitType;
        }

        set => SetAttribute(HtmlAttribute.Type, value);
    }

    /// <summary>
    /// The command for another element, such as <c>show-modal</c>. Commands of the host start with two hyphens. This is an
    /// empty string if the command is not known.
    /// </summary>
    public string Command
    {
        get
        {
            var command = GetAttribute(HtmlAttribute.Command) ?? "";
            if (command.StartsWith(HostCommandPrefix, StringComparison.Ordinal))
            {
                return command;
            }

            var keyword = AsciiLetters.ToLower(command);
            return PopoverRules.IsCommand(keyword) || DialogElement.IsCommand(keyword)
                ? keyword
                : "";
        }

        set => SetAttribute(HtmlAttribute.Command, value);
    }

    /// <summary>
    /// The address that this button submits the form to, from the <c>formaction</c> attribute. If this is missing, the value
    /// is the address of the document.
    /// </summary>
    public string FormAction
    {
        get => GetSubmissionAddress(HtmlAttribute.Formaction);
        set => SetAttribute(HtmlAttribute.Formaction, value);
    }

    /// <summary>A live list of the labels.</summary>
    public NodeList Labels => GetLabels();

    internal override bool HasActivationBehavior => true;

    private protected override bool CanValidate => Type is SubmitType;

    internal override void Activate(Event activatingEvent)
    {
        if (IsActuallyDisabled)
        {
            return;
        }

        if (Form is { } form && Type is not ButtonType)
        {
            if (Type is SubmitType)
            {
                form.Submit(this);
            }
            else
            {
                form.ResetFields();
            }

            return;
        }

        if (CommandForElement is { } target)
        {
            SendCommand(target);
            return;
        }

        PopoverRules.ActivateButton(this, PopoverTargetElement, PopoverTargetAction, activatingEvent);
    }

    private void SendCommand(Element target)
    {
        var command = Command;
        var isHostCommand = command.StartsWith(HostCommandPrefix, StringComparison.Ordinal);
        var popover = PopoverRules.IsCommand(command) && target is HtmlElement { Popover: not null }
            ? (HtmlElement)target
            : null;
        var dialog = DialogElement.IsCommand(command)
            ? target as DialogElement
            : null;
        if (!isHostCommand && popover is null && dialog is null)
        {
            return;
        }

        var options = new CommandEventOptions
        {
            IsCancelable = true,
            Command = command,
            Source = this,
        };
        if (!target.DispatchTrustedEvent(new CommandEvent("command", options)) || !target.IsConnected)
        {
            return;
        }

        if (popover is not null)
        {
            PopoverRules.RunCommand(popover, command, this);
        }

        dialog?.RunCommand(command, this);
    }
}
