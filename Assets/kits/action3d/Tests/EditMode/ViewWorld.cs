using Action3D.Core;
using GameKit.World;
using UnityEngine;
using Vector3 = System.Numerics.Vector3;

namespace Action3D.Tests
{
    // 見た目のテストで使う、置く物を 1 つずつ全部持つハブ。床の上面は y = 0 で、自機は原点から始める。
    internal static class ViewWorld
    {
        public const string HubId = "hub";
        public const string StageVisualId = "stage.test";
        public const string WalkerVisualId = "enemy.walker";
        public const string SpinyVisualId = "enemy.spiny";

        public static readonly Aabb3 Floor = new Aabb3(new Vector3(-20f, -1f, -20f), new Vector3(20f, 0f, 20f));
        public static readonly Aabb3 Crate = new Aabb3(new Vector3(4f, 0f, 4f), new Vector3(6f, 2f, 6f));
        public static readonly Aabb3 DoorArea = new Aabb3(new Vector3(-1f, 0f, 15f), new Vector3(1f, 3f, 16f));
        public static readonly Aabb3 CheckpointArea = new Aabb3(new Vector3(-2f, 0f, 8f), new Vector3(2f, 3f, 9f));
        public static readonly Vector3 LiftStart = new Vector3(-6f, 1f, 6f);
        public static readonly Vector3 LiftSize = new Vector3(2f, 0.5f, 2f);
        public static readonly PickupSpec FirstStar = new PickupSpec("star.1", new Vector3(10f, 1f, 10f));
        public static readonly PickupSpec SecondStar = new PickupSpec("star.2", new Vector3(-10f, 1f, 10f));
        public static readonly PickupSpec FirstCoin = new PickupSpec("coin.1", new Vector3(3f, 1f, -3f));
        public static readonly PickupSpec SecondCoin = new PickupSpec("coin.2", new Vector3(-3f, 1f, -3f));
        public static readonly Vector3 WalkerAt = new Vector3(-8f, 0f, -8f);
        public static readonly Vector3 SpinyAt = new Vector3(8f, 0f, -8f);

        public static Content Content()
        {
            return Content(Spec.Default);
        }

        public static Content Content(Spec spec)
        {
            var hub = new StageSpec(
                HubId,
                Vector3.Zero,
                blocks: new[] { Floor, Crate },
                platforms: new[] { new PlatformSpec("lift", LiftSize, new[] { LiftStart, LiftStart + new Vector3(0f, 3f, 0f) }, 1f) },
                checkpoints: new[] { new Checkpoint("checkpoint", CheckpointArea, new Vector3(0f, 0f, 9.5f)) },
                stars: new[] { FirstStar, SecondStar },
                coins: new[] { FirstCoin, SecondCoin },
                enemies: new[]
                {
                    new PlacedEnemySpec("walker.1", EnemyCatalog.WalkerId, WalkerAt, new[] { WalkerAt + new Vector3(4f, 0f, 0f) }),
                    new PlacedEnemySpec("spiny.1", EnemyCatalog.SpinyId, SpinyAt, new[] { SpinyAt + new Vector3(4f, 0f, 0f) }),
                },
                doors: new[] { new DoorSpec("door.self", HubId, 1, DoorArea) },
                visualId: StageVisualId);
            return new Content(spec, EnemyCatalog.Default, new WorldSpec(HubId, new[] { hub }));
        }

        // 足元を置いて 1 刻みぶん進める。コインや星に体を重ねるのに使う。
        public static void PlaceAndStep(Game game, Vector3 feet)
        {
            game.Player.Place(feet);
            game.Step(InputFrame.None);
        }

        public static GameObject Prefab(string name, string markerName)
        {
            var prefab = new GameObject(name);
            new GameObject(markerName).transform.SetParent(prefab.transform, false);
            return prefab;
        }
    }
}
