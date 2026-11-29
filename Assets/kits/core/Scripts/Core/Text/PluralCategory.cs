namespace GameKit.Core
{
    // 並びは規則を試す順 (CLDR の zero, one, two, few, many, other)。Other はどの規則にも合わないときの形なので最後に置く。
    public enum PluralCategory
    {
        Zero,
        One,
        Two,
        Few,
        Many,
        Other,
    }
}
