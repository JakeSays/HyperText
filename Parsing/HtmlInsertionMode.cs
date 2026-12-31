namespace HyperText.Parsing;

// The state of the tree builder. The HTML Standard describes each mode under "tree construction".
internal enum HtmlInsertionMode
{
    Initial,
    BeforeHtml,
    BeforeHead,
    InHead,
    InHeadNoscript,
    AfterHead,
    InTemplateContents,
    InBody,

    // The content of an element such as <title> or <style>, which cannot contain tags.
    Text,

    InTable,

    // Text directly inside of a table. It is collected first, because white space stays there and
    // other text does not.
    InTableText,

    InCaption,
    InColumnGroup,
    InTableBody,
    InRow,
    InCell,
    AfterBody,
    InFrameset,
    AfterFrameset,
    AfterAfterBody,
    AfterAfterFrameset,
}
