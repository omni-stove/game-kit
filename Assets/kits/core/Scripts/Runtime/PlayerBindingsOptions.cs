using System;
using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Runtime
{
    // どのアクションマップのどの割り当てを設定画面に出すかはゲームが決めるので、PlayerBindings.Configure で渡す。
    public sealed class PlayerBindingsOptions
    {
        // Input System の既定のプロジェクト全体のアクション (InputSystem_Actions) がプレイヤーの操作に付ける名前。
        public const string DefaultMapName = "Player";

        public PlayerBindingsOptions(string mapName = DefaultMapName, IReadOnlyList<RebindSlot> slots = null)
        {
            if (string.IsNullOrWhiteSpace(mapName))
            {
                throw new ArgumentException("an action map name such as Player is required", nameof(mapName));
            }

            MapName = mapName.Trim();
            if (slots == null)
            {
                return;
            }

            var copy = new List<RebindSlot>(slots.Count);
            foreach (var slot in slots)
            {
                if (string.IsNullOrWhiteSpace(slot.ActionName))
                {
                    throw new ArgumentException("slots must name an action", nameof(slots));
                }

                if (copy.Contains(slot))
                {
                    throw new ArgumentException("slots contains " + slot + " twice", nameof(slots));
                }

                copy.Add(slot);
            }

            Slots = copy.AsReadOnly();
        }

        public static PlayerBindingsOptions Default { get; } = new PlayerBindingsOptions();

        public string MapName { get; }

        // null なら、アクションマップにあるキーボード・マウスとゲームパッドの割り当てをそのまま並べる。
        public IReadOnlyList<RebindSlot> Slots { get; }
    }
}
