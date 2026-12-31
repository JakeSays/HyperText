using System;
using System.Collections.Generic;
using HyperText.Editing.Commands;
using HyperText.Parsing;

namespace HyperText.Editing.Email;

// Adds, exchanges and removes the signature of a message.
internal sealed class SignatureEditor
{
    private readonly DocumentEditor _editor;

    // The signatures from the host, and whether the last one of them was not empty. The user can
    // bring an earlier one back.
    private readonly HashSet<string> _signatures = new(StringComparer.Ordinal);
    private bool _hasSignature;

    // Whether the user has changed or deleted the signature from the host.
    private bool HasChangedSignature => SetSignatureCommand.FindSignature(_editor.Session) is { } signature
        ? !_signatures.Contains(signature.InnerHtml)
        : _hasSignature;

    public SignatureEditor(DocumentEditor editor)
    {
        _editor = editor;
    }

    // An empty text removes the signature. If the user can have changed it, this does not always
    // apply.
    public bool SetSignature(string markup, bool keepsChanges)
    {
        if ((keepsChanges && HasChangedSignature) || !_editor.Execute(new SetSignatureCommand(markup)))
        {
            return false;
        }

        // A signature that the reader could not see is not added.
        var signature = SetSignatureCommand.FindSignature(_editor.Session);
        _hasSignature = signature is not null;
        if (signature is not null)
        {
            _signatures.Add(signature.InnerHtml);
        }

        return true;
    }
}
