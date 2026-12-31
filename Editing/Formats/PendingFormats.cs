using System.Collections.Generic;
using HyperText.Dom;

namespace HyperText.Editing.Formats;

// The formats that the next typed text gets. They are only valid at one place, so moving the caret
// removes them.
internal sealed class PendingFormats
{
    private readonly Dictionary<CharacterFormat, string?> _values = [];
    private DomPosition? _place;

    // Where the next text gets the formats, or null if there are none
    public DomPosition? Place => _place;

    // The formats for a place, which are usually none
    public Dictionary<CharacterFormat, string?> FindAll(DomPosition place)
    {
        return _place is { } position && position == place
            ? _values
            : [];
    }

    public void Set(DomPosition place, CharacterFormat format, string? value)
    {
        if (_place is not { } position || position != place)
        {
            _values.Clear();
        }

        _place = place;
        _values[format] = value;
    }

    public void SetAll(DomPosition place, Dictionary<CharacterFormat, string?> values)
    {
        foreach (var (format, value) in new Dictionary<CharacterFormat, string?>(values))
        {
            Set(place, format, value);
        }
    }

    // Uses another position for the same place.
    public void MoveTo(DomPosition place)
    {
        _place = place;
    }

    // Removes the formats if the caret is not at their place anymore.
    public void KeepOnly(DomPosition place)
    {
        if (_place != place)
        {
            Clear();
        }
    }

    public void Clear()
    {
        _values.Clear();
        _place = null;
    }
}
