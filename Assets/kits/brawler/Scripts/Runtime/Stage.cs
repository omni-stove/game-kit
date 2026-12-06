using System;
using System.Collections.Generic;
using Brawler.Core;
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
        public const string BarName = "Bar";
        public const string FacingName = "Facing";

        public const float GroundThickness = 0.1f;
        public const float GroundFront = 1.5f;
        public const float BackdropGap = 0.5f;
        public const float BackdropHeight = 4f;
        public const float BackdropThickness = 0.2f;
        public const float PropSize = 0.8f;
        public const float PickupSize = 0.35f;
        public const float BarWidth = 1f;
        public const float BarHeight = 0.1f;
        public const float BarDepth = 0.1f;
        public const float BarGap = 0.3f;

        // 倒れている間は寝かせ、浮いている間は半分だけ傾けて、吹き飛んだことが絵が無くても分かるようにする。
        public const float DownTilt = 90f;
        public const float LaunchedTilt = 45f;

        // 仮の形 (StandInShapes) の色。差し替えたプレハブには付けない。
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
        public static readonly Color BarColor = new Color(0.3f, 0.95f, 0.4f);
        public static readonly Color FacingColor = new Color(1f, 1f, 1f);

        private readonly List<Actor> _enemies = new List<Actor>();
        private readonly List<Transform> _props = new List<Transform>();
        private readonly List<Transform> _pickups = new List<Transform>();
        private Look _look;
        private Material _material;
        private float _radius;
        private float _height;
        private Actor _player;

        public Transform Ground { get; private set; }

        public Transform Backdrop { get; private set; }

        public Transform Player => _player?.Piece;

        public IReadOnlyList<Transform> Props => _props;

        public IReadOnlyList<Transform> Pickups => _pickups;

        public int EnemyCount => _enemies.Count;

        public static Stage Create(Game game, Look look)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var root = new GameObject(StageName);
            var stage = root.AddComponent<Stage>();
            stage._look = look ?? new Look();
            stage._material = stage._look.Material.Asset;
            var tuning = game.Content.Tuning;
            stage._radius = tuning.BodyWidth / 2f;
            stage._height = tuning.BodyHeight;

            var spec = game.Stage;
            var width = spec.Right - spec.Left;
            var depth = tuning.LaneDepth + GroundFront + BackdropGap;
            stage.Ground = stage.Block(GroundName, stage._look.Ground.Asset, GroundColor);
            stage.Ground.localPosition = new Vector3((spec.Left + spec.Right) / 2f, -GroundThickness / 2f, (tuning.LaneDepth + BackdropGap - GroundFront) / 2f);
            stage.Ground.localScale = new Vector3(width, GroundThickness, depth);

            stage.Backdrop = stage.Block(BackdropName, stage._look.Backdrop.Asset, BackdropColor);
            stage.Backdrop.localPosition = new Vector3(
                (spec.Left + spec.Right) / 2f, BackdropHeight / 2f, tuning.LaneDepth + BackdropGap + (BackdropThickness / 2f));
            stage.Backdrop.localScale = new Vector3(width, BackdropHeight, BackdropThickness);

            stage._player = stage.MakeActor(PlayerName, stage._look.Player.Asset, PlayerColor);
            for (var i = 0; i < game.Props.Count; i++)
            {
                var prop = game.Props[i];
                var piece = stage.Thing(PropNamePrefix + i, stage._look.Prop.Asset, PropSize, PropColor);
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
                var piece = Thing(PickupNamePrefix + i, _look.ItemPrefab(pickup.Item.Id), PickupSize, ItemColor);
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
        public static Quaternion Pose(FighterState state, int facing)
        {
            float tilt;
            switch (state)
            {
                case FighterState.Down:
                case FighterState.Defeated:
                    tilt = DownTilt;
                    break;
                case FighterState.Launched:
                    tilt = LaunchedTilt;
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
            actor.Piece.localRotation = Pose(fighter.State, fighter.Facing);
            var fraction = fighter.MaxHealth > 0 ? Mathf.Clamp01((float)fighter.Health / fighter.MaxHealth) : 0f;
            actor.Bar.localScale = new Vector3(fraction, 1f, 1f);

            // 体が振り向いても倒れても、残りの長さを同じ向きで読めるよう、世界の向きにそろえる。
            actor.Bar.rotation = Quaternion.identity;
            actor.Bar.position = actor.Piece.position + new Vector3(0f, _height + BarGap, 0f);
            actor.Bar.gameObject.SetActive(!fighter.IsDefeated);
            if (actor.Tint != null)
            {
                actor.Tint.Color = Tint(fighter.State, rest);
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
            if (prefab != null)
            {
                Instantiate(prefab, piece, false).name = BodyName;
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

            var bar = new GameObject(BarName).transform;
            bar.SetParent(piece, false);
            if (_look.HealthBar.IsSet)
            {
                Instantiate(_look.HealthBar.Asset, bar, false).name = BodyName;
            }
            else
            {
                StandInShapes.Box(BodyName, bar, new Vector3(BarWidth, BarHeight, BarDepth), BarColor, _material);
            }

            return new Actor(piece, bar, tint);
        }

        private sealed class Actor
        {
            public Actor(Transform piece, Transform bar, StandInTint tint)
            {
                Piece = piece;
                Bar = bar;
                Tint = tint;
            }

            public Transform Piece { get; }

            public Transform Bar { get; }

            public StandInTint Tint { get; }
        }
    }
}
