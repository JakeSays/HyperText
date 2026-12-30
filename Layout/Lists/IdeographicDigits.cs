namespace HyperText.Layout.Lists;

// The characters for one of the Chinese or Korean ways to write numbers.
internal sealed class IdeographicDigits
{
    public static readonly IdeographicDigits SimplifiedChineseInformal = new("零一二三四五六七八九", "十百千", "万亿", false, true);
    public static readonly IdeographicDigits SimplifiedChineseFormal = new("零壹贰叁肆伍陆柒捌玖", "拾佰仟", "万亿", false, false);
    public static readonly IdeographicDigits TraditionalChineseInformal = new("零一二三四五六七八九", "十百千", "萬億", false, true);
    public static readonly IdeographicDigits TraditionalChineseFormal = new("零壹貳參肆伍陸柒捌玖", "拾佰仟", "萬億", false, false);
    public static readonly IdeographicDigits KoreanHangulFormal = new("영일이삼사오육칠팔구", "십백천", "만억", true, false);
    public static readonly IdeographicDigits KoreanHanjaInformal = new("零一二三四五六七八九", "十百千", "萬億", true, true);
    public static readonly IdeographicDigits KoreanHanjaFormal = new("零壹貳參四五六七八九", "拾百仟", "萬億", true, false);

    // The numbers from zero to nine
    public string Digits { get; }

    // The marks for ten, a hundred and a thousand
    public string DigitMarks { get; }

    // The marks for ten thousand and a hundred million
    public string GroupMarks { get; }

    public bool IsKorean { get; }

    public bool IsInformal { get; }

    private IdeographicDigits(string digits, string digitMarks, string groupMarks, bool isKorean, bool isInformal)
    {
        Digits = digits;
        DigitMarks = digitMarks;
        GroupMarks = groupMarks;
        IsKorean = isKorean;
        IsInformal = isInformal;
    }
}
