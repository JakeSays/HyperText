namespace Std.Html.Dom.CustomElements;

/// <summary>Why a form field gets a former state.</summary>
public enum FormRestoreReason
{
    /// <summary>The user opened an unfinished form again.</summary>
    Restore,

    /// <summary>The host fills in what the user usually enters.</summary>
    Autocomplete,
}
