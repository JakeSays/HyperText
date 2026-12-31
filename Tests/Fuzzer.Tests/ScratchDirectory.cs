using System;
using System.IO;

namespace HyperText.Fuzzer.Tests;

// A new empty directory next to the test program. It is deleted with everything in it at the end of
// a test.
public sealed class ScratchDirectory : IDisposable
{
    public string Path { get; }

    public ScratchDirectory()
    {
        var name = Guid.NewGuid().ToString("N");
        Path = System.IO.Path.Combine(AppContext.BaseDirectory, "scratch", name);
        Directory.CreateDirectory(Path);
    }

    public void AddFile(string relativePath, string text)
    {
        var path = System.IO.Path.Combine(Path, relativePath);
        var directory = System.IO.Path.GetDirectoryName(path);
        Directory.CreateDirectory(directory!);
        File.WriteAllText(path, text);
    }

    public void Dispose()
    {
        Directory.Delete(Path, true);
    }
}
