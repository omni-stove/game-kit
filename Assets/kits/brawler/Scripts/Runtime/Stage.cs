using System;
using System.Collections.Generic;
using Brawler.Core;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Brawler.Runtime
{
    // 道を X (左右)・Y (高さ)・Z (奥行き。0 が手前) の向きのまま置き、Game の位置をそのまま映す。
    // 当たり (Collider) を持たせないのは、当たりと位置の正本を Game の 1 か所にするため。
    // 敵と拾う物は遊ぶ途中で Game に足されるので、Sync で増えた分だけ見た目を足す。
    public sealed class Stage : MonoBehaviour
    {
        public const string StageName = "Stage";
        public const string GroundName = "Ground";
        public const string BackdropName = "Backdrop";
        public const string PlayerName = "Player";
        public const string EnemyNamePrefix = "Enemy";
        public const string PropNamePrefix = "Prop";
        public const string PickupNamePrefix = "Pickup";
        public const string BodyName = "Body";
        public const string BarName = HealthBars.BarName;
        public const string FacingName = "Facing";

        public const float BackdropThickness = 0.2f;

        public static readonly Color GroundColor = new Color(0.38f, 0.36f, 0.34f);
        public static readonly Color BackdropColor = new Color(0.24f, 0.26f, 0.32f);
        public static readonly Color PlayerColor = new Color(0.2f, 0.55f, 0.95f);
        public static readonly Color EnemyColor = new Color(0.85f, 0.3f, 0.25f);
        public static readonly Color BossColor = new Color(0.55f, 0.12f, 0.4f);
        public static readonly Color AttackColor = new Color(1f, 0.85f, 0.3f);
        public static readonly Color HurtColor = new Color(1f, 1f, 1f);
        public static readonly Color HeldColor = new Color(0.7f, 0.5f, 0.95f);
        public static readonly Color RecoverColor = new Color(0.6f, 0.75f, 0.8f);
        public static readonly Color PropColor = new Color(0.6f, 0.42f, 0.22f);
        public static readonly Color ItemColor = new Color(0.35f, 0.9f, 0.45f);
        public static readonly Color BarColor = HealthBars.StandInColor;
        public static readonly Color FacingColor = new Color(1f, 1f, 1f);

        private readonly List<Actor> _enemies = new List<Actor>();
        private readonly List<Transform> _props = new List<Transform>();
        private readonly List<Transform> _pickups = new List<Transform>();
        private Look _look;
        private Material _material;
        private float _radius;
        private float _height;
        private ViewSpec _view;
        private Actor _player;

        public Transform Ground { get; private set; }

        public Transform Backdrop { get; private set; }

        public Transform Player => _player?.Piece;

        public IReadOnlyList<Transform> Props => _props;

        public IReadOnlyList<Transform> Pickups => _pickups;

        public int EnemyCount => _enemies.Count;

        public ViewSpec View => _view;

        // 差し替えの絵が無い仮の形や、SpriteFlipbook を持たない絵なら null。
        public SpriteFlipbook PlayerFlipbook => _player?.Flipbook;

        public static Stage Create(Game game, Look look, ViewSpec view = null)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var root = new GameObject(StageName);
            var stage = root.AddComponent<Stage>();
            stage._look = look ?? new Look();
            stage._view = view ?? ViewSpec.Default;
            stage._material = stage._look.Material.Asset;
            var tuning = game.Content.Tuning;
            stage._radius = tuning.BodyWidth / 2f;
            stage._height = tuning.BodyHeight;

            var spec = game.Stage;
            var sizes = stage._view;
            var width = spec.Right - spec.Left;
            var depth = tuning.LaneDepth + sizes.GroundFront + sizes.BackdropGap;
            stage.Ground = stage.Block(GroundName, stage._look.Ground.Asset, GroundColor);
            stage.Ground.localPosition = new Vector3(
                (spec.Left + spec.Right) / 2f, -sizes.GroundThickness / 2f, (tuning.LaneDepth + sizes.BackdropGap - sizes.GroundFront) / 2f);
            stage.Ground.localScale = new Vector3(width, sizes.GroundThickness, depth);

            stage.Backdrop = stage.Block(BackdropName, stage._look.Backdrop.Asset, BackdropColor);
            stage.Backdrop.localPosition = new Vector3(
                (spec.Left + spec.Right) / 2f, sizes.BackdropHeight / 2f, tuning.LaneDepth + sizes.BackdropGap + (BackdropThickness / 2f));
            stage.Backdrop.localScale = new Vector3(width, sizes.BackdropHeight, BackdropThickness);

            stage._player = stage.MakeActor(PlayerName, stage._look.Player.Asset, PlayerColor);
            for (var i = 0; i < game.Props.Count; i++)
            {
                var prop = game.Props[i];
                var piece = stage.Thing(PropNamePrefix + i, stage._look.Prop.Asset, sizes.PropSize, PropColor);
                piece.localPosition = new Vector3(prop.Spec.X, 0f, prop.Spec.Z);
                stage._props.Add(piece);
            }

            stage.Sync(game);
            return stage;
        }

        // 敵の見た目を引くのは Id なので、何番目の敵がどの種類かは Game の並びのまま持つ。
        public Transform Enemy(int number)
        {
            return number >= 0 && number < _enemies.Count ? _enemies[number].Piece : null;
        }

        public SpriteFlipbook EnemyFlipbook(int number)
        {
            return number >= 0 && number < _enemies.Count ? _enemies[number].Flipbook : null;
        }

        public void Sync(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            Pose(_player, game.PlayerFighter, PlayerColor);

            for (var i = _enemies.Count; i < game.Enemies.Count; i++)
            {
                var enemy = game.Enemies[i];
                _enemies.Add(MakeActor(EnemyNamePrefix + i, _look.EnemyPrefab(enemy.Spec.Id), enemy.Boss ? BossColor : EnemyColor));
            }

            for (var i = 0; i < game.Enemies.Count; i++)
            {
                var enemy = game.Enemies[i];
                var fighter = game.Brawl.Fighters[enemy.Fighter];

                // 倒した敵はその区画で戦っている間だけ寝かせて残し、区画を抜けたら消す。
                var shown = !fighter.IsDefeated || (game.Locked && enemy.Section == game.Section);
                _enemies[i].Piece.gameObject.SetActive(shown);
                if (shown)
                {
                    Pose(_enemies[i], fighter, enemy.Boss ? BossColor : EnemyColor);
                }
            }

            for (var i = 0; i < _props.Count && i < game.Props.Count; i++)
            {
                _props[i].gameObject.SetActive(!game.Props[i].IsBroken);
            }

            for (var i = _pickups.Count; i < game.Pickups.Count; i++)
            {
                var pickup = game.Pickups[i];
                var piece = Thing(PickupNamePrefix + i, _look.ItemPrefab(pickup.Item.Id), _view.PickupSize, ItemColor);
                piece.localPosition = new Vector3(pickup.X, 0f, pickup.Z);
                _pickups.Add(piece);
            }

            for (var i = 0; i < _pickups.Count && i < game.Pickups.Count; i++)
            {
                _pickups[i].gameObject.SetActive(!game.Pickups[i].Taken);
            }
        }

        public static Quaternion Facing(int facing)
        {
            return facing < 0 ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
        }

        // 倒れるときは当てられた側 (向きの反対) へ頭を倒すので、向きに合わせて Z 軸まわりの向きを変える。
        public static Quaternion Pose(FighterState state, int facing, ViewSpec view)
        {
            if (view == null)
            {
                throw new ArgumentNullException(nameof(view));
            }

            float tilt;
            switch (state)
            {
                case FighterState.Down:
                case FighterState.Defeated:
                    tilt = view.DownTilt;
                    break;
                case FighterState.Launched:
                    tilt = view.LaunchedTilt;
                    break;
                default:
                    tilt = 0f;
                    break;
            }

            var side = facing < 0 ? -1f : 1f;
            return Quaternion.AngleAxis(tilt * side, Vector3.forward) * Facing(facing);
        }

        public static Color Tint(FighterState state, Color rest)
        {
            switch (state)
            {
                case FighterState.Attacking:
                    return AttackColor;
                case FighterState.Hitstun:
                case FighterState.Launched:
                    return HurtColor;
                case FighterState.Held:
                    return HeldColor;
                case FighterState.GettingUp:
                    return RecoverColor;
                default:
                    return rest;
            }
        }

        private void Pose(Actor actor, Fighter fighter, Color rest)
        {
            actor.Piece.localPosition = new Vector3(fighter.X, fighter.Y, fighter.Z);
            actor.Piece.localRotation = Pose(fighter.State, fighter.Facing, _view);
            HealthBars.Show(actor.Bar, fighter.Health, fighter.MaxHealth);

            // 体が振り向いても倒れても、残りの長さを同じ向きで読めるよう、世界の向きにそろえる。
            // 向き方を選んだときは HealthBars が付けた FaceCamera が LateUpdate で向きを決めるので、ここで世界の向きに戻さない。
            if (_view.HealthBar.Facing == CameraFacing.None)
            {
                actor.Bar.rotation = Quaternion.identity;
            }

            actor.Bar.position = actor.Piece.position + new Vector3(0f, HealthBars.Height(_height, _view.HealthBar), 0f);
            actor.Bar.gameObject.SetActive(!fighter.IsDefeated);
            if (actor.Tint != null)
            {
                actor.Tint.Color = Tint(fighter.State, rest);
            }

            if (actor.Flipbook != null)
            {
                var clipId = FighterClips.ClipFor(_view.Flipbook, fighter);
                if (clipId.Length > 0)
                {
                    actor.Flipbook.Play(clipId);

                    // 同じ技の出し直しや連携技は同じクリップ Id のまま始まり直し、Play は Id が同じだと何もしないので、技が替わるか技のフレームが戻ったら頭から流し直す。
                    if (fighter.Move != null && actor.LastMove != null
                        && (!ReferenceEquals(actor.LastMove, fighter.Move) || fighter.MoveFrame < actor.LastMoveFrame))
                    {
                        actor.Flipbook.Restart();
                    }
                }

                actor.LastMove = fighter.Move;
                actor.LastMoveFrame = fighter.MoveFrame;
            }
        }

        private Transform Block(string name, GameObject prefab, Color color)
        {
            var piece = new GameObject(name).transform;
            piece.SetParent(transform, false);
            if (prefab != null)
            {
                Instantiate(prefab, piece, false).name = BodyName;
            }
            else
            {
                StandInShapes.Box(BodyName, piece, Vector3.one, color, _material);
            }

            return piece;
        }

        private Transform Thing(string name, GameObject prefab, float size, Color color)
        {
            var piece = new GameObject(name).transform;
            piece.SetParent(transform, false);
            if (prefab != null)
            {
                Instantiate(prefab, piece, false).name = BodyName;
            }
            else
            {
                var body = StandInShapes.Box(BodyName, piece, new Vector3(size, size, size), color, _material);
                body.transform.localPosition = new Vector3(0f, size / 2f, 0f);
            }

            return piece;
        }

        private Actor MakeActor(string name, GameObject prefab, Color color)
        {
            var piece = new GameObject(name).transform;
            piece.SetParent(transform, false);
            StandInTint tint = null;
            SpriteFlipbook flipbook = null;
            if (prefab != null)
            {
                var body = Instantiate(prefab, piece, false);
                body.name = BodyName;
                flipbook = body.GetComponentInChildren<SpriteFlipbook>(true);
            }
            else
            {
                var body = StandInShapes.Capsule(BodyName, piece, _radius, _height, color, _material);
                body.transform.localPosition = new Vector3(0f, _height / 2f, 0f);
                tint = body.GetComponent<StandInTint>();

                // 横から見るとカプセルだけでは向きが分からないので、前 (+X) に小さな印を付ける。
                var nose = StandInShapes.Box(FacingName, piece, new Vector3(_radius * 0.6f, _radius * 0.5f, _radius * 0.5f), FacingColor, _material);
                nose.transform.localPosition = new Vector3(_radius, _height * 0.8f, 0f);
            }

            var bar = HealthBars.Create(piece, _height, _view.HealthBar, _look.HealthBar.Asset, BarColor, _material);
            return new Actor(piece, bar, tint, flipbook);
        }

        private sealed class Actor
        {
            public Actor(Transform piece, Transform bar, StandInTint tint, SpriteFlipbook flipbook)
            {
                Piece = piece;
                Bar = bar;
                Tint = tint;
                Flipbook = flipbook;
            }

            public Transform Piece { get; }

            public Transform Bar { get; }

            public StandInTint Tint { get; }

            public SpriteFlipbook Flipbook { get; }

            public MoveSpec LastMove { get; set; }

            public int LastMoveFrame { get; set; }
        }
    }
}
