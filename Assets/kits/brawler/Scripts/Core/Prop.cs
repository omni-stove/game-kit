namespace Brawler.Core
{
    // 壊せる物は Brawl の者に入れない。入れると技で吹き飛んで道を転がり、敵の技にも当たってしまうため。
    public sealed class Prop
    {
        internal Prop(PropSpec spec, int section)
        {
            Spec = spec;
            Section = section;
            Health = spec.Health;
        }

        public PropSpec Spec { get; }

        public int Section { get; }

        public int Health { get; internal set; }

        public bool IsBroken => Health <= 0;

        // 1 つの技の持続の間に何度も当たらないよう、最後に当たった技を覚え、技の持続が切れたら忘れる。
        internal MoveSpec StruckBy { get; set; }
    }
}
