using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HyperText.Ui.Avalonia.Hosting;
using HyperText.Ui.Common.Input;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Hosting;

public sealed class PointerShapesTests
{
    [Fact]
    public Task EveryShapeHasPointer()
    {
        return TestApplication.Run(static () =>
        {
            var names = new HashSet<string>();
            foreach (var shape in Enum.GetValues<PointerShape>())
            {
                var cursor = PointerShapes.Find(shape);
                Assert.Same(cursor, PointerShapes.Find(shape));
                names.Add(cursor.ToString());
            }

            Assert.Contains("Hand", names);
            Assert.Contains("SizeWestEast", names);
            return Task.CompletedTask;
        });
    }
}
