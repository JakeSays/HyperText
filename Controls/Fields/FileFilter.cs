using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Avalonia.Platform.Storage;
using HyperText.Dom.Uris;

namespace HyperText.Controls.Fields;

// Which files the dialog box displays, from the attribute "accept". The user can always switch to
// all files, as in Chrome.
internal static class FileFilter
{
    private const string AllImages = "image/*";
    private const string AllSounds = "audio/*";
    private const string AllVideos = "video/*";

    // Characters with a special meaning in a pattern
    private const string PatternCharacters = "*?[]{};|/\\";

    // Returns an empty list if the field allows all files.
    public static ImmutableArray<FilePickerFileType> Create(string accept, FieldLabels labels)
    {
        var extensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var mediaTypes = new List<string>();
        var entryCount = 0;
        foreach (var part in accept.Split(','))
        {
            var entry = part.Trim();
            var previousCount = extensions.Count + mediaTypes.Count;
            if (entry.StartsWith('.') && entry.Length > 1 && !entry.AsSpan().ContainsAny(PatternCharacters))
            {
                extensions.Add(entry[1..]);
            }
            else if (entry.Contains('/') && entry is not "*/*")
            {
                mediaTypes.Add(entry);
                FileTypes.AddExtensions(entry, extensions);
            }

            if (extensions.Count + mediaTypes.Count > previousCount)
            {
                entryCount++;
            }
        }

        // Most systems only filter by extensions, so a filter that lacks them would hide
        // everything.
        if (extensions.Count == 0)
        {
            return [];
        }

        var name = entryCount == 1 && mediaTypes.Count == 1
            ? FindName(mediaTypes[0], labels)
            : labels.AcceptedFiles;
        var accepted = new FilePickerFileType(name)
        {
            Patterns = CreatePatterns(extensions),
            MimeTypes = mediaTypes.Count == entryCount
                ? mediaTypes
                : null,
        };
        var all = new FilePickerFileType(labels.AllFiles)
        {
            Patterns = FilePickerFileTypes.All.Patterns,
            MimeTypes = FilePickerFileTypes.All.MimeTypes,
            AppleUniformTypeIdentifiers = FilePickerFileTypes.All.AppleUniformTypeIdentifiers,
        };
        return [accepted, all];
    }

    private static string FindName(string mediaType, FieldLabels labels)
    {
        return mediaType.ToLowerInvariant() switch
        {
            AllImages => labels.ImageFiles,
            AllSounds => labels.AudioFiles,
            AllVideos => labels.VideoFiles,
            _ => labels.AcceptedFiles,
        };
    }

    // Linux distinguishes uppercase and lowercase letters, and cameras often use uppercase ones.
    private static List<string> CreatePatterns(HashSet<string> extensions)
    {
        var patterns = new List<string>();
        foreach (var extension in extensions.Order(StringComparer.Ordinal))
        {
            patterns.Add($"*.{extension}");
            var uppercaseExtension = extension.ToUpperInvariant();
            if (OperatingSystem.IsLinux() && uppercaseExtension != extension)
            {
                patterns.Add($"*.{uppercaseExtension}");
            }
        }

        return patterns;
    }
}
