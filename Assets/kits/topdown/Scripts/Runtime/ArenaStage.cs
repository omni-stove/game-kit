using System;
using System.Collections.Generic;
using GameKit.Runtime;
using TopDown.Core;
using UnityEngine;
using Pose = TopDown.Core.Pose;

namespace TopDown.Runtime
{
    // 当たり (Collider) を持たせないのは、当たりと位置の正本を Game (GameKit.World) の 1 か所にするため。
    public sealed class ArenaStage : MonoBehaviour
    {
        public const string StageName = "Stage";
        public const string FloorNamePrefix = "Floor";
        public const string WallNamePrefix = "Wall";
        public const string DoorNamePrefix = "Door";
        public const string PlayerName = "Player";
        public const string EnemyNamePrefix = "Enemy";
        public const string BodyName = "Body";
        public const string BarName = HealthBars.BarName;
        public const string FacingName = "Facing";

        // 仮の形 (StandInShapes) の色。差し替えたプレハブには付けない。
        public static readonly Color FloorColor = new Color(0.42f, 0.45f, 0.5f);
        public static readonly Color WallColor = new Color(0.25f, 0.27f, 0.32f);
        public static readonly Color DoorColor = new Color(0.75f, 0.55f, 0.2f);
        public static readonly Color PlayerColor = new Color(0.2f, 0.55f, 0.95f);
        public static readonly Color DodgeColor = new Color(0.7f, 0.9f, 1f);
        public static readonly Color EnemyColor = new Color(0.85f, 0.3f, 0.25f);
        public static readonly Color WindupColor = new Color(1f, 0.85f, 0.3f);
        public static readonly Color AfflictedColor = new Color(0.55f, 0.85f, 0.35f);
        public static readonly Color BarColor = HealthBars.StandInColor;
        public static readonly Color FacingColor = new Color(1f, 1f, 1f);

        [SerializeField]
        private List<Transform> _floors = new List<Transform>();

        [SerializeField]
        private List<Transform> _walls = new List<Transform>();

        [SerializeField]
        private List<Transform> _doors = new List<Transform>();

        [SerializeField]
        private Transform _player;

        [SerializeField]
        private Transform _playerBar;

        [SerializeField]
        private List<Transform> _enemies = new List<Transform>();

        [SerializeField]
        private List<Transform> _enemyBars = new List<Transform>();

        [SerializeField]
        private List<string> _enemyKinds = new List<string>();

        // 差し替えたプレハブには色を付けないので、仮の形のときだけ入り、ほかは空のまま残る。
        [SerializeField]
        private StandInTint _playerTint;

        [SerializeField]
        private List<StandInTint> _enemyTints = new List<StandInTint>();

        // 差し替えたプレハブが SpriteFlipbook を持つときだけ入り、ほかは空のまま残る。
        [SerializeField]
        private SpriteFlipbook _playerFlipbook;

        [SerializeField]
        private List<SpriteFlipbook> _enemyFlipbooks = new List<SpriteFlipbook>();

        // 体の形 (半径・高さ・差し替えの Id) は作るときに一度だけ決まるので、組んだときの値を控えて Fits で比べる。
        [SerializeField]
        private string _shape;

        // 差し替えのプレハブとマテリアルは作るときに複製して使い、後から入れ替えても組んだ見た目は変わらないので、組んだときの参照を控えて Fits で比べる。
        [SerializeField]
        private List<UnityEngine.Object> _looks = new List<UnityEngine.Object>();

        // 倒れた敵ごとに、dead のクリップを最後に見たときの秒。NaN はまだ倒れていない、無限大は流し終えて消したことを表す。
        private readonly List<float> _dyingSeconds = new List<float>();

        public IReadOnlyList<Transform> Floors => _floors;

        public IReadOnlyList<Transform> Walls => _walls;

        public IReadOnlyList<Transform> Doors => _doors;

        public Transform Player => _player;

        public IReadOnlyList<Transform> Enemies => _enemies;

        public static ArenaStage Create(Game game, Look look)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            look ??= new Look();
            var material = look.Material.Asset;
            var root = new GameObject(StageName);
            var stage = root.AddComponent<ArenaStage>();
            var arena = game.Arena;

            for (var i = 0; i < arena.Floors.Count; i++)
            {
                stage._floors.Add(Block(FloorNamePrefix + i, root.transform, look.Floor.Asset, FloorColor, material));
            }

            for (var i = 0; i < arena.Walls.Count; i++)
            {
                stage._walls.Add(Block(WallNamePrefix + i, root.transform, look.Wall.Asset, WallColor, material));
            }

            for (var i = 0; i < arena.Doors.Count; i++)
            {
                stage._doors.Add(Block(DoorNamePrefix + i, root.transform, look.Door.Asset, DoorColor, material));
            }

            var spec = game.Content.Spec;
            stage._player = Actor(
                PlayerName, root.transform, look.Player.Asset, spec.PlayerRadius, spec.PlayerHeight, PlayerColor, material, out stage._playerTint);
            stage._playerFlipbook = FlipbookOf(stage._player);
            stage._playerBar = HealthBars.Create(stage._player, spec.PlayerHeight, spec.HealthBar, look.HealthBar.Asset, BarColor, material);

            foreach (var enemy in game.Enemies)
            {
                var kind = enemy.Spec;
                var piece = Actor(
                    EnemyNamePrefix + enemy.Index, root.transform, look.EnemyPrefab(kind.VisualId), kind.Radius, kind.Height, EnemyColor, material, out var tint);
                stage._enemies.Add(piece);
                stage._enemyTints.Add(tint);
                stage._enemyFlipbooks.Add(FlipbookOf(piece));
                stage._enemyBars.Add(HealthBars.Create(piece, kind.Height, spec.HealthBar, look.HealthBar.Asset, BarColor, material));
                stage._enemyKinds.Add(kind.Id);
            }

            stage._shape = ShapeOf(game);
            stage._looks = LooksOf(game, look);
            stage.Place(game);
            return stage;
        }

        private static string ShapeOf(Game game)
        {
            var spec = game.Content.Spec;
            var bar = spec.HealthBar;
            var text = new System.Text.StringBuilder();
            text.Append(Number(spec.PlayerRadius)).Append('/').Append(Number(spec.PlayerHeight));
            text.Append('|').Append(Number(bar.Width)).Append('/').Append(Number(bar.Height)).Append('/').Append(Number(bar.Depth))
                .Append('/').Append(Number(bar.Gap)).Append('/').Append(bar.Facing);
            foreach (var enemy in game.Enemies)
            {
                var kind = enemy.Spec;
                text.Append('|').Append(Number(kind.Radius)).Append('/').Append(Number(kind.Height)).Append('/').Append(kind.VisualId);
            }

            return text.ToString();
        }

        private static string Number(float value)
        {
            return value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static List<UnityEngine.Object> LooksOf(Game game, Look look)
        {
            look ??= new Look();
            var looks = new List<UnityEngine.Object>
            {
                look.Floor.Asset, look.Wall.Asset, look.Door.Asset, look.Player.Asset, look.HealthBar.Asset, look.Material.Asset,
            };
            foreach (var enemy in game.Enemies)
            {
                looks.Add(look.EnemyPrefab(enemy.Spec.VisualId));
            }

            return looks;
        }

        public bool Fits(Game game, Look look)
        {
            if (!Fits(game))
            {
                return false;
            }

            var looks = LooksOf(game, look);
            if (_looks == null || _looks.Count != looks.Count)
            {
                return false;
            }

            for (var i = 0; i < looks.Count; i++)
            {
                if (_looks[i] != looks[i])
                {
                    return false;
                }
            }

            return true;
        }

        // 床・壁・扉の数と、敵の数と並びの種類、体の形と体力バーの寸法が合えば使える。箱の大きさと位置は Place で毎回 JSON から決め直す。
        public bool Fits(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var arena = game.Arena;
            if (_player == null || _playerBar == null
                || !AllSet(_floors, arena.Floors.Count) || !AllSet(_walls, arena.Walls.Count) || !AllSet(_doors, arena.Doors.Count)
                || !AllSet(_enemies, game.Enemies.Count) || !AllSet(_enemyBars, game.Enemies.Count)
                || _enemyKinds == null || _enemyKinds.Count != game.Enemies.Count
                || _enemyTints == null || _enemyTints.Count != game.Enemies.Count
                || _enemyFlipbooks == null || _enemyFlipbooks.Count != game.Enemies.Count
                || !string.Equals(_shape, ShapeOf(game), StringComparison.Ordinal))
            {
                return false;
            }

            for (var i = 0; i < game.Enemies.Count; i++)
            {
                if (!string.Equals(_enemyKinds[i], game.Enemies[i].Spec.Id, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }

        public void Place(Game game)
        {
            if (!Fits(game))
            {
                throw new InvalidOperationException("the stage was built for other rooms or enemies; build it again for this game");
            }

            // 当たりは原点を基準に作るので、見た目の根も原点から動かさない。
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            var arena = game.Arena;
            PlaceBlocks(_floors, arena.Floors);
            PlaceBlocks(_walls, arena.Walls);
            PlaceBlocks(_doors, arena.Doors);
            foreach (var enemy in _enemies)
            {
                enemy.gameObject.SetActive(true);
            }

            Sync(game);
        }

        public void Sync(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            for (var i = 0; i < _doors.Count; i++)
            {
                _doors[i].gameObject.SetActive(!game.IsDoorOpen(i));
            }

            var spec = game.Content.Spec;
            var screenUp = Poses.ScreenUp(spec.CameraOffset);
            var player = game.Player;
            PlaceActor(_player, player.Position, player.Facing);
            ScaleBar(_playerBar, player.Health, spec.HealthBar);
            Animate(_playerFlipbook, spec.FlipbookStates, Poses.Of(player), Poses.HeadingOf(player.Facing, screenUp));
            if (_playerTint != null)
            {
                _playerTint.Color = player.IsDodging ? DodgeColor
                    : player.StatusEffects.Count > 0 ? AfflictedColor
                    : PlayerColor;
            }

            for (var i = 0; i < _enemies.Count && i < game.Enemies.Count; i++)
            {
                var enemy = game.Enemies[i];
                if (enemy.IsDead)
                {
                    var flipbook = i < _enemyFlipbooks.Count ? _enemyFlipbooks[i] : null;
                    var dying = IsDying(i, flipbook, spec.FlipbookStates, Poses.HeadingOf(enemy.Facing, screenUp));
                    _enemies[i].gameObject.SetActive(dying);
                    if (dying)
                    {
                        ScaleBar(_enemyBars[i], enemy.Health, spec.HealthBar);
                    }

                    continue;
                }

                _enemies[i].gameObject.SetActive(true);
                if (i < _dyingSeconds.Count)
                {
                    _dyingSeconds[i] = float.NaN;
                }

                PlaceActor(_enemies[i], enemy.Position, enemy.Facing);
                ScaleBar(_enemyBars[i], enemy.Health, spec.HealthBar);
                if (i < _enemyFlipbooks.Count)
                {
                    Animate(_enemyFlipbooks[i], spec.FlipbookStates, Poses.Of(enemy), Poses.HeadingOf(enemy.Facing, screenUp));
                }

                if (i < _enemyTints.Count && _enemyTints[i] != null)
                {
                    _enemyTints[i].Color = enemy.IsAttacking ? WindupColor
                        : enemy.StatusEffects.Count > 0 ? AfflictedColor
                        : EnemyColor;
                }
            }
        }

        private static bool AllSet(List<Transform> pieces, int count)
        {
            if (pieces == null || pieces.Count != count)
            {
                return false;
            }

            foreach (var piece in pieces)
            {
                if (piece == null)
                {
                    return false;
                }
            }

            return true;
        }

        private static void PlaceBlocks(List<Transform> pieces, IReadOnlyList<GameKit.World.PlacedBox> boxes)
        {
            for (var i = 0; i < pieces.Count; i++)
            {
                pieces[i].localPosition = boxes[i].Center.ToUnity();
                pieces[i].localRotation = Quaternion.identity;
                pieces[i].localScale = boxes[i].Size.ToUnity();
                pieces[i].gameObject.SetActive(true);
            }
        }

        private static void PlaceActor(Transform piece, System.Numerics.Vector3 feet, System.Numerics.Vector3 facing)
        {
            piece.localPosition = feet.ToUnity();
            var forward = new Vector3(facing.X, 0f, facing.Z);
            if (forward.sqrMagnitude > 0f)
            {
                piece.localRotation = Quaternion.LookRotation(forward, Vector3.up);
            }
        }

        private static void ScaleBar(Transform bar, GameKit.Core.Health health, GameKit.Core.HealthBarSpec spec)
        {
            HealthBars.Show(bar, health.Current, health.Max);

            // 向き方を選んだときは HealthBars が付けた FaceCamera が LateUpdate でカメラへ向ける。ここで世界の向きへ戻すと、その間に向きを読む物へ違う向きを見せてしまう。
            if (spec.Facing != GameKit.Core.CameraFacing.None)
            {
                return;
            }

            // 体の向きに合わせて回ると、上から見たときに長さで残りを読めなくなるので、世界の向きにそろえる。
            bar.rotation = Quaternion.identity;
        }

        // 表に当てはまるクリップが無ければ、今のクリップのまま流し続ける。
        private static void Animate(SpriteFlipbook flipbook, GameKit.Core.FlipbookStateMap states, Pose pose, Heading heading)
        {
            if (flipbook == null)
            {
                return;
            }

            // 体は向きに合わせて Y 軸まわりに回るが、画面上の向きでクリップを選ぶので、絵は体の回転から外して世界の向きにそろえる。
            flipbook.transform.rotation = Quaternion.identity;
            var clipId = Poses.ClipFor(states, pose, heading);
            if (clipId.Length > 0)
            {
                flipbook.Play(clipId);
            }
        }

        private float DyingSeconds(int index)
        {
            while (_dyingSeconds.Count <= index)
            {
                _dyingSeconds.Add(float.NaN);
            }

            return _dyingSeconds[index];
        }

        // 繰り返すクリップ (Clips の JSON が無いときの既定) は IsDone にならないので、秒が頭へ戻ったところを 1 巡の終わりとして消す。
        // 消した後は絵が進まず秒が止まるので、終わったことを無限大で控えて出し直さない。
        private bool IsDying(int index, SpriteFlipbook flipbook, GameKit.Core.FlipbookStateMap states, Heading heading)
        {
            var seen = DyingSeconds(index);
            if (flipbook == null || float.IsPositiveInfinity(seen))
            {
                return false;
            }

            Animate(flipbook, states, Pose.Dead, heading);
            var clip = flipbook.Clip;
            var deadId = Poses.ClipFor(states, Pose.Dead, heading);
            var dying = clip != null && deadId.Length > 0 && string.Equals(clip.Id, deadId, StringComparison.Ordinal)
                && HasSprites(flipbook, clip.Id)
                && (clip.Wrap == GameKit.Core.FlipbookWrap.Once
                    ? !flipbook.IsDone
                    : float.IsNaN(seen) || flipbook.Seconds >= seen);
            _dyingSeconds[index] = dying ? flipbook.Seconds : float.PositiveInfinity;
            return dying;
        }

        private static bool HasSprites(SpriteFlipbook flipbook, string clipId)
        {
            foreach (var frames in flipbook.Frames)
            {
                if (string.Equals(frames.ClipId, clipId, StringComparison.Ordinal))
                {
                    return frames.Sprites.Count > 0;
                }
            }

            return false;
        }

        private static SpriteFlipbook FlipbookOf(Transform piece)
        {
            return piece.GetComponentInChildren<SpriteFlipbook>(true);
        }

        // 床・壁・扉は根を箱の大きさに伸ばすので、中身は 1 x 1 x 1 で作る。
        private static Transform Block(string name, Transform root, GameObject prefab, Color color, Material material)
        {
            var piece = new GameObject(name).transform;
            piece.SetParent(root, false);
            if (prefab != null)
            {
                UnityEngine.Object.Instantiate(prefab, piece, false).name = BodyName;
            }
            else
            {
                StandInShapes.Box(BodyName, piece, Vector3.one, color, material);
            }

            return piece;
        }

        private static Transform Actor(
            string name, Transform root, GameObject prefab, float radius, float height, Color color, Material material, out StandInTint tint)
        {
            var piece = new GameObject(name).transform;
            piece.SetParent(root, false);
            if (prefab != null)
            {
                UnityEngine.Object.Instantiate(prefab, piece, false).name = BodyName;
                tint = null;
                return piece;
            }

            var body = StandInShapes.Capsule(BodyName, piece, radius, height, color, material);
            body.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            tint = body.GetComponent<StandInTint>();

            // 上から見ると丸いだけで向きが分からないので、前に小さな印を付ける。
            var nose = StandInShapes.Box(FacingName, piece, new Vector3(radius * 0.5f, radius * 0.5f, radius * 0.6f), FacingColor, material);
            nose.transform.localPosition = new Vector3(0f, height * 0.75f, radius);
            return piece;
        }
    }
}
