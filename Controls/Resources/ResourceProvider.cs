using System.Threading;
using System.Threading.Tasks;

namespace Std.Html.Controls.Resources;

/// <summary>
/// Supplies the files that a message refers to. The controls never load anything themselves, so the host can block files, find
/// them in the message, or download them.
/// </summary>
/// <remarks>
/// Every file from the internet tells the sender that somebody reads the message. Fonts are also read by native code in the
/// process of the host, so a host should only load them if it trusts the sender.
/// </remarks>
public abstract class ResourceProvider
{
    /// <summary>Loads a file. The message is already visible at this time, and changes when the file arrives.</summary>
    /// <param name="request">
    /// The file that the message needs. Each address appears only once for a message, and again after
    /// <see cref="Messages.MessageControl.ReloadResources" /> if the file was not available.
    /// </param>
    /// <param name="cancellationToken">Cancels the request if the control displays another message.</param>
    /// <returns>
    /// The file, or null if it is not available. For an image that the host could download later, the result is
    /// <see cref="ResourceContent.NotDownloaded" />.
    /// </returns>
    public abstract Task<ResourceContent?> Load(ResourceRequest request, CancellationToken cancellationToken);
}
