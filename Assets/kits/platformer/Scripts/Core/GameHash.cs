using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace Platformer.Core
{
    // 記録と再生の終わりが同じ進行になったかを比べる値。体の位置と速さは丸めずにビットのまま混ぜ、わずかなずれも見逃さない。
    public static class GameHash
    {
        public static StateHash Of(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var hash = StateHash.Empty
                .Add(game.Room.Id)
                .Add((int)game.Outcome);

            var player = game.Player;
            hash = Add(hash, player.Body.Feet);
            hash = Add(hash, player.Body.Velocity);
            hash = hash.Add(player.Facing).Add(player.Dashing).Add(player.AirJumpsLeft);
            hash = hash.Add(game.Health.Current).Add(game.Health.Max);

            // AbilitySet の並びは足した順に頼れない HashSet なので、並べ直して混ぜる。
            var abilities = new List<string>(player.Abilities.Ids);
            abilities.Sort(StringComparer.Ordinal);
            hash = hash.Add(abilities.Count);
            foreach (var ability in abilities)
            {
                hash = hash.Add(ability);
            }

            // 取った物はマップに書いた順で見る。Game の中の集まりの並びに頼らないため。
            foreach (var room in game.Map.Rooms)
            {
                foreach (var pickup in room.Pickups)
                {
                    hash = hash.Add(game.IsTaken(pickup.Id));
                }
            }

            hash = hash.Add(game.Enemies.Count);
            foreach (var enemy in game.Enemies)
            {
                hash = hash.Add(enemy.Index).Add(enemy.Spec.Id).Add(enemy.Health.Current).Add(enemy.Facing);
                hash = Add(hash, enemy.Body.Feet);
                hash = Add(hash, enemy.Body.Velocity);
            }

            return hash;
        }

        // 読んだ JSON の文から作る。調整や部屋が変わった記録を、同じ入力でも同じ進みにならないものとして再生しないため。
        // 書いていないファイル (null) と空の文は別の値にする。
        public static ulong Content(IEnumerable<string> texts)
        {
            if (texts == null)
            {
                throw new ArgumentNullException(nameof(texts));
            }

            var hash = StateHash.Empty;
            foreach (var text in texts)
            {
                hash = hash.Add(text);
            }

            return hash.Value;
        }

        private static StateHash Add(StateHash hash, Vector2 value)
        {
            return hash.Add(value.X).Add(value.Y);
        }
    }
}
