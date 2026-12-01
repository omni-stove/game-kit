namespace GameKit.Core
{
    public readonly struct FootGroundPose
    {
        public FootGroundPose(FootGroundTarget left, FootGroundTarget right, float pelvisDrop)
        {
            Left = left;
            Right = right;
            PelvisDrop = pelvisDrop;
        }

        public FootGroundTarget Left { get; }

        public FootGroundTarget Right { get; }

        public float PelvisDrop { get; }
    }
}
