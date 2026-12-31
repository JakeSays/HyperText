using System;
using System.Collections.Generic;
using HyperText.Dom.Elements;

namespace HyperText.Dom.CustomElements;

// What an element has after it was found to be a custom one.
internal sealed class CustomElementData
{
    public CustomElementState State { get; set; }

    public CustomElementDefinition? Definition { get; set; }

    public CustomElement? Behavior { get; set; }

    public ElementInternals? Internals { get; set; }

    // The calls that wait for the end of the current operation. Each element has its own queue, so
    // that a call never comes before an older one of the same element.
    public Queue<Action> Reactions { get; } = [];

    // The values of the last calls that informed the behavior about the form
    public FormElement? ReportedForm { get; set; }

    public bool IsReportedDisabled { get; set; }
}
