using System;

namespace HyperText.Painting.Images;

// Plays an image that moves. The thread of the user interface decides what the image looks like,
// and the one that draws the page uses it.
internal abstract class ImageAnimation
{
    // When "Update" has something to do again, or null if it depends on an event or on the user
    public TimeSpan? NextUpdate { get; protected set; }

    // The image is visible again, so "Update" has something to do. This happens on the thread that
    // draws.
    public event Action? Appeared;

    // Continues with the next picture if it is time for that. If the loop count is null, that of
    // the file applies. The result is true if the image looks different now.
    public abstract bool Update(TimeSpan now, bool playsAutomatically, int? loopCount);

    public abstract bool IsPlaying(bool playsAutomatically, int? loopCount);

    // The user starts or stops this image. After its end, it starts again. The result is true if it
    // looks different now.
    public abstract bool Choose(bool isPlaying, int? loopCount);

    // The settings have changed, and they apply to all images.
    public abstract void ForgetUserChoice();

    // The user has clicked the image. It stops, or it plays again. The result is true if it looks
    // different now.
    public bool Toggle(bool playsAutomatically, int? loopCount)
    {
        return Choose(!IsPlaying(playsAutomatically, loopCount), loopCount);
    }

    protected void NotifyAppeared()
    {
        Appeared?.Invoke();
    }
}
