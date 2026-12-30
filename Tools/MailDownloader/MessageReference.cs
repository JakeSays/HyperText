using MailKit;

namespace HyperText.MailDownloader;

internal sealed class MessageReference
{
    public string FolderName { get; }

    public UniqueId UniqueId { get; }

    // Stays the same between runs and is different for every message.
    public string Name { get; }

    public long Size { get; }

    public MessageReference(string folderName, UniqueId uniqueId, string name, long size)
    {
        FolderName = folderName;
        UniqueId = uniqueId;
        Name = name;
        Size = size;
    }
}
