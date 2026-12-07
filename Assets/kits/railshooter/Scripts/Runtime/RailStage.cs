using System;
using System.Collections.Generic;
using GameKit.Runtime;
using RailShooter.Core;
using UnityEngine;

namespace RailShooter.Runtime
{
    // Game の状態を写す見た目だけを持つ。当たり (Collider) を持たせないのは、当たりと位置の正本を Game の 1 か所にするため。
    // 敵・弾は出たり消えたりするので、Sync のたびに Game の一覧と突き合わせて作り足し、いなくなった物を消す。
    public sealed class RailStage : MonoBehaviour
    {
        public const string StageName = "Stage";
        public const string ShipName = "Ship";
        public const string AimName = "Aim";
        public const string BodyName = "Body";
        public const string TargetNamePrefix = "Target";
        public const string ShotNamePrefix = "Shot";
        public const string EnemyShotNamePrefix = "EnemyShot";
        public const string LockMarkNamePrefix = "LockMark";
        public const string RingNamePrefix = "Ring";
        public const string GuideNamePrefix = "Guide";
        public const string BossName = "Boss";

        // 道しるべの数の上限。間隔を狭くしすぎた JSON で、長い道筋に数万個の物を作って止まらないようにする。
        public const int MaxGuides = 2000;

        public const float FrameThickness = 0.12f;

        // 仮の形 (三角の機体・箱・球) の色。差し替えたプレハブには付けない。
        public static readonly Color ShipColor = new Color(0.25f, 0.6f, 0.95f);
        public static readonly Color RollColor = new Color(0.75f, 0.9f, 1f);
        public static readonly Color AimColor = new Color(0.35f, 1f, 0.45f);
        public static readonly Color LockMarkColor = new Color(1f, 0.25f, 0.2f);
        public static readonly Color EnemyColor = new Color(0.85f, 0.3f, 0.25f);
        public static readonly Color BossPartColor = new Color(0.6f, 0.3f, 0.8f);
        public static readonly Color ShotColor = new Color(1f, 0.9f, 0.35f);
        public static readonly Color HomingShotColor = new Color(0.4f, 0.95f, 1f);
        public static readonly Color EnemyShotColor = new Color(1f, 0.5f, 0.15f);
        public static readonly Color RingColor = new Color(0.4f, 0.95f, 0.5f);
        public static readonly Color GuideColor = new Color(0.45f, 0.48f, 0.55f);

        private const string _sphereMesh = "Sphere.fbx";

        private static Mesh _shipMesh;

        private readonly ViewTable<Target, Transform> _targets = new ViewTable<Target, Transform>(piece => piece.gameObject);
        private readonly ViewTable<Shot, Transform> _shots = new ViewTable<Shot, Transform>(piece => piece.gameObject);
        private readonly ViewTable<EnemyShot, Transform> _enemyShots = new ViewTable<EnemyShot, Transform>(piece => piece.gameObject);
        private readonly List<Transform> _lockMarks = new List<Transform>();
        private readonly List<Transform> _rings = new List<Transform>();
        private readonly List<Transform> _guides = new List<Transform>();
        private readonly Dictionary<Target, string> _visualIds = new Dictionary<Target, string>();
        private readonly HashSet<Target> _partTargets = new HashSet<Target>();

        private Look _look;
        private ViewSpec _view;
        private Boss _bossShown;
        private Material _material;
        private StandInTint _shipTint;
        private int _nextPiece;
        private float _rollSpin;

        public Transform Ship { get; private set; }

        public Transform Aim { get; private set; }

        // ボスの visualId の差し替え (Look の Entries) があるときだけ、ボスが出てから倒れるまで置く。無ければ部位だけがボスの形になる。
        public Transform BossBody { get; private set; }

        public IReadOnlyList<Transform> Rings => _rings;

        public IReadOnlyList<Transform> Guides => _guides;

        // 作った印のうち、今描いているのは先頭から Game.Marked の数まで。
        public IReadOnlyList<Transform> LockMarks => _lockMarks;

        public int TargetCount => _targets.Count;

        public int ShotCount => _shots.Count;

        public int EnemyShotCount => _enemyShots.Count;

        public static RailStage Create(Game game, Look look, ViewSpec view)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (view == null)
            {
                throw new ArgumentNullException(nameof(view));
            }

            look ??= new Look();
            var stage = new GameObject(StageName).AddComponent<RailStage>();
            stage._look = look;
            stage._view = view;
            stage._material = look.Material.Asset;

            stage.Ship = stage.Piece(ShipName, look.Ship.Asset, root => ShipShape(root, stage._material));
            stage._shipTint = stage.Ship.Find(BodyName).GetComponent<StandInTint>();
            stage.Aim = stage.Piece(AimName, look.Aim.Asset, root => Frame(root, view.AimSize * 0.5f, AimColor, stage._material));

            var path = game.Runner.Path;
            foreach (var ring in game.Stage.Rings)
            {
                var piece = stage.Piece(RingNamePrefix + stage._rings.Count, look.Ring.Asset, root => Frame(root, 1f, RingColor, stage._material));
                var pose = path.PoseAt(ring.At);
                piece.localPosition = pose.ToWorld(ring.Offset, 0f).ToUnity();
                piece.localRotation = Rotation(pose);
                piece.localScale = Vector3.one * Math.Max(game.Spec.RingRadius, 0.01f);
                stage._rings.Add(piece);
            }

            var drop = new System.Numerics.Vector2(0f, -view.GuideDrop);
            for (var distance = 0f; distance <= path.Length && stage._guides.Count < MaxGuides; distance += view.GuideSpacing)
            {
                var piece = stage.Piece(
                    GuideNamePrefix + stage._guides.Count,
                    look.Guide.Asset,
                    root => StandInShapes.Box(BodyName, root, new Vector3(0.6f, 0.2f, 2.5f), GuideColor, stage._material));
                var pose = path.PoseAt(distance);
                piece.localPosition = pose.ToWorld(drop, 0f).ToUnity();
                piece.localRotation = Rotation(pose);
                stage._guides.Add(piece);
            }

            stage.Sync(game, Rotation(game.Pose), 0f);
            return stage;
        }

        public static Quaternion Rotation(RailPose pose)
        {
            return Quaternion.LookRotation(pose.Forward.ToUnity(), pose.Up.ToUnity());
        }

        public Transform PieceFor(Target target)
        {
            return target != null && _targets.TryGet(target, out var piece) ? piece : null;
        }

        public Transform PieceFor(Shot shot)
        {
            return shot != null && _shots.TryGet(shot, out var piece) ? piece : null;
        }

        public Transform PieceFor(EnemyShot shot)
        {
            return shot != null && _enemyShots.TryGet(shot, out var piece) ? piece : null;
        }

        // facing は照準と印を向ける向き (カメラの向き)。seconds は横転の回りを進める秒数。
        public void Sync(Game game, Quaternion facing, float seconds)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var pose = game.Pose;
            var along = Rotation(pose);

            _rollSpin = game.IsRolling ? _rollSpin + (360f * _view.RollTurns / game.Spec.RollSeconds * Math.Max(seconds, 0f)) : 0f;
            Ship.localPosition = game.ShipPosition.ToUnity();
            Ship.localRotation = along * Quaternion.AngleAxis(-_rollSpin, Vector3.forward);
            if (_shipTint != null)
            {
                _shipTint.Color = game.IsRolling ? RollColor : ShipColor;
            }

            Aim.localPosition = game.AimPosition.ToUnity();
            Aim.localRotation = facing;

            SyncBoss(game);
            SyncTargets(game, along);
            SyncShots(game);
            SyncEnemyShots(game);
            SyncLockMarks(game, facing);
        }

        private void SyncBoss(Game game)
        {
            var boss = game.Boss != null && !game.Boss.IsDestroyed ? game.Boss : null;
            if (boss == _bossShown)
            {
                return;
            }

            if (BossBody != null)
            {
                UnityObjects.DestroySafely(BossBody.gameObject);
                BossBody = null;
            }

            _bossShown = boss;
            var prefab = boss != null ? _look.BossPrefab(boss.Kind.VisualId) : null;
            if (prefab == null)
            {
                return;
            }

            // 仮の形を作らないのは、ボスの部位の箱が仮のボスの形を兼ねていて、本体の形で部位を隠さないため。
            BossBody = Piece(BossName, prefab, root => null);
            var path = game.Runner.Path;
            BossBody.localPosition = boss.Center.ToUnity();
            BossBody.localRotation = Rotation(path.PoseAt(path.Length));
        }

        private void SyncTargets(Game game, Quaternion along)
        {
            _visualIds.Clear();
            _partTargets.Clear();
            foreach (var enemy in game.Enemies)
            {
                _visualIds[enemy.Target] = enemy.Kind.VisualId;
            }

            if (game.Boss != null)
            {
                foreach (var part in game.Boss.Parts)
                {
                    _visualIds[part.Target] = part.Kind.VisualId;
                    _partTargets.Add(part.Target);
                }
            }

            foreach (var target in game.Targets)
            {
                if (!_targets.TryKeep(target, out var piece))
                {
                    _visualIds.TryGetValue(target, out var visualId);
                    piece = _partTargets.Contains(target)
                        ? Piece(TargetNamePrefix + target.Id, _look.BossPartPrefab(visualId), root => Cube(root, BossPartColor))
                        : Piece(TargetNamePrefix + target.Id, _look.EnemyPrefab(visualId), root => Cube(root, EnemyColor));
                    _targets.Add(target, piece);
                }

                piece.localPosition = target.Position.ToUnity();
                piece.localRotation = along;
                piece.localScale = Vector3.one * Math.Max(target.Radius, 0.01f);
            }

            _targets.RemoveUnkept();
        }

        private void SyncShots(Game game)
        {
            foreach (var shot in game.Shots)
            {
                if (!_shots.TryKeep(shot, out var piece))
                {
                    piece = shot.Kind == GameKit.Core.ShotKind.Homing
                        ? Piece(ShotNamePrefix + _nextPiece, _look.HomingShotPrefab(), root => Ball(root, HomingShotColor))
                        : Piece(ShotNamePrefix + _nextPiece, _look.Shot.Asset, root => Ball(root, ShotColor));
                    _shots.Add(shot, piece);
                }

                Place(piece, shot.Position, shot.Velocity, shot.Radius);
            }

            _shots.RemoveUnkept();
        }

        private void SyncEnemyShots(Game game)
        {
            foreach (var shot in game.EnemyShots)
            {
                if (!_enemyShots.TryKeep(shot, out var piece))
                {
                    piece = Piece(EnemyShotNamePrefix + _nextPiece, _look.EnemyShot.Asset, root => Ball(root, EnemyShotColor));
                    _enemyShots.Add(shot, piece);
                }

                Place(piece, shot.Position, shot.Velocity, shot.Radius);
            }

            _enemyShots.RemoveUnkept();
        }

        private void SyncLockMarks(Game game, Quaternion facing)
        {
            var marked = game.Marked;
            while (_lockMarks.Count < marked.Count)
            {
                var piece = Piece(LockMarkNamePrefix + _lockMarks.Count, _look.LockMark.Asset, root =>
                {
                    var frame = Frame(root, 1f, LockMarkColor, _material);
                    frame.localRotation = Quaternion.AngleAxis(45f, Vector3.forward);
                    return frame;
                });
                _lockMarks.Add(piece);
            }

            for (var i = 0; i < _lockMarks.Count; i++)
            {
                var mark = _lockMarks[i];
                var shown = i < marked.Count;
                mark.gameObject.SetActive(shown);
                if (!shown)
                {
                    continue;
                }

                var target = marked[i];
                mark.localPosition = target.Position.ToUnity();
                mark.localRotation = facing;
                mark.localScale = Vector3.one * Math.Max(target.Radius * _view.LockMarkMargin, 0.01f);
            }
        }

        private static void Place(Transform piece, System.Numerics.Vector3 position, System.Numerics.Vector3 velocity, float radius)
        {
            piece.localPosition = position.ToUnity();
            var forward = velocity.ToUnity();
            if (forward.sqrMagnitude > 0f)
            {
                piece.localRotation = Quaternion.LookRotation(forward);
            }

            piece.localScale = Vector3.one * Math.Max(radius, 0.01f);
        }

        private Transform Piece(string name, GameObject prefab, Func<Transform, object> standIn)
        {
            _nextPiece++;
            var piece = new GameObject(name).transform;
            piece.SetParent(transform, false);
            if (prefab != null)
            {
                Instantiate(prefab, piece, false).name = BodyName;
            }
            else
            {
                standIn(piece);
            }

            return piece;
        }

        private Transform Cube(Transform root, Color color)
        {
            // 半径 1 の当たりに合わせ、1 辺 2 の箱にする。根を半径に合わせて伸ばす。
            return StandInShapes.Box(BodyName, root, Vector3.one * 2f, color, _material).transform;
        }

        private Transform Ball(Transform root, Color color)
        {
            // 組み込みの球は直径 1 なので、半径 1 になるよう 2 倍にする。
            var ball = Shape(BodyName, root, Resources.GetBuiltinResource<Mesh>(_sphereMesh), color, _material);
            ball.localScale = Vector3.one * 2f;
            return ball;
        }

        // 中心を原点にした、半ば幅 half の四角い枠。照準・印・輪の仮の形にする。
        private static Transform Frame(Transform root, float half, Color color, Material material)
        {
            var frame = new GameObject(BodyName).transform;
            frame.SetParent(root, false);
            var thickness = FrameThickness * Math.Max(half, 0.01f) / (ViewSpec.DefaultAimSize * 0.5f);
            var length = (half * 2f) + thickness;
            StandInShapes.Box("Top", frame, new Vector3(length, thickness, thickness), color, material).transform.localPosition = new Vector3(0f, half, 0f);
            StandInShapes.Box("Bottom", frame, new Vector3(length, thickness, thickness), color, material).transform.localPosition = new Vector3(0f, -half, 0f);
            StandInShapes.Box("Left", frame, new Vector3(thickness, length, thickness), color, material).transform.localPosition = new Vector3(-half, 0f, 0f);
            StandInShapes.Box("Right", frame, new Vector3(thickness, length, thickness), color, material).transform.localPosition = new Vector3(half, 0f, 0f);
            return frame;
        }

        private static Transform ShipShape(Transform root, Material material)
        {
            if (_shipMesh == null)
            {
                _shipMesh = TriangleShip();
            }

            return Shape(BodyName, root, _shipMesh, ShipColor, material);
        }

        // StandInShapes の Create は外から呼べないので、同じ組み立て (MeshFilter・MeshRenderer・StandInTint) をここで持つ。
        private static Transform Shape(string name, Transform parent, Mesh mesh, Color color, Material material)
        {
            var shape = new GameObject(name);
            shape.transform.SetParent(parent, false);
            shape.AddComponent<MeshFilter>().sharedMesh = mesh;
            shape.AddComponent<MeshRenderer>().sharedMaterial = material;
            var tint = shape.AddComponent<StandInTint>();
            tint.Color = color;
            tint.Apply();
            return shape.transform;
        }

        // 機首を +z に向けた、平たい三角の機体。上に小さな背びれを立て、向きと傾きが見えるようにする。
        private static Mesh TriangleShip()
        {
            var nose = new Vector3(0f, 0f, 1.2f);
            var left = new Vector3(-1f, 0f, -0.6f);
            var right = new Vector3(1f, 0f, -0.6f);
            var fin = new Vector3(0f, 0.4f, -0.6f);
            var faces = new[]
            {
                (nose, right, left),
                (nose, left, fin),
                (nose, fin, right),
                (left, right, fin),
            };

            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var (a, b, c) in faces)
            {
                // 面ごとに頂点を分けるのは、面ごとの法線で陰をつけ、三角の形が見えるようにするため。両面を張るのは、裏向きの面が消えないようにするため。
                var start = vertices.Count;
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
                triangles.AddRange(new[] { start, start + 1, start + 2 });
                start = vertices.Count;
                vertices.Add(a);
                vertices.Add(c);
                vertices.Add(b);
                triangles.AddRange(new[] { start, start + 1, start + 2 });
            }

            var mesh = new Mesh { name = "StandInShip", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
