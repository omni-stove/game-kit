namespace Rpg.Core
{
    // 歩いている NPC の今の位置。マップに入るたびに置いた場所から始め直し、保存には載せない。
    public sealed class FieldNpc
    {
        internal FieldNpc(FieldNpcSpec spec)
        {
            Spec = spec;
            X = spec.X;
            Y = spec.Y;
            Facing = spec.Facing;
        }

        public FieldNpcSpec Spec { get; }

        public string Id => Spec.Id;

        public int X { get; internal set; }

        public int Y { get; internal set; }

        public FieldDirection Facing { get; internal set; }

        // 次に歩く道の番号。ふさがれて歩けなかった歩は飛ばさず、次の番にもう一度試す。
        public int RouteIndex { get; internal set; }

        internal float Elapsed { get; set; }
    }
}
