namespace HyperText.Dom.Elements;

public sealed partial class MarqueeElement
{
    private const int EndlessLoop = -1;

    /// <summary>
    /// How often the text moves, from the <c>loop</c> attribute. The value -1 means that it never
    /// stops. Setting another value below 1 does nothing.
    /// </summary>
    public int LoopCount
    {
        get
        {
            var count = GetInteger(HtmlAttribute.Loop, EndlessLoop);
            return count > 0
                ? count
                : EndlessLoop;
        }

        set
        {
            if (value != LoopCount && value is > 0 or EndlessLoop)
            {
                SetInteger(HtmlAttribute.Loop, value);
            }
        }
    }
}
