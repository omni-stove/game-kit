namespace GameKit.Core
{
    public enum StatModifierKind
    {
        Flat,

        // 割合どうしを掛け合わせずに足してから掛けるのは、+20% を 2 つ重ねて +44% にせず +40% にするため。0.2 が +20%。
        PercentAdd,

        Multiply,
    }
}
