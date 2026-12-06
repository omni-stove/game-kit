using System;
using Adv.Core;
using GameKit.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Adv.Runtime
{
    // 原点を画面の中心にして、背景・立ち絵・手に入れた証拠品のアイコンを並べる。正投影のカメラで -z の側から見る。
    // 奥行きで重なりを決めるのは、Sprite と仮の形 (メッシュ) が混ざっても同じ順に重なるようにするため。
    [DisallowMultipleComponent]
    public sealed class NovelStageView : MonoBehaviour
    {
        public const string BackgroundName = "Background";
        public const string PortraitName = "Portrait";
        public const string EvidenceIconName = "EvidenceIcon";

        public const float BackgroundDepth = 2f;
        public const float PortraitDepth = 1f;
        public const float EvidenceIconDepth = 0f;
        public const float CameraDistance = 10f;

        // 仮の形の板の厚さ。カメラから見えない向きなので薄ければよい。
        public const float StandInThickness = 0.01f;
        public const float StandInPortraitWidthRatio = 0.18f;

        private Look _look = new Look();
        private float _aspect = 16f / 9f;

        // 立ち絵の出具合。0 で下がり切り、1 で出切る。
        private float _portraitShown;
        private bool _portraitLeaving;
        private float _evidenceRemaining;

        public Look Look => _look;

        public GameObject Background { get; private set; }

        public string PlaceId { get; private set; } = string.Empty;

        public GameObject Portrait { get; private set; }

        public string CharacterId { get; private set; } = string.Empty;

        public string ExpressionId { get; private set; } = string.Empty;

        public float PortraitShown => _portraitShown;

        public bool IsPortraitMoving => Portrait != null && (_portraitLeaving ? _portraitShown > 0f : _portraitShown < 1f);

        public GameObject EvidenceIcon { get; private set; }

        public string EvidenceId { get; private set; } = string.Empty;

        public float ViewWidth => _look.ViewHeight * _aspect;

        public static NovelStageView Create(Transform parent, Look look)
        {
            var view = new GameObject("NovelStage").AddComponent<NovelStageView>();
            view.transform.SetParent(parent, false);
            view.Use(look);
            return view;
        }

        public void Use(Look look)
        {
            _look = look ?? throw new ArgumentNullException(nameof(look));
        }

        // カメラを原点の正面に置き、Look の高さが縦いっぱいに映るようにする。
        public void Aim(Camera camera)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            camera.orthographic = true;
            camera.orthographicSize = _look.ViewHeight / 2f;
            camera.transform.SetPositionAndRotation(transform.position - new Vector3(0f, 0f, CameraDistance), Quaternion.identity);
            Fit(camera.aspect);
        }

        // 画面の縦横比が変わったら、背景を横に合わせて作り直す。
        public void Fit(float aspect)
        {
            if (float.IsNaN(aspect) || float.IsInfinity(aspect) || aspect <= 0f || Mathf.Approximately(aspect, _aspect))
            {
                return;
            }

            _aspect = aspect;
            BuildBackground();
            PlaceEvidenceIcon();
        }

        // 空の Id なら背景を消す。
        public void ShowPlace(string placeId)
        {
            var id = placeId ?? string.Empty;
            if (string.Equals(id, PlaceId, StringComparison.Ordinal) && (Background != null || id.Length == 0))
            {
                return;
            }

            PlaceId = id;
            BuildBackground();
        }

        // NovelCast が返した替わり方に合わせて立ち絵を替える。
        public void ShowPortrait(NovelCastChange change, string characterId, string expressionId)
        {
            switch (change)
            {
                case NovelCastChange.None:
                    return;
                case NovelCastChange.Exited:
                    HidePortrait();
                    return;
                case NovelCastChange.Expression:
                    // 出入りの途中で表情だけを替えても、出具合はそのまま続ける。
                    BuildPortrait(characterId, expressionId);
                    return;
                default:
                    // 別の人物に替わるときは、前の人物を待たずに消してから出す。下がり切るのを待つと、台詞と立ち絵がずれるため。
                    BuildPortrait(characterId, expressionId);
                    _portraitLeaving = false;
                    _portraitShown = _look.PortraitEnterSeconds > 0f ? 0f : 1f;
                    PlacePortrait();
                    return;
            }
        }

        public void HidePortrait()
        {
            if (Portrait == null)
            {
                return;
            }

            _portraitLeaving = true;
            if (_look.PortraitExitSeconds <= 0f)
            {
                _portraitShown = 0f;
                RemovePortrait();
                return;
            }

            PlacePortrait();
        }

        public void ShowEvidence(string evidenceId)
        {
            if (string.IsNullOrEmpty(evidenceId))
            {
                throw new ArgumentException("the evidence id must not be empty", nameof(evidenceId));
            }

            Discard(EvidenceIcon);
            EvidenceId = evidenceId;
            _evidenceRemaining = _look.EvidenceShowSeconds;
            var size = _look.EvidenceIconSize;
            var sprite = _look.EvidenceSprite(evidenceId);
            EvidenceIcon = sprite != null
                ? SpriteShape(EvidenceIconName, sprite, 2)
                : StandInShapes.Box(EvidenceIconName, transform, new Vector3(size, size, StandInThickness), StandInColor(evidenceId, 0.6f, 0.95f), ShapeMaterial());
            if (sprite != null)
            {
                var bounds = sprite.bounds.size;
                var scale = size / Mathf.Max(Mathf.Max(bounds.x, bounds.y), 1e-4f);
                EvidenceIcon.transform.localScale = new Vector3(scale, scale, 1f);
            }

            PlaceEvidenceIcon();
            if (_evidenceRemaining <= 0f)
            {
                HideEvidence();
            }
        }

        public void HideEvidence()
        {
            Discard(EvidenceIcon);
            EvidenceIcon = null;
            EvidenceId = string.Empty;
            _evidenceRemaining = 0f;
        }

        // 1 フレーム分の出入りを進める。入力機器や Time を読まずに経過秒を受けるのは、EditMode のテストからも同じ手順で進めるため。
        public void Animate(float deltaSeconds)
        {
            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            if (Portrait != null)
            {
                var seconds = _portraitLeaving ? _look.PortraitExitSeconds : _look.PortraitEnterSeconds;
                var step = seconds > 0f ? deltaSeconds / seconds : 1f;
                _portraitShown = Mathf.Clamp01(_portraitShown + (_portraitLeaving ? -step : step));
                if (_portraitLeaving && _portraitShown <= 0f)
                {
                    RemovePortrait();
                }
                else
                {
                    PlacePortrait();
                }
            }

            if (EvidenceIcon != null)
            {
                _evidenceRemaining -= deltaSeconds;
                if (_evidenceRemaining <= 0f)
                {
                    HideEvidence();
                }
            }
        }

        // 同じ Id には毎回同じ色を付け、場所や人物が替わったことが仮の形でも分かるようにする。
        public static Color StandInColor(string id, float saturation, float value)
        {
            return Color.HSVToRGB((StandInHash(id) % 360u) / 360f, saturation, value);
        }

        private void BuildBackground()
        {
            Discard(Background);
            Background = null;
            var id = PlaceId;
            if (id.Length == 0)
            {
                return;
            }

            var height = _look.ViewHeight;
            var width = ViewWidth;
            var sprite = _look.BackgroundSprite(id);
            Background = sprite != null
                ? SpriteShape(BackgroundName, sprite, 0)
                : StandInShapes.Box(BackgroundName, transform, new Vector3(width, height, StandInThickness), StandInColor(id, 0.25f, 0.55f), ShapeMaterial());
            Background.transform.localPosition = new Vector3(0f, 0f, BackgroundDepth);
            if (sprite != null)
            {
                // 縦横比の違う絵でも隙間が出ないよう、はみ出す側に合わせて覆う。
                var size = sprite.bounds.size;
                var scale = Mathf.Max(width / Mathf.Max(size.x, 1e-4f), height / Mathf.Max(size.y, 1e-4f));
                Background.transform.localScale = new Vector3(scale, scale, 1f);
            }
        }

        private void BuildPortrait(string characterId, string expressionId)
        {
            if (string.IsNullOrEmpty(characterId))
            {
                throw new ArgumentException("the character id must not be empty", nameof(characterId));
            }

            Discard(Portrait);
            CharacterId = characterId;
            ExpressionId = expressionId ?? string.Empty;
            var height = _look.PortraitHeight;
            var sprite = _look.PortraitSprite(CharacterId, ExpressionId);
            if (sprite != null)
            {
                Portrait = SpriteShape(PortraitName, sprite, 1);
                var scale = height / Mathf.Max(sprite.bounds.size.y, 1e-4f);
                Portrait.transform.localScale = new Vector3(scale, scale, 1f);
            }
            else
            {
                // 仮の形は表情の Id で明るさを変え、表情が替わったことを見分けられるようにする。
                var color = StandInColor(CharacterId, 0.5f, 0.6f + Shade(ExpressionId));
                var holder = new GameObject(PortraitName);
                holder.transform.SetParent(transform, false);
                var body = StandInShapes.Capsule(
                    PortraitName + " (stand-in)", holder.transform, height * StandInPortraitWidthRatio, height, color, ShapeMaterial());
                body.transform.localPosition = new Vector3(0f, height / 2f, 0f);
                Portrait = holder;
            }

            PlacePortrait();
        }

        // 足元を画面の下端に置き、出具合が 0 に近いほど右へずらす。Sprite は出具合で透かす。
        private void PlacePortrait()
        {
            if (Portrait == null)
            {
                return;
            }

            var offset = (1f - _portraitShown) * _look.PortraitSlide;
            Portrait.transform.localPosition = new Vector3(offset, -_look.ViewHeight / 2f, PortraitDepth);
            var renderer = Portrait.GetComponent<SpriteRenderer>();
            if (renderer != null)
            {
                var color = renderer.color;
                color.a = _portraitShown;
                renderer.color = color;
            }
        }

        private void PlaceEvidenceIcon()
        {
            if (EvidenceIcon == null)
            {
                return;
            }

            var size = _look.EvidenceIconSize;
            EvidenceIcon.transform.localPosition = new Vector3((ViewWidth / 2f) - size, (_look.ViewHeight / 2f) - size, EvidenceIconDepth);
        }

        private void RemovePortrait()
        {
            Discard(Portrait);
            Portrait = null;
            CharacterId = string.Empty;
            ExpressionId = string.Empty;
            _portraitLeaving = false;
        }

        private GameObject SpriteShape(string name, Sprite sprite, int order)
        {
            var shape = new GameObject(name);
            shape.transform.SetParent(transform, false);
            var renderer = shape.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return shape;
        }

        private Material ShapeMaterial()
        {
            return _look.Material.Resolve(StandInShapes.FallbackMaterial);
        }

        // 0 から 0.3 まで、表情ごとに決まった明るさの足し分
        private static float Shade(string expressionId)
        {
            return string.IsNullOrEmpty(expressionId) ? 0f : (StandInHash(expressionId) % 4u) * 0.1f;
        }

        // string.GetHashCode を使わないのは、実行ごとに値が変わる実装があり、Play のたびに色が替わるため。
        private static uint StandInHash(string id)
        {
            var hash = 2166136261u;
            foreach (var c in id ?? string.Empty)
            {
                hash = (hash ^ c) * 16777619u;
            }

            return hash;
        }

        private static void Discard(Object made)
        {
            if (made == null)
            {
                return;
            }

            // EditMode のテストでは Destroy が使えないので、Play 中でないときは DestroyImmediate で消す。
            if (Application.isPlaying)
            {
                Destroy(made);
            }
            else
            {
                DestroyImmediate(made);
            }
        }
    }
}
