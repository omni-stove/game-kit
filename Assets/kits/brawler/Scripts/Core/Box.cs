namespace Brawler.Core
{
    // 横 (x) と高さ (y) の箱。奥行き (z) は箱にせず Tuning.WithinHitDepth で比べる (帯の上で前後に並ぶ者を、見た目の重なりではなく決まった幅で当てるため)。
    public readonly struct Box
    {
        public Box(float minX, float maxX, float minY, float maxY)
        {
            MinX = minX;
            MaxX = maxX;
            MinY = minY;
            MaxY = maxY;
        }

        public float MinX { get; }

        public float MaxX { get; }

        public float MinY { get; }

        public float MaxY { get; }

        public static Box OfMove(Fighter attacker, MoveSpec move)
        {
            var centerX = attacker.X + (attacker.Facing * move.BoxX);
            var bottom = attacker.Y + move.BoxY;
            return new Box(centerX - (move.BoxWidth / 2f), centerX + (move.BoxWidth / 2f), bottom, bottom + move.BoxHeight);
        }

        public static Box OfBody(Fighter fighter, Tuning tuning)
        {
            return new Box(fighter.X - (tuning.BodyWidth / 2f), fighter.X + (tuning.BodyWidth / 2f), fighter.Y, fighter.Y + tuning.BodyHeight);
        }

        // <= で比べると、箱の端がちょうど体の端に届くだけで当たってしまうので < で比べる。
        public bool Overlaps(Box other)
        {
            return MinX < other.MaxX && other.MinX < MaxX && MinY < other.MaxY && other.MinY < MaxY;
        }
    }
}
