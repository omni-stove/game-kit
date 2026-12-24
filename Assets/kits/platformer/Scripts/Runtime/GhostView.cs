using System;
using GameKit.Runtime;
using Platformer.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Platformer.Runtime
{
    // 一番速くゴールした回の自機の姿。ゴーストの Game の自機を、遊ぶ人と同じ部屋にいる間だけ映す。
    // 当たりも音も持たせないのは、ゴーストが遊ぶ人の進行に何も返さないようにするため。
    public sealed class GhostView : MonoBehaviour
    {
        public const string ObjectName = "Ghost";
        public const string BodyName = Stage.BodyName;
        public const string ShapeName = Stage.ShapeName;
        public const string FacingName = Stage.FacingName;

        // 自機 (0) より奥、部屋の背景 (Stage.BackdropDepth) より手前に置き、重なったときに自機を隠さない。
        public const float Depth = 0.3f;

        public const float StandInAlpha = 0.35f;

        private const string _transparentKeyword = "_SURFACE_TYPE_TRANSPARENT";

        public static readonly Color StandInColor = new Color(Stage.PlayerColor.r, Stage.PlayerColor.g, Stage.PlayerColor.b, StandInAlpha);
        public static readonly Color StandInFacingColor = new Color(Stage.FacingColor.r, Stage.FacingColor.g, Stage.FacingColor.b, StandInAlpha);

        private static readonly int _surfaceId = Shader.PropertyToID("_Surface");
        private static readonly int _blendId = Shader.PropertyToID("_Blend");
        private static readonly int _srcBlendId = Shader.PropertyToID("_SrcBlend");
        private static readonly int _dstBlendId = Shader.PropertyToID("_DstBlend");
        private static readonly int _srcBlendAlphaId = Shader.PropertyToID("_SrcBlendAlpha");
        private static readonly int _dstBlendAlphaId = Shader.PropertyToID("_DstBlendAlpha");
        private static readonly int _zWriteId = Shader.PropertyToID("_ZWrite");

        private Transform _body;
        private SpriteFlipbook _flipbook;
        private Material _standInMaterial;

        public Transform Body => _body;

        public bool IsStandIn { get; private set; }

        public bool IsShown => _body != null && _body.gameObject.activeSelf;

        // 仮の形に使う半透明の材質。差し替えの prefab を使うときは null。
        public Material StandInMaterial => _standInMaterial;

        public SpriteFlipbook Flipbook => _flipbook;

        public static GhostView Create(Look look, Spec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            var view = new GameObject(ObjectName).AddComponent<GhostView>();
            view.Build(look ?? new Look(), spec);
            return view;
        }

        // 部屋は Id で比べる。遊ぶ人とゴーストは別の Game なので、同じ部屋でも RoomSpec を分け合うとは限らないため。
        public void Sync(GhostRun ghost, Game player)
        {
            if (_body == null)
            {
                return;
            }

            var shown = ghost != null && player != null && string.Equals(ghost.Game.Room.Id, player.Room.Id, StringComparison.Ordinal);
            _body.gameObject.SetActive(shown);
            if (!shown)
            {
                return;
            }

            var game = ghost.Game;
            var feet = game.Player.Body.Feet;
            transform.localPosition = new Vector3(feet.X, feet.Y, Depth);
            transform.localRotation = game.Player.Facing < 0 ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            if (_flipbook != null)
            {
                var clipId = ActorStates.ClipFor(game.Spec.FlipbookStates, ActorStates.Of(game));
                if (clipId.Length > 0)
                {
                    _flipbook.Play(clipId);
                }
            }
        }

        // 他のシェーダーの材質では無い項目への書き込みは無視されるので、描画が変わらないだけで壊れない。
        public static void MakeTranslucent(Material material)
        {
            if (material == null)
            {
                throw new ArgumentNullException(nameof(material));
            }

            material.SetFloat(_surfaceId, 1f);
            material.SetFloat(_blendId, 0f);
            material.SetFloat(_srcBlendId, (float)BlendMode.SrcAlpha);
            material.SetFloat(_dstBlendId, (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat(_srcBlendAlphaId, (float)BlendMode.One);
            material.SetFloat(_dstBlendAlphaId, (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat(_zWriteId, 0f);
            material.EnableKeyword(_transparentKeyword);
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
        }

        private void Build(Look look, Spec spec)
        {
            var prefab = look.Ghost.Asset;
            if (prefab != null)
            {
                var swapped = Instantiate(prefab, transform, false);
                swapped.name = BodyName;
                _body = swapped.transform;
                _flipbook = _body.GetComponentInChildren<SpriteFlipbook>(true);
                IsStandIn = false;
            }
            else
            {
                BuildStandIn(look, spec);
                IsStandIn = true;
            }

            _body.gameObject.SetActive(false);
        }

        // 共有の仮の材質や差し替えの材質を書き換えないよう、複製を半透明にして使う。
        private void BuildStandIn(Look look, Spec spec)
        {
            var source = StandInShapes.UnlitMaterial(look.Material.Asset);
            if (source != null)
            {
                _standInMaterial = new Material(source) { name = ObjectName, hideFlags = HideFlags.DontSave };
                MakeTranslucent(_standInMaterial);
            }

            _body = new GameObject(BodyName).transform;
            _body.SetParent(transform, false);
            var width = spec.BodyWidth;
            var height = spec.BodyHeight;
            var shape = StandInShapes.Box(ShapeName, _body, new Vector3(width, height, Stage.ActorThickness), StandInColor, _standInMaterial);
            shape.transform.localPosition = new Vector3(0f, height / 2f, 0f);
            Quiet(shape);

            var nose = StandInShapes.Box(FacingName, _body, new Vector3(width * 0.3f, width * 0.3f, Stage.ActorThickness * 1.1f), StandInFacingColor, _standInMaterial);
            nose.transform.localPosition = new Vector3(width / 2f, height * 0.75f, 0f);
            Quiet(nose);
        }

        // 半透明の姿が影を落とすと、透けているのに床へ濃い影が出る。
        private static void Quiet(GameObject shape)
        {
            var renderer = shape.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        private void OnDestroy()
        {
            if (_standInMaterial != null)
            {
                UnityObjects.DestroySafely(_standInMaterial);
                _standInMaterial = null;
            }
        }
    }
}
