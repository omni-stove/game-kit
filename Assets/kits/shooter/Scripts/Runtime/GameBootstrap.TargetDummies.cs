using System.Collections.Generic;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    public sealed partial class GameBootstrap
    {
        public static string TargetDummyName(int index)
        {
            return TargetDummyNamePrefix + (index + 1);
        }

        // 既定の数と距離 (DefaultTargetDummyCount・DefaultTargetDummyDistance) での並び。シーンを組む側が、欄を変えていない標的の位置を避けるのに使う。
        public static Vector3[] TargetDummyPositions(Vector3 playerFeet, Quaternion playerRotation)
        {
            return TargetDummyPositions(playerFeet, playerRotation, DefaultTargetDummyCount, DefaultTargetDummyDistance);
        }

        public static Vector3[] TargetDummyPositions(Vector3 playerFeet, Quaternion playerRotation, int count, float distance)
        {
            ValidateTargetDummyCount(count, nameof(count));
            ValidateNonNegativeFinite(distance, nameof(distance));
            var forward = HorizontalForward(playerRotation);
            var right = Vector3.Cross(Vector3.up, forward);

            var offsets = LineLayout.CenteredOffsets(count, TargetDummySpacing);
            var positions = new Vector3[offsets.Length];
            for (var i = 0; i < offsets.Length; i++)
            {
                positions[i] = playerFeet + (forward * distance) + (right * offsets[i]);
            }

            return positions;
        }
        private static Vector3 HorizontalForward(Quaternion rotation)
        {
            // 水平に取るのは、プレイヤーが傾いていても標的が宙に浮いたり埋まったりしないようにするため。
            var forward = Vector3.ProjectOnPlane(rotation * Vector3.forward, Vector3.up);
            return forward.sqrMagnitude > 1e-6f ? forward.normalized : Vector3.forward;
        }

        private static GameObject CreateTargetDummies(
            Transform player, float playerHeight, TargetDummyLayout layout, GameObject visualPrefab, out TargetDummy[] dummies)
        {
            var feet = player.position + (Vector3.down * (playerHeight / 2f));
            var positions = TargetDummyPositions(feet, player.rotation, layout.Count, layout.Distance);

            // 標的はプレイヤーの方を向かせる (並べた方向の逆)。
            var facing = Quaternion.LookRotation(-HorizontalForward(player.rotation), Vector3.up);

            var root = new GameObject(TargetsName);
            try
            {
                dummies = new TargetDummy[positions.Length];
                for (var i = 0; i < positions.Length; i++)
                {
                    dummies[i] = TargetDummy.Create(
                        TargetDummyName(i), positions[i], facing, root.transform, layout.MaxHealth, layout.RespawnDelay, visualPrefab);
                }
            }
            catch
            {
                DestroySafely(root);
                throw;
            }

            return root;
        }

        private readonly struct TargetDummyLayout
        {
            public TargetDummyLayout(int count, float distance, int maxHealth, float respawnDelay)
            {
                Count = count;
                Distance = distance;
                MaxHealth = maxHealth;
                RespawnDelay = respawnDelay;
            }

            public int Count { get; }

            public float Distance { get; }

            public int MaxHealth { get; }

            public float RespawnDelay { get; }
        }

        private static void BindDeathBodies(IReadOnlyList<TargetDummy> dummies, GameRules rules)
        {
            var targets = new List<Damageable>(dummies.Count);
            foreach (var dummy in dummies)
            {
                if (dummy != null)
                {
                    targets.Add(dummy.Damageable);
                }
            }

            DeathBodyPresenter.BindAll(targets, rules.DeathBody);
        }

        private static void ApplyZoneDamage(IReadOnlyList<TargetDummy> dummies, GameRules rules)
        {
            foreach (var dummy in dummies)
            {
                if (dummy != null && dummy.Damageable != null)
                {
                    dummy.Damageable.ApplyRules(rules);
                }
            }
        }
    }
}
