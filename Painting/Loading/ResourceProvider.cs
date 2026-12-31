using System;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Layout.Loading;

namespace HyperText.Painting.Loading;

/// <summary>
/// Supplies the files that a document refers to. This library never loads anything itself, so the
/// application can block files, find them in an email message, or download them.
/// </summary>
/// <remarks>
/// The owner of a server can see from each request that somebody is reading the document. Fonts are
/// also read by native code in the process of the application, so it should only load them if it
/// trusts the author.
/// </remarks>
public abstract class ResourceProvider
{
    /// <summary>
    /// Loads a file. A control already displays the document at this time, and changes the page
    /// when the file arrives.
    /// </summary>
    /// <param name="request">
    /// The file that the document needs. Each URI appears only once for a document, and again after
    /// a call of <c>ReloadResources</c> if the file was not available.
    /// </param>
    /// <param name="cancellationToken">
    /// Cancels the request, for example if the control displays another document.
    /// </param>
    /// <returns>
    /// The file, or null if it is not available. For an image that the application could download
    /// later, the result is <see cref="ResourceContent.NotDownloaded" />.
    /// </returns>
    public abstract Task<ResourceContent?> Load(ResourceRequest request, CancellationToken cancellationToken);

    // The code of the application can fail for many reasons, for example if the network is missing.
    // The document then lacks the file. Only images have a placeholder, so all other files are
    // either there or missing.
    internal async Task<ResourceContent?> LoadSafely(ResourceRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var content = await Load(request, cancellationToken);
            return content == ResourceContent.NotDownloaded && request.Kind is not ResourceKind.Image
                ? null
                : content;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return null;
        }
    }
}
