using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace TopDown.Core
{
    public sealed class TopDownRoomSpec
    {
        public TopDownRoomSpec(string id, float width, float length, IEnumerable<TopDownRoomEnemy> enemies)
        {
            Id = SpecGuard.ReferenceId(id);
            if (Id.Length == 0)
            {
                throw new ArgumentException("id must not be empty", nameof(id));
            }

            Width = SpecGuard.PositiveFinite(width, nameof(width));
            Length = SpecGuard.PositiveFinite(length, nameof(length));

            var list = new List<TopDownRoomEnemy>();
            foreach (var enemy in enemies ?? Array.Empty<TopDownRoomEnemy>())
            {
                if (enemy == null)
                {
                    throw new ArgumentException("enemies must not contain null", nameof(enemies));
                }

                // 縁ちょうどに置くと壁に埋まって動けないので、内側だけを受け付ける。
                if (!(Math.Abs(enemy.Position.X) < Width * 0.5f) || !(Math.Abs(enemy.Position.Y) < Length * 0.5f))
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(enemies), enemy.Position, "an enemy of room '" + Id + "' is not inside the room (" + Width + " x " + Length + " around its center)");
                }

                list.Add(enemy);
            }

            Enemies = new ReadOnlyCollection<TopDownRoomEnemy>(list);
        }

        public string Id { get; }

        // 横 (x) の幅。
        public float Width { get; }

        // 奥 (z) の長さ。部屋は奥へ順に並ぶ。
        public float Length { get; }

        public IReadOnlyList<TopDownRoomEnemy> Enemies { get; }
    }
}
