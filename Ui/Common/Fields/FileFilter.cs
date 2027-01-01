using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Dom.Uris;

namespace HyperText.Ui.Common.Fields;

// Which files the dialog box displays. The user can always switch to all files, as in Chrome.
internal sealed class FileFilter
{
    private const string AllImages = "image/*";
    private const string AllSounds = "audio/*";
    private const string AllVideos = "video/*";

    // Characters with a special meaning in a pattern
    private const string PatternCharacters = "*?[]{};|/\\";

    // For the user, for example "Images"
    public string Name { get; }

    // Such as "png"
    public List<string> Extensions { get; }

    // The media types if they cover all of the files, or null if the attribute also contains
    // extensions
    public List<string>? MediaTypes { get; }

    private FileFilter(string name, List<string> extensions, List<string>? mediaTypes)
    {
        Name = name;
        Extensions = extensions;
        MediaTypes = mediaTypes;
    }

    // Returns null if the field allows all files.
    public static FileFilter? Create(string accept, FieldLabels labels)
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
            return null;
        }

        var name = entryCount == 1 && mediaTypes.Count == 1
            ? FindName(mediaTypes[0], labels)
            : labels.AcceptedFiles;
        var completeTypes = mediaTypes.Count == entryCount
            ? mediaTypes
            : null;
        return new FileFilter(name, [.. extensions.Order(StringComparer.Ordinal)], completeTypes);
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
}
