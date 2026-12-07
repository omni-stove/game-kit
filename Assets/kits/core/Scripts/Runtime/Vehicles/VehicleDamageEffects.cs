using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 乗り物の段階 (Vehicle.DamageStageChanged) を見るだけの部品に分けたのは、ゲームが演出を丸ごと別の部品に替えられるようにするため。
    [DisallowMultipleComponent]
    public sealed class VehicleDamageEffects : MonoBehaviour
    {
        public const string SmokeStandInName = "SmokeStandIn";
        public const string FireStandInName = "FireStandIn";

        public static readonly Color DefaultWreckTint = new Color(0.12f, 0.11f, 0.1f);
        public static readonly Color DefaultSmokeStandInColor = new Color(0.35f, 0.35f, 0.35f);
        public static readonly Color DefaultFireStandInColor = new Color(1f, 0.45f, 0.1f);

        // プレハブが空のときの仮の煙と火の大きさ (m)。乗り物の原点の上に置く。
        public const float DefaultStandInSize = 0.6f;
        public const float DefaultStandInLift = 1.5f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField, Tooltip("演出を出す乗り物。空なら親階層から探す")]
        private Vehicle _vehicle;

        [SerializeField, Tooltip("煙の段階から出す演出のプレハブ。空なら灰色の仮の形を出す")]
        private GameObject _smokePrefab;

        [SerializeField, Tooltip("燃えている段階で出す演出のプレハブ。空なら橙色の仮の形を出す")]
        private GameObject _firePrefab;

        [SerializeField, Tooltip("爆発した後に置く残骸のプレハブ。置くと乗り物の見た目を隠す。空なら乗り物の見た目を焦げた色にする")]
        private GameObject _wreckPrefab;

        [SerializeField, Tooltip("煙と火を出す位置。空なら乗り物の原点")]
        private Transform _effectAnchor;

        [SerializeField, Tooltip("残骸のプレハブが無いときに、乗り物の見た目に塗る色")]
        private Color _wreckTint = DefaultWreckTint;

        [SerializeField, Tooltip("仮の形を塗る材質。空なら仮の形の既定の材質")]
        private Material _standInMaterial;

        [SerializeField, Tooltip("煙のプレハブが無いときの仮の形の色")]
        private Color _smokeStandInColor = DefaultSmokeStandInColor;

        [SerializeField, Tooltip("火のプレハブが無いときの仮の形の色")]
        private Color _fireStandInColor = DefaultFireStandInColor;

        [SerializeField, Min(0.01f), Tooltip("仮の煙と火の大きさ (m)")]
        private float _standInSize = DefaultStandInSize;

        [SerializeField, Min(0f), Tooltip("仮の煙と火を、煙と火を出す位置からどれだけ上に置くか (m)")]
        private float _standInLift = DefaultStandInLift;

        private Vehicle _attached;
        private GameObject _smoke;
        private GameObject _fire;
        private GameObject _wreck;
        private bool _wreckShown;

        public Vehicle Vehicle => _attached;

        public GameObject SmokeInstance => _smoke;

        public GameObject FireInstance => _fire;

        public GameObject WreckInstance => _wreck;

        public bool IsWreckShown => _wreckShown;

        private Transform Root => _attached != null ? _attached.transform : transform;

        public GameObject SmokePrefab
        {
            get => _smokePrefab;
            set => _smokePrefab = value;
        }

        public GameObject FirePrefab
        {
            get => _firePrefab;
            set => _firePrefab = value;
        }

        public GameObject WreckPrefab
        {
            get => _wreckPrefab;
            set => _wreckPrefab = value;
        }

        public Transform EffectAnchor
        {
            get => _effectAnchor;
            set => _effectAnchor = value;
        }

        private void OnEnable()
        {
            var vehicle = _vehicle != null ? _vehicle : GetComponentInParent<Vehicle>();
            if (vehicle == null)
            {
                Debug.LogWarning($"{Vehicle.LogTag} '{name}' の VehicleDamageEffects に乗り物がありません。", this);
                return;
            }

            Attach(vehicle);
        }

        private void OnDisable()
        {
            Detach();
        }

        // Edit Mode では OnEnable が走らないので、組み立てる側やテストが直接つなげるようにする。
        public void Attach(Vehicle vehicle)
        {
            if (vehicle == null)
            {
                throw new ArgumentNullException(nameof(vehicle));
            }

            Detach();
            _vehicle = vehicle;
            _attached = vehicle;
            _attached.DamageStageChanged += OnStageChanged;
            Show(vehicle.DamageStage);
        }

        public void Detach()
        {
            if (_attached != null)
            {
                _attached.DamageStageChanged -= OnStageChanged;
            }

            _attached = null;
        }

        public void Show(VehicleDamageStage stage)
        {
            if (!Enum.IsDefined(typeof(VehicleDamageStage), stage))
            {
                throw new ArgumentOutOfRangeException(nameof(stage), stage, "stage is not a defined VehicleDamageStage");
            }

            if (VehiclePresentation.IsDisabled)
            {
                return;
            }

            _smoke = Toggle(_smoke, _smokePrefab, stage >= VehicleDamageStage.Smoking, SmokeStandInName, _smokeStandInColor);
            _fire = Toggle(_fire, _firePrefab, stage == VehicleDamageStage.Burning, FireStandInName, _fireStandInColor);
            if (stage == VehicleDamageStage.Destroyed && !_wreckShown)
            {
                ShowWreck();
            }
        }

        private void OnStageChanged(Vehicle vehicle, VehicleDamageStage stage)
        {
            Show(stage);
        }

        private GameObject Toggle(GameObject instance, GameObject prefab, bool wanted, string standInName, Color standInColor)
        {
            if (!wanted)
            {
                UnityObjects.DestroySafely(instance);
                return null;
            }

            if (instance != null)
            {
                return instance;
            }

            var anchor = _effectAnchor != null ? _effectAnchor : Root;
            if (prefab != null)
            {
                return Instantiate(prefab, anchor.position, anchor.rotation, anchor);
            }

            var size = Mathf.Max(0.01f, _standInSize);
            var standIn = StandInShapes.Box(standInName, anchor, Vector3.one * size, standInColor, _standInMaterial);
            standIn.transform.position = anchor.position + (Vector3.up * _standInLift);
            return standIn;
        }

        private void ShowWreck()
        {
            _wreckShown = true;
            var root = Root;
            var renderers = OwnRenderers(root);
            if (_wreckPrefab != null)
            {
                _wreck = Instantiate(_wreckPrefab, root.position, root.rotation, root);
                foreach (var renderer in renderers)
                {
                    renderer.enabled = false;
                }

                return;
            }

            // 共有マテリアルを塗り替えると同じマテリアルのほかの物まで焦げるので、この乗り物の Renderer だけ上書きで塗る。
            var block = new MaterialPropertyBlock();
            foreach (var renderer in renderers)
            {
                renderer.GetPropertyBlock(block);
                block.SetColor(BaseColorId, _wreckTint);
                block.SetColor(ColorId, _wreckTint);
                renderer.SetPropertyBlock(block);
            }
        }

        private List<Renderer> OwnRenderers(Transform root)
        {
            var result = new List<Renderer>();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.enabled && !IsUnder(renderer.transform, _smoke) && !IsUnder(renderer.transform, _fire) && !IsUnder(renderer.transform, _wreck) && !IsUnderNestedVehicle(renderer.transform, root))
                {
                    result.Add(renderer);
                }
            }

            return result;
        }

        // 荷台に載せた別の乗り物は、その乗り物の段階で見た目が変わる。
        private static bool IsUnderNestedVehicle(Transform child, Transform root)
        {
            for (var current = child; current != null && current != root; current = current.parent)
            {
                if (current.GetComponent<Vehicle>() != null)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsUnder(Transform child, GameObject instance)
        {
            return instance != null && child.IsChildOf(instance.transform);
        }
    }
}
