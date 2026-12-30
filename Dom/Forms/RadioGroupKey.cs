using System;
using HyperText.Dom.Elements;

namespace HyperText.Dom.Forms;

// What the buttons of a radio group have in common.
internal readonly struct RadioGroupKey : IEquatable<RadioGroupKey>
{
    private readonly FormElement? _form;
    private readonly string _name;

    public Node Root { get; }

    // A button that lacks a name does not belong to a group.
    public bool IsGroup => _name is not "";

    public RadioGroupKey(InputElement button)
    {
        _name = button.NameAttribute;
        _form = button.FormOwner;
        Root = button.GetRoot();
    }

    public bool Equals(RadioGroupKey other)
    {
        return _name == other._name && _form == other._form && Root == other.Root;
    }

    public override bool Equals(object? other)
    {
        return other is RadioGroupKey key && Equals(key);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Root, _form, _name);
    }
}
