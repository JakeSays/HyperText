using System;

namespace HyperText.Dom.Elements;

public sealed partial class ObjectElement
{
    private const string Spaces = " \t\n\f\r";

    // Whether the tag contains something for programs that cannot display the file. Settings and
    // spaces do not count.
    internal bool HasFallbackContent
    {
        get
        {
            foreach (var child in ChildNodes)
            {
                var isIgnored = child is Text text
                    ? !text.Data.AsSpan().ContainsAnyExcept(Spaces)
                    : child is HtmlElement { Tag: HtmlTag.Param };
                if (!isIgnored)
                {
                    return true;
                }
            }

            return false;
        }
    }

    // The standard counts plug-ins as form fields, but they do not have a value.
    private protected override bool CanValidate => false;
}
