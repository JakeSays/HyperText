using System.Collections.Immutable;

namespace HyperText.Layout.Pagination;

// All pages of a document
internal sealed class PageSequence
{
    public ImmutableArray<PageFragment> Pages { get; }

    // Whether the end of the document is missing, because there are too many pages.
    public bool IsIncomplete { get; }

    public PageSequence(ImmutableArray<PageFragment> pages, bool isIncomplete)
    {
        Pages = pages;
        IsIncomplete = isIncomplete;
    }
}
