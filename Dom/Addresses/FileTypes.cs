// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;

namespace HyperText.Dom.Addresses;

// The media types of files, and the usual ends of their names. The system is not involved, so the results are the same everywhere.
internal static class FileTypes
{
    // The first entry with an extension counts. All extensions of a type also count for a filter such as "image/*".
    private static readonly ImmutableArray<FileType> Types =
    [
        new("video/webm", "webm"),
        new("audio/mpeg", "mp3"),
        new("application/wasm", "wasm"),
        new("application/x-chrome-extension", "crx"),
        new("application/xhtml+xml", "xhtml", "xht", "xhtm"),
        new("audio/flac", "flac"),
        new("audio/matroska", "mka"),
        new("audio/mp3", "mp3"),
        new("audio/ogg", "ogg", "oga", "opus"),
        new("audio/wav", "wav"),
        new("audio/webm", "webm"),
        new("audio/x-m4a", "m4a"),
        new("image/avif", "avif"),
        new("image/gif", "gif"),
        new("image/jpeg", "jpeg", "jpg", "jpe"),
        new("image/jxl", "jxl"),
        new("image/png", "png"),
        new("image/apng", "png", "apng"),
        new("image/svg+xml", "svg", "svgz"),
        new("image/webp", "webp"),
        new("multipart/related", "mht", "mhtml"),
        new("text/css", "css"),
        new("text/html", "html", "htm", "shtml", "shtm"),
        new("text/javascript", "js", "mjs"),
        new("text/xml", "xml"),
        new("video/matroska", "mkv"),
        new("video/mp4", "mp4", "m4v"),
        new("video/ogg", "ogv", "ogm"),
        new("text/csv", "csv"),
        new("image/x-icon", "ico"),
        new("application/epub+zip", "epub"),
        new("application/font-woff", "woff"),
        new("application/gzip", "gz", "tgz"),
        new("application/javascript", "js"),
        new("application/json", "json"),
        new("application/msword", "doc", "dot"),
        new("application/octet-stream", "bin", "exe", "com"),
        new("application/pdf", "pdf"),
        new("application/pkcs7-mime", "p7m", "p7c", "p7z"),
        new("application/pkcs7-signature", "p7s"),
        new("application/postscript", "ps", "eps", "ai"),
        new("application/rdf+xml", "rdf"),
        new("application/rss+xml", "rss"),
        new("application/rtf", "rtf"),
        new("application/vnd.android.package-archive", "apk"),
        new("application/vnd.mozilla.xul+xml", "xul"),
        new("application/vnd.ms-excel", "xls"),
        new("application/vnd.ms-powerpoint", "ppt"),
        new("application/vnd.openxmlformats-officedocument.presentationml.presentation", "pptx"),
        new("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "xlsx"),
        new("application/vnd.openxmlformats-officedocument.wordprocessingml.document", "docx"),
        new("application/x-gzip", "gz", "tgz"),
        new("application/x-mpegurl", "m3u8"),
        new("application/x-pkcs12", "p12", "pfx"),
        new("application/x-shockwave-flash", "swf", "swl"),
        new("application/x-tar", "tar"),
        new("application/x-x509-ca-cert", "cer", "crt"),
        new("application/zip", "zip"),
        new("audio/webm", "weba"),
        new("image/bmp", "bmp"),
        new("image/jpeg", "jfif", "pjpeg", "pjp"),
        new("image/tiff", "tiff", "tif"),
        new("image/vnd.microsoft.icon", "ico"),
        new("image/x-png", "png"),
        new("image/x-xbitmap", "xbm"),
        new("message/rfc822", "eml"),
        new("text/calendar", "ics"),
        new("text/html", "ehtml"),
        new("text/markdown", "md"),
        new("text/plain", "txt", "text"),
        new("text/vtt", "vtt"),
        new("text/x-sh", "sh"),
        new("text/xml", "xsl", "xbl", "xslt"),
        new("video/mpeg", "mpeg", "mpg", "mpe"),

        // Chromium gets these from the system.
        new("font/otf", "otf"),
        new("font/ttf", "ttf"),
        new("font/woff2", "woff2"),
        new("image/heic", "heic"),
        new("image/heif", "heif"),
        new("video/quicktime", "mov"),
        new("video/x-ms-wmv", "wmv"),
        new("video/avi", "avi"),
        new("application/vnd.oasis.opendocument.text", "odt"),
        new("application/vnd.oasis.opendocument.spreadsheet", "ods"),
        new("application/vnd.oasis.opendocument.presentation", "odp"),
    ];

    // Returns an empty string if the name does not end with a known extension.
    public static string FindMediaType(string fileName)
    {
        var extension = Path.GetExtension(fileName);
        if (extension.Length <= 1)
        {
            return "";
        }

        foreach (var type in Types)
        {
            foreach (var candidate in type.Extensions)
            {
                if (extension.AsSpan(1).Equals(candidate, StringComparison.OrdinalIgnoreCase))
                {
                    return type.Name;
                }
            }
        }

        return "";
    }

    // The type of the file that an address probably leads to, or an empty string. The server could tell another one. The address can be incomplete.
    public static string FindAddressType(string address)
    {
        if (DataAddress.IsData(address))
        {
            return DataAddress.FindMediaType(address);
        }

        var path = WebAddress.Parse(address)?.PathName;
        if (path is null)
        {
            var end = address.IndexOfAny(['?', '#']);
            path = end < 0
                ? address
                : address[..end];
        }

        return FindMediaType(path[(path.LastIndexOf('/') + 1)..]);
    }

    // Adds the extensions for a media type such as "text/html", or for a group of them such as "image/*".
    public static void AddExtensions(string mediaType, HashSet<string> extensions)
    {
        const string GroupEnd = "/*";
        var isGroup = mediaType.EndsWith(GroupEnd, StringComparison.Ordinal);
        foreach (var type in Types)
        {
            var isIncluded = isGroup
                ? type.Name.StartsWith(mediaType[..^1], StringComparison.OrdinalIgnoreCase)
                : type.Name.Equals(mediaType, StringComparison.OrdinalIgnoreCase);
            if (isIncluded)
            {
                extensions.UnionWith(type.Extensions);
            }
        }
    }

    private sealed class FileType
    {
        public string Name { get; }

        public ImmutableArray<string> Extensions { get; }

        public FileType(string name, params ImmutableArray<string> extensions)
        {
            Name = name;
            Extensions = extensions;
        }
    }
}
