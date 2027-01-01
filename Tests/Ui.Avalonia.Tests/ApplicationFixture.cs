using System;
using System.Threading.Tasks;
using HyperText.Ui.Avalonia.Tests;
using HyperText.Ui.Avalonia.Viewer;
using Xunit;

[assembly: AssemblyFixture(typeof(ApplicationFixture))]

namespace HyperText.Ui.Avalonia.Tests;

// Creates the first control before all tests. Avalonia registers its properties then, which must
// not happen on two threads at the same time.
public sealed class ApplicationFixture : IAsyncLifetime
{
    public async ValueTask InitializeAsync()
    {
        await TestApplication.Run(static () =>
        {
            GC.KeepAlive(new HtmlViewer());
            return Task.CompletedTask;
        });
    }

    public ValueTask DisposeAsync()
    {
        return ValueTask.CompletedTask;
    }
}
