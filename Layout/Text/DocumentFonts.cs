using System;
using System.Collections.Generic;
using HyperText.Layout.Loading;
using HyperText.Style.Environment;
using HyperText.Style.Rules;

namespace HyperText.Layout.Text;

// The fonts of one document: those of the system, and those of its style sheets. The layout needs
// them, and so do the styles, because units such as "ex" depend on the font.
internal abstract class DocumentFonts
{
    // The fonts for the layout. This is another object after a change of the fonts.
    public abstract FontProvider Provider { get; }

    // The settings for the styles, with a measurer for these fonts
    public abstract StyleEnvironment Environment { get; }

    // Whether a font file counts as missing as long as the application has not added it.
    public abstract bool IsBlocking { get; set; }

    // Uses other settings of the user. The family is that of text whose font the document does not
    // define. The result is true if the text can look different.
    public abstract bool ChangeEnvironment(StyleEnvironment environment, string defaultFamily);

    // Uses the rules of the current style sheets and the files that are available now. The result
    // is true if the text can look different.
    public abstract bool Update(StyleDefinitions definitions);

    // Returns the files that the application still has to deliver. Each one appears only once until
    // the application reports its result.
    public abstract List<ResourceRequest> DequeueRequests();

    // Adds a file. The URI has to be the absolute one of the request.
    public abstract void Add(string uri, ReadOnlyMemory<byte> content);

    // The text then uses the next URI of the same font, or another font.
    public abstract void AddFailure(string uri);

    // Removes all fonts that were not available, so that the document requests them again.
    public abstract void ForgetFailures();
}
