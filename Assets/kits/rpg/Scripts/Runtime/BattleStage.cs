using System;
using System.Collections.Generic;
using GameKit.Runtime;
using Rpg.Core;
using UnityEngine;

namespace Rpg.Runtime
{
    // 敵を横一列に並べ、攻撃で前に出る・ダメージで揺れる・倒れて消える動きを付ける。仲間は画面の部品の行で見せるので、ここには並べない。
    // 列はカメラの前に置いてカメラと同じ向きにし、カメラの位置や向きを変えずに使えるようにする。
    [DisallowMultipleComponent]
    public sealed class BattleStage : MonoBehaviour
    {
        public const string FigurePrefix = "Enemy ";

        private readonly List<Figure> _figures = new List<Figure>();
        private BattleLook _look = new BattleLook();

        public BattleLook Look => _look;

        public int Count => _figures.Count;

        public static BattleStage Create(Transform parent, BattleLook look)
        {
            var holder = new GameObject("BattleStage");
            holder.transform.SetParent(parent, false);
            var stage = holder.AddComponent<BattleStage>();
            stage.Use(look);
            return stage;
        }

        public void Use(BattleLook look)
        {
            _look = look ?? throw new ArgumentNullException(nameof(look));
        }

        public void Aim(Camera camera)
        {
            if (camera == null)
            {
                return;
            }

            var view = camera.transform;
            transform.SetPositionAndRotation(view.position + (view.forward * _look.StageDistance) - (view.up * _look.StageDrop), view.rotation);
        }

        public void Show(IReadOnlyList<Battler> troop)
        {
            if (troop == null)
            {
                throw new ArgumentNullException(nameof(troop));
            }

            Clear();
            for (var i = 0; i < troop.Count; i++)
            {
                var battler = troop[i];
                var root = new GameObject(FigurePrefix + battler.Id).transform;
                root.SetParent(transform, false);
                var home = new Vector3((i - ((troop.Count - 1) / 2f)) * _look.EnemySpacing, 0f, 0f);
                root.localPosition = home;
                var body = BuildBody(root, battler.Enemy.Id);
                var figure = new Figure(battler.Id, root, body, home);
                if (battler.IsDown)
                {
                    root.gameObject.SetActive(false);
                    figure.Gone = true;
                }

                _figures.Add(figure);
            }
        }

        public void Clear()
        {
            foreach (var figure in _figures)
            {
                if (figure.Root != null)
                {
                    Discard(figure.Root.gameObject);
                }
            }

            _figures.Clear();
        }

        public Transform FigureOf(string battlerId)
        {
            return Find(battlerId)?.Root;
        }

        public bool IsGone(string battlerId)
        {
            var figure = Find(battlerId);
            return figure == null || figure.Gone;
        }

        // ダメージの数を出す所。敵の頭の上
        public Vector3? TopOf(string battlerId)
        {
            var figure = Find(battlerId);
            if (figure == null)
            {
                return null;
            }

            return figure.Root.TransformPoint(new Vector3(0f, _look.EnemyHeight, 0f));
        }

        public void Lunge(string battlerId)
        {
            var figure = Find(battlerId);
            if (figure != null && !figure.Gone)
            {
                figure.LungeLeft = _look.StepSeconds;
            }
        }

        public void Shake(string battlerId)
        {
            var figure = Find(battlerId);
            if (figure != null && !figure.Gone)
            {
                figure.ShakeLeft = _look.StepSeconds;
            }
        }

        public void Fall(string battlerId)
        {
            var figure = Find(battlerId);
            if (figure != null && !figure.Gone && figure.FallElapsed < 0f)
            {
                figure.FallElapsed = 0f;
            }
        }

        public void Animate(float deltaSeconds)
        {
            var step = _look.StepSeconds;
            foreach (var figure in _figures)
            {
                if (figure.Gone)
                {
                    continue;
                }

                var offset = Vector3.zero;
                if (figure.LungeLeft > 0f)
                {
                    figure.LungeLeft = Mathf.Max(0f, figure.LungeLeft - deltaSeconds);
                    var t = step > 0f ? 1f - (figure.LungeLeft / step) : 1f;

                    // カメラは +z を向いているので、前へ出るのはカメラへ寄る -z
                    offset.z -= Mathf.Sin(t * Mathf.PI) * _look.LungeDistance;
                }

                if (figure.ShakeLeft > 0f)
                {
                    figure.ShakeLeft = Mathf.Max(0f, figure.ShakeLeft - deltaSeconds);
                    var t = step > 0f ? 1f - (figure.ShakeLeft / step) : 1f;
                    offset.x += Mathf.Sin(t * Mathf.PI * 6f) * (1f - t) * _look.ShakeDistance;
                }

                figure.Root.localPosition = figure.Home + offset;

                if (figure.FallElapsed >= 0f)
                {
                    figure.FallElapsed += deltaSeconds;
                    var fall = _look.FallSeconds;
                    var left = fall > 0f ? Mathf.Clamp01(1f - (figure.FallElapsed / fall)) : 0f;
                    figure.Body.localScale = new Vector3(figure.BodyScale.x, figure.BodyScale.y * left, figure.BodyScale.z);
                    if (left <= 0f)
                    {
                        figure.Gone = true;
                        figure.Root.gameObject.SetActive(false);
                    }
                }
            }
        }

        private void OnDestroy()
        {
            _figures.Clear();
        }

        private Figure Find(string battlerId)
        {
            foreach (var figure in _figures)
            {
                if (string.Equals(figure.BattlerId, battlerId, StringComparison.Ordinal))
                {
                    return figure;
                }
            }

            return null;
        }

        private Transform BuildBody(Transform root, string enemyId)
        {
            var height = _look.EnemyHeight;
            var sprite = _look.EnemySprite(enemyId);
            if (sprite != null)
            {
                var holder = new GameObject("Sprite");
                holder.transform.SetParent(root, false);
                holder.AddComponent<SpriteRenderer>().sprite = sprite;
                var size = sprite.bounds.size.y;
                var scale = size > 0f ? height / size : 1f;
                holder.transform.localScale = new Vector3(scale, scale, scale);
                return holder.transform;
            }

            // 仮の箱は縮めるときに足元を残したいので、中心を原点にした箱を足元を原点にした入れ物に入れる。
            var pivot = new GameObject("StandIn").transform;
            pivot.SetParent(root, false);
            var material = _look.Material.IsSet ? _look.Material.Asset : StandInShapes.FallbackMaterial();
            var box = StandInShapes.Box("Body", pivot, new Vector3(height * 0.8f, height, height * 0.3f), _look.StandInColor, material);
            box.transform.localPosition = new Vector3(0f, height / 2f, 0f);
            return pivot;
        }

        private static void Discard(GameObject target)
        {
            // EditMode のテストでは Destroy が使えないので、Play 中でないときは DestroyImmediate で消す。
            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }

        private sealed class Figure
        {
            public Figure(string battlerId, Transform root, Transform body, Vector3 home)
            {
                BattlerId = battlerId;
                Root = root;
                Body = body;
                Home = home;
                BodyScale = body.localScale;
            }

            public string BattlerId { get; }

            public Transform Root { get; }

            public Transform Body { get; }

            public Vector3 Home { get; }

            public Vector3 BodyScale { get; }

            public float LungeLeft { get; set; }

            public float ShakeLeft { get; set; }

            // 倒れ始めてからの秒。倒れていなければ負
            public float FallElapsed { get; set; } = -1f;

            public bool Gone { get; set; }
        }
    }
}
