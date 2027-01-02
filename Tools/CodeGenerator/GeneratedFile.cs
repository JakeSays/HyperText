using System;
using System.Text;

namespace HyperText.CodeGenerator;

/// <summary>A file with C# code.</summary>
public sealed class GeneratedFile : GeneratedOutput
{
    /// <summary>The code.</summary>
    public string Text { get; }

    /// <summary>Creates a file.</summary>
    /// <param name="path">The path relative to the repository, with forward slashes.</param>
    /// <param name="text">The code.</param>
    public GeneratedFile(string path, string text)
        : base(path)
    {
        Text = text;
    }

    /// <summary>Checks whether an existing file contains the same code.</summary>
    /// <param name="content">The bytes of the existing file.</param>
    /// <returns>True if all bytes are equal.</returns>
    public override bool Matches(byte[] content)
    {
        return content.AsSpan().SequenceEqual(CreateContent());
    }

    /// <summary>Encodes the code in UTF-8.</summary>
    /// <returns>The bytes of the file.</returns>
    public override byte[] CreateContent()
    {
        return Encoding.UTF8.GetBytes(Text);
    }
}
