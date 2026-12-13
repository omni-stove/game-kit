using System;
using System.Collections.Generic;
using GameKit.Runtime;
using Shmup.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shmup.Runtime
{
    // Game の遊ぶ範囲を、1 単位を Unity の 1 m として XY 平面にそのまま置き、-Z から正射影のカメラで映す。
    // 当たり (Collider) を持たせないのは、当たりと位置の正本を Game の 1 か所にするため。
    // 弾は GameObject にせず BulletBatch でまとめて描き、自機・敵・背景だけを GameObject にする。
    // コマ送り (SpriteFlipbook) も自機と敵だけにする。弾は 1 つの材質とメッシュでまとめて描くので、弾ごとに絵を替えるとまとめ描きが崩れるため。
    public sealed class Field : MonoBehaviour
    {
        public const string FieldName = "Field";
        public const string BackgroundName = "Background";
        public const string PlayerName = "Player";
        public const string BodyName = "Body";
        public const string HitboxName = "Hitbox";
        public const string BombName = "Bomb";
        public const string EnemyNamePrefix = "Enemy";

        public const float CameraDistance = 10f;

        // 奥行きは重なりの順だけを決める。カメラに近い (小さい) ほど手前に描かれ、敵弾と当たり判定を一番手前に見せる。
        public const float BackgroundDepth = 1f;
        public const float BombDepth = 0.5f;
        public const float EnemyDepth = 0f;
        public const float PlayerDepth = -0.1f;
        public const float ShotDepth = -0.2f;
        public const float EnemyBulletDepth = -0.3f;
        public const float HitboxDepth = -0.4f;

        // 仮の形の色。差し替えたプレハブには付けない。
        public static readonly Color BackgroundColor = new Color(0.05f, 0.05f, 0.1f);
        public static readonly Color PlayerColor = new Color(0.3f, 0.7f, 1f);
        public static readonly Color HitboxColor = new Color(1f, 1f, 1f);
        public static readonly Color BombColor = new Color(0.35f, 0.45f, 0.75f);
        public static readonly Color EnemyColor = new Color(0.9f, 0.35f, 0.3f);
        public static readonly Color BossColor = new Color(0.8f, 0.3f, 0.85f);
        public static readonly Color ShotColor = new Color(0.6f, 0.95f, 1f);
        public static readonly Color EnemyBulletColor = new Color(1f, 0.5f, 0.65f);

        // 倒れてやられのクリップを流している敵は、一覧から外しても消さずに _falling へ移す。
        private readonly ViewTable<int, EnemyPiece> _enemies = new ViewTable<int, EnemyPiece>(piece => piece.Falling || piece.Root == null ? null : piece.Root.gameObject);
        private readonly List<EnemyPiece> _falling = new List<EnemyPiece>();

        private Look _look;
        private Spec _spec;
        private Game _game;
        private Transform _background;
        private Transform _backgroundBody;
        private Transform _player;
        private Transform _playerBody;
        private SpriteFlipbook _playerFlipbook;
        private Transform _hitbox;
        private Transform _hitboxBody;
        private Transform _bomb;
        private Transform _bombBody;
        private BulletBatch _shots;
        private BulletBatch _enemyBullets;

        public Spec Spec => _spec;

        public Transform Background => _background;

        public Transform BackgroundBody => _backgroundBody;

        public Transform Player => _player;

        public Transform PlayerBody => _playerBody;

        public SpriteFlipbook PlayerFlipbook => _playerFlipbook;

        public Transform Hitbox => _hitbox;

        public Transform HitboxBody => _hitboxBody;

        public Transform Bomb => _bomb;

        public Transform BombBody => _bombBody;

        public int EnemyViewCount => _enemies.Count;

        public int FallingCount => _falling.Count;

        public BulletBatch Shots => _shots;

        public BulletBatch EnemyBullets => _enemyBullets;

        public Bounds Bounds
        {
            get
            {
                var margin = _spec.FieldMargin * 2f;
                return new Bounds(
                    new Vector3(_spec.FieldWidth / 2f, _spec.FieldHeight / 2f, 0f),
                    new Vector3(_spec.FieldWidth + margin, _spec.FieldHeight + margin, CameraDistance));
            }
        }

        public static Field Create(Game game, Look look)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            look ??= new Look();
            var spec = game.Spec;
            var material = look.Material.Asset;
            var root = new GameObject(FieldName);
            var field = root.AddComponent<Field>();
            field._look = look;
            field._spec = spec;

            field._background = Piece(BackgroundName, root.transform, look.Field.Asset, StandInShapes.Quad(), new Vector3(spec.FieldWidth, spec.FieldHeight, 1f), BackgroundColor, material, out field._backgroundBody);
            field._background.localPosition = new Vector3(spec.FieldWidth / 2f, spec.FieldHeight / 2f, BackgroundDepth);

            field._bomb = Piece(BombName, root.transform, look.Prefab(spec.BombVisualId), StandInShapes.Circle(), Vector3.one, BombColor, material, out field._bombBody);
            field._player = Piece(PlayerName, root.transform, look.Prefab(spec.PlayerVisualId), StandInShapes.Triangle(), Vector3.one * (spec.PlayerEdge * 2f), PlayerColor, material, out field._playerBody);
            field._playerFlipbook = field._playerBody.GetComponentInChildren<SpriteFlipbook>(true);
            field._hitbox = Piece(HitboxName, root.transform, look.Prefab(spec.HitboxVisualId), StandInShapes.Circle(), Vector3.one * (spec.HitRadius * 2f), HitboxColor, material, out field._hitboxBody);

            field._shots = new BulletBatch(look, ShotColor, ShotDepth);
            field._enemyBullets = new BulletBatch(look, EnemyBulletColor, EnemyBulletDepth);
            field.Watch(game);
            field.Sync(game);
            return field;
        }

        // 正射影の大きさを、遊ぶ範囲がまるごと画面に収まるよう縦と横の狭い方に合わせる。画面の縦横比はウィンドウで変わるので毎フレーム呼ぶ。
        public static void Frame(Camera camera, Spec spec)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            var aspect = camera.aspect > 0f ? camera.aspect : 1f;
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(spec.FieldHeight / 2f, spec.FieldWidth / 2f / aspect);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = CameraDistance * 2f;
            camera.transform.SetPositionAndRotation(new Vector3(spec.FieldWidth / 2f, spec.FieldHeight / 2f, -CameraDistance), Quaternion.identity);
        }

        public bool Fits(Game game)
        {
            return game != null && ReferenceEquals(game.Spec, _spec);
        }

        // やり直しで新しい Game に替えるとき、前の Game の敵を消す。自機と背景は同じ遊びの値なら作り直さずに使う。
        public void Bind(Game game)
        {
            if (!Fits(game))
            {
                throw new ArgumentException("the game has other tuning than the one this field was made for; create a new field", nameof(game));
            }

            _enemies.Clear();
            ClearFalling();
            Watch(game);
            Sync(game);
        }

        public Transform EnemyView(int index)
        {
            return _enemies.TryGet(index, out var piece) ? piece.Root : null;
        }

        public SpriteFlipbook EnemyFlipbook(int index)
        {
            return _enemies.TryGet(index, out var piece) ? piece.Flipbook : null;
        }

        // 倒れた敵は Game の一覧から抜けるので、Create か Bind で渡した Game の EnemyKilled を受けて、やられのクリップを流させて残す。
        // 見た目に SpriteFlipbook が無いか、やられのクリップを流せなければ false を返し、次の Sync でほかの去った敵と同じく消す。
        public bool Fall(Enemy enemy)
        {
            if (enemy == null)
            {
                throw new ArgumentNullException(nameof(enemy));
            }

            if (!_enemies.TryGet(enemy.Index, out var piece) || piece.Root == null || piece.Flipbook == null || !(_spec.EnemyDownSeconds > 0f))
            {
                return false;
            }

            // フォールバックの Id では倒れる前と同じ絵のまま残るので、表に down がある時だけ残す。
            if (_spec.EnemyFlipbook == null || !_spec.EnemyFlipbook.TryGet(FlipbookStates.Down, out _))
            {
                return false;
            }

            var clipId = FlipbookStates.ClipFor(_spec.EnemyFlipbook, FlipbookStates.State(enemy, _spec.EnemyHitSeconds, true));
            if (clipId.Length == 0 || !piece.Flipbook.Play(clipId))
            {
                return false;
            }

            piece.Falling = true;
            piece.DownSeconds = 0f;
            _enemies.Remove(enemy.Index);
            _falling.Add(piece);
            return true;
        }

        // 経過秒を Sync で数えないのは、勝ち負けが決まって Game の刻みが止まった後も、倒したボスのやられを流し終えて消すため。
        public void Age(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, nameof(deltaSeconds) + " must be finite and not negative");
            }

            for (var i = _falling.Count - 1; i >= 0; i--)
            {
                var piece = _falling[i];
                piece.DownSeconds += deltaSeconds;
                if (piece.Root != null && piece.Flipbook != null && !piece.Flipbook.IsDone && piece.DownSeconds < _spec.EnemyDownSeconds)
                {
                    continue;
                }

                if (piece.Root != null)
                {
                    UnityObjects.DestroySafely(piece.Root.gameObject);
                }

                _falling.RemoveAt(i);
            }
        }

        public void Sync(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var player = game.Player;
            var at = new Vector3(player.Position.X, player.Position.Y, PlayerDepth);
            _player.localPosition = at;
            _playerBody.gameObject.SetActive(player.IsShown);
            Play(_playerFlipbook, FlipbookStates.ClipFor(_spec.PlayerFlipbook, FlipbookStates.State(player)));

            _hitbox.gameObject.SetActive(player.Focused);
            _hitbox.localPosition = new Vector3(at.x, at.y, HitboxDepth);

            _bomb.gameObject.SetActive(player.IsBombing);
            if (player.IsBombing)
            {
                // ボムで弾が消える様子を、自機から画面を覆うまで広がる円で見せる。
                var spread = _spec.BombSeconds > 0f ? 1f - (player.BombSeconds / _spec.BombSeconds) : 1f;
                var diameter = Mathf.Max(_spec.FieldWidth, _spec.FieldHeight) * 2f * spread;
                _bomb.localPosition = new Vector3(at.x, at.y, BombDepth);
                _bombBody.localScale = Scaled(_look.Prefab(_spec.BombVisualId), Vector3.one * diameter);
            }

            SyncEnemies(game);

            _shots.Clear();
            _shots.Collect(game.Shots);
            _shots.Collect(game.FocusShots);
            _enemyBullets.Clear();
            _enemyBullets.Collect(game.EnemyBullets);
        }

        public void Draw()
        {
            var bounds = Bounds;
            _shots?.Draw(gameObject.layer, bounds);
            _enemyBullets?.Draw(gameObject.layer, bounds);
        }

        private void SyncEnemies(Game game)
        {
            foreach (var enemy in game.Enemies)
            {
                if (!_enemies.TryKeep(enemy.Index, out var piece))
                {
                    var root = Piece(
                        EnemyNamePrefix + enemy.Index,
                        transform,
                        _look.Prefab(enemy.Spec.VisualId),
                        StandInShapes.Circle(),
                        Vector3.one * (enemy.Spec.Radius * 2f),
                        enemy.IsBoss ? BossColor : EnemyColor,
                        _look.Material.Asset,
                        out var body);
                    piece = new EnemyPiece(root, body.GetComponentInChildren<SpriteFlipbook>(true));
                    _enemies.Add(enemy.Index, piece);
                }

                if (piece.Root != null)
                {
                    piece.Root.localPosition = new Vector3(enemy.Position.X, enemy.Position.Y, EnemyDepth);
                }

                Play(piece.Flipbook, FlipbookStates.ClipFor(_spec.EnemyFlipbook, FlipbookStates.State(enemy, _spec.EnemyHitSeconds, false)));
            }

            _enemies.RemoveUnkept();
        }

        private void Update()
        {
            Age(Time.deltaTime);
        }

        private void OnDestroy()
        {
            Unwatch();
            _shots?.Dispose();
            _enemyBullets?.Dispose();
        }

        private void Watch(Game game)
        {
            Unwatch();
            _game = game;
            _game.EnemyKilled += OnEnemyKilled;
        }

        private void Unwatch()
        {
            if (_game != null)
            {
                _game.EnemyKilled -= OnEnemyKilled;
                _game = null;
            }
        }

        private void OnEnemyKilled(Enemy enemy)
        {
            Fall(enemy);
        }

        private void ClearFalling()
        {
            foreach (var piece in _falling)
            {
                if (piece.Root != null)
                {
                    UnityObjects.DestroySafely(piece.Root.gameObject);
                }
            }

            _falling.Clear();
        }

        // 空の Id は、表に無い状態で今のクリップを流し続けさせる印なので Play を呼ばない。
        private static void Play(SpriteFlipbook flipbook, string clipId)
        {
            if (flipbook != null && clipId.Length > 0)
            {
                flipbook.Play(clipId);
            }
        }

        private static Transform Piece(string name, Transform parent, GameObject prefab, Mesh standIn, Vector3 size, Color color, Material material, out Transform bodyTransform)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            GameObject body;
            if (prefab != null)
            {
                body = Object.Instantiate(prefab, root, false);
                body.name = BodyName;
            }
            else
            {
                body = StandInShapes.Flat(BodyName, root, standIn, color, material);
            }

            body.transform.localScale = Scaled(prefab, size);
            bodyTransform = body.transform;
            return root;
        }

        // 差し替えのプレハブが根に持つ大きさは、直径 1 に対する比として残す。
        private static Vector3 Scaled(GameObject prefab, Vector3 size)
        {
            return prefab != null ? Vector3.Scale(prefab.transform.localScale, size) : size;
        }

        private sealed class EnemyPiece
        {
            public EnemyPiece(Transform root, SpriteFlipbook flipbook)
            {
                Root = root;
                Flipbook = flipbook;
            }

            public Transform Root { get; }

            public SpriteFlipbook Flipbook { get; }

            public bool Falling { get; set; }

            public float DownSeconds { get; set; }
        }
    }
}
