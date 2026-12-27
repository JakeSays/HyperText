namespace Std.Html.Dom.Elements;

public sealed partial class ObjectElement
{
    // The standard counts plug-ins as form fields, but they do not have a value.
    private protected override bool CanValidate => false;
}
