using System;
using System.Numerics;
using GameKit.World;

namespace Platformer.Core
{
    // 箱の当たりと速さを持ち、格子にぶつかった軸の速さを止める。どう速さを決めるかは持ち主 (Player など) が決める。
    public sealed class Body
    {
        public Body(Aabb2 box)
        {
            Box = box;
        }

        public Aabb2 Box { get; private set; }

        public Vector2 Velocity { get; set; }

        // 最後に動かしたときに触れた面。
        public BoxContacts Contacts { get; private set; }

        // 最後に動かしたときに、止めたマスにとげが混じっていたか。
        public bool TouchedSpike { get; private set; }

        public Vector2 Feet => Box.Feet;

        public bool Touches(BoxContacts contact)
        {
            return (Contacts & contact) != 0;
        }

        public void Place(Vector2 feet)
        {
            Box = Aabb2.FromFeet(feet, Box.Width, Box.Height);
            Velocity = Vector2.Zero;
            Contacts = BoxContacts.None;
            TouchedSpike = false;
        }

        // 次に動かすまで、足場に乗っていないものとして扱う。
        public void LeaveGround()
        {
            Contacts &= ~BoxContacts.Below;
        }

        // 速さではなく道のりで受けるのは、重力の下の動きを刻みの中で正しく積むため (速さ × 刻みでは最高点がずれる)。
        public void Move(TileGrid grid, float dx, float dy)
        {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            Box = TileCollision.Move(grid, Box, dx, dy, out var contacts, out var spike);
            Contacts = contacts;
            TouchedSpike = spike;

            var velocity = Velocity;
            if (((contacts & BoxContacts.Left) != 0 && velocity.X < 0f) || ((contacts & BoxContacts.Right) != 0 && velocity.X > 0f))
            {
                velocity.X = 0f;
            }

            if (((contacts & BoxContacts.Below) != 0 && velocity.Y < 0f) || ((contacts & BoxContacts.Above) != 0 && velocity.Y > 0f))
            {
                velocity.Y = 0f;
            }

            Velocity = velocity;
        }
    }
}
