using System;
using System.Collections.Generic;
using Shmup.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shmup.Runtime
{
    // Game の遊ぶ範囲を、1 単位を Unity の 1 m として XY 平面にそのまま置き、-Z から正射影のカメラで映す。
    // 当たり (Collider) を持たせないのは、当たりと位置の正本を Game の 1 か所にするため。
    // 弾は GameObject にせず BulletBatch でまとめて描き、自機・敵・背景だけを GameObject にする。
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

        // 被弾後の無敵の間、自機をこの間隔で点滅させる。
        public const float BlinkSeconds = 0.1f;

        // 仮の形の色。差し替えたプレハブには付けない。
        public static readonly Color BackgroundColor = new Color(0.05f, 0.05f, 0.1f);
        public static readonly Color PlayerColor = new Color(0.3f, 0.7f, 1f);
        public static readonly Color HitboxColor = new Color(1f, 1f, 1f);
        public static readonly Color BombColor = new Color(0.35f, 0.45f, 0.75f);
        public static readonly Color EnemyColor = new Color(0.9f, 0.35f, 0.3f);
        public static readonly Color BossColor = new Color(0.8f, 0.3f, 0.85f);
        public static readonly Color ShotColor = new Color(0.6f, 0.95f, 1f);
        public static readonly Color EnemyBulletColor = new Color(1f, 0.5f, 0.65f);

        private readonly Dictionary<int, Transform> _enemies = new Dictionary<int, Transform>();
        private readonly HashSet<int> _seen = new HashSet<int>();
        private readonly List<int> _gone = new List<int>();

        private Look _look;
        private Spec _spec;
        private Transform _background;
        private Transform _player;
        private Transform _playerBody;
        private Transform _hitbox;
        private Transform _bomb;
        private BulletBatch _shots;
        private BulletBatch _enemyBullets;

        public Spec Spec => _spec;

        public Transform Background => _background;

        public Transform Player => _player;

        public Transform PlayerBody => _playerBody;

        public Transform Hitbox => _hitbox;

        public Transform Bomb => _bomb;

        public int EnemyViewCount => _enemies.Count;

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

            field._background = Piece(BackgroundName, root.transform, look.Field.Asset, Shapes.Quad(), Vector3.one, BackgroundColor, material);
            field._background.localPosition = new Vector3(spec.FieldWidth / 2f, spec.FieldHeight / 2f, BackgroundDepth);
            field._background.Find(BodyName).localScale = Scaled(look.Field.Asset, new Vector3(spec.FieldWidth, spec.FieldHeight, 1f));

            field._bomb = Piece(BombName, root.transform, look.Prefab(spec.BombVisualId), Shapes.Circle(), Vector3.one, BombColor, material);
            field._player = Piece(PlayerName, root.transform, look.Prefab(spec.PlayerVisualId), Shapes.Triangle(), Vector3.one * (spec.PlayerEdge * 2f), PlayerColor, material);
            field._playerBody = field._player.Find(BodyName);
            field._hitbox = Piece(HitboxName, root.transform, look.Prefab(spec.HitboxVisualId), Shapes.Circle(), Vector3.one * (spec.HitRadius * 2f), HitboxColor, material);

            field._shots = new BulletBatch(look, ShotColor, ShotDepth);
            field._enemyBullets = new BulletBatch(look, EnemyBulletColor, EnemyBulletDepth);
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

            foreach (var view in _enemies.Values)
            {
                Remove(view);
            }

            _enemies.Clear();
            Sync(game);
        }

        public Transform EnemyView(int index)
        {
            return _enemies.TryGetValue(index, out var view) ? view : null;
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
            var blinking = !player.AlwaysInvincible && player.InvincibleSeconds > 0f && ((int)(game.ElapsedSeconds / BlinkSeconds) % 2) == 1;
            _playerBody.gameObject.SetActive(!blinking);

            _hitbox.gameObject.SetActive(player.Focused);
            _hitbox.localPosition = new Vector3(at.x, at.y, HitboxDepth);

            _bomb.gameObject.SetActive(player.IsBombing);
            if (player.IsBombing)
            {
                // ボムで弾が消える様子を、自機から画面を覆うまで広がる円で見せる。
                var spread = _spec.BombSeconds > 0f ? 1f - (player.BombSeconds / _spec.BombSeconds) : 1f;
                var diameter = Mathf.Max(_spec.FieldWidth, _spec.FieldHeight) * 2f * spread;
                _bomb.localPosition = new Vector3(at.x, at.y, BombDepth);
                _bomb.Find(BodyName).localScale = Scaled(_look.Prefab(_spec.BombVisualId), Vector3.one * diameter);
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
            _seen.Clear();
            foreach (var enemy in game.Enemies)
            {
                _seen.Add(enemy.Index);
                if (!_enemies.TryGetValue(enemy.Index, out var view))
                {
                    view = Piece(
                        EnemyNamePrefix + enemy.Index,
                        transform,
                        _look.Prefab(enemy.Spec.VisualId),
                        Shapes.Circle(),
                        Vector3.one * (enemy.Spec.Radius * 2f),
                        enemy.IsBoss ? BossColor : EnemyColor,
                        _look.Material.Asset);
                    _enemies.Add(enemy.Index, view);
                }

                view.localPosition = new Vector3(enemy.Position.X, enemy.Position.Y, EnemyDepth);
            }

            if (_seen.Count == _enemies.Count)
            {
                return;
            }

            _gone.Clear();
            foreach (var index in _enemies.Keys)
            {
                if (!_seen.Contains(index))
                {
                    _gone.Add(index);
                }
            }

            foreach (var index in _gone)
            {
                Remove(_enemies[index]);
                _enemies.Remove(index);
            }
        }

        private void OnDestroy()
        {
            _shots?.Dispose();
            _enemyBullets?.Dispose();
        }

        private static Transform Piece(string name, Transform parent, GameObject prefab, Mesh standIn, Vector3 size, Color color, Material material)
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
                body = Shapes.Create(BodyName, root, standIn, color, material);
            }

            body.transform.localScale = Scaled(prefab, size);
            return root;
        }

        // 差し替えのプレハブが根に持つ大きさは、直径 1 に対する比として残す。
        private static Vector3 Scaled(GameObject prefab, Vector3 size)
        {
            return prefab != null ? Vector3.Scale(prefab.transform.localScale, size) : size;
        }

        private static void Remove(Transform view)
        {
            if (view == null)
            {
                return;
            }

            // EditMode のテストでは Destroy が使えないので、Play 中でないときは DestroyImmediate で消す。
            if (Application.isPlaying)
            {
                Destroy(view.gameObject);
            }
            else
            {
                DestroyImmediate(view.gameObject);
            }
        }
    }
}
