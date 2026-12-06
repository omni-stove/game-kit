using System;
using System.Numerics;

namespace Platformer.Core
{
    // 箱の当たりと速さを持ち、格子にぶつかった軸の速さを止める。どう速さを決めるかは持ち主 (Player など) が決める。
    public sealed class Body
    {
        public Body(Box box)
        {
            Box = box;
        }

        public Box Box { get; private set; }

        public Vector2 Velocity { get; set; }

        // 最後に動かしたときに触れた面。
        public Contact Contacts { get; private set; }

        public Vector2 Feet => new Vector2(Box.Left + (Box.Width / 2f), Box.Bottom);

        public bool Touches(Contact contact)
        {
            return (Contacts & contact) != 0;
        }

        public void Place(Vector2 feet)
        {
            Box = Box.FromFeet(feet, Box.Width, Box.Height);
            Velocity = Vector2.Zero;
            Contacts = Contact.None;
        }

        // 速さではなく道のりで受けるのは、重力の下の動きを刻みの中で正しく積むため (速さ × 刻みでは最高点がずれる)。
        public void Move(TileGrid grid, float dx, float dy)
        {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            Box = TileCollision.Move(grid, Box, dx, dy, out var contacts);
            Contacts = contacts;

            var velocity = Velocity;
            if (((contacts & Contact.WallLeft) != 0 && velocity.X < 0f) || ((contacts & Contact.WallRight) != 0 && velocity.X > 0f))
            {
                velocity.X = 0f;
            }

            if (((contacts & Contact.Ground) != 0 && velocity.Y < 0f) || ((contacts & Contact.Ceiling) != 0 && velocity.Y > 0f))
            {
                velocity.Y = 0f;
            }

            Velocity = velocity;
        }
    }
}
