using System;
using System.Threading.Tasks;
using Std.Html.Controls.Printing;
using Std.Html.Controls.Tests;
using Std.Html.Controls.Viewer;
using Xunit;

[assembly: AssemblyFixture(typeof(ApplicationFixture))]

namespace Std.Html.Controls.Tests;

// Creates the first control before all tests. Avalonia registers its properties then, which must not happen on two threads at the same time.
public sealed class ApplicationFixture : IAsyncLifetime
{
    public async ValueTask InitializeAsync()
    {
        await TestApplication.Run(static async () =>
        {
            GC.KeepAlive(new HtmlViewer());

            // The name of the default font is only available while the application runs. The tests for printing need it at other times as well.
            await PaginatedDocument.Create(new PrintableDocument("<p>text</p>"), new PrintOptions(), TestContext.Current.CancellationToken);
        });
    }

    public ValueTask DisposeAsync()
    {
        return ValueTask.CompletedTask;
    }
}
