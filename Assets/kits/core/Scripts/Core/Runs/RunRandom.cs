namespace GameKit.Core
{
    // 部屋と報酬で列を分けるのは、報酬を引いた回数や引き直しで部屋のつながりが変わらないようにするため。
    // どの値も種と層 (報酬なら引いた回数) から直に決め、前に引いた値を引き継がないので、途中から読み直しても同じ値になる。
    internal static class RunRandom
    {
        public const ulong WidthStream = 0x52554E5749445448UL;
        public const ulong KindStream = 0x52554E4B494E4453UL;
        public const ulong LinkStream = 0x52554E4C494E4B53UL;
        public const ulong RewardStream = 0x52554E5245574152UL;

        // u は [0, 1) なので count 未満に収まるが、丸めで count に届く場合に備えて上を抑える。
        public static int Below(int count, double u)
        {
            var index = (int)(u * count);
            return index >= count ? count - 1 : index;
        }
    }
}
