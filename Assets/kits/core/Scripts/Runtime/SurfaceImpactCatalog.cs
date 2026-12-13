using System;
using System.Collections.Generic;
using GameKit.Core.Surfaces;
using UnityEngine;

namespace GameKit.Runtime.Surfaces
{
    // 引けた項目の空の欄は default から埋めない。材質ごとに「この材質は音だけ」などを決められるようにするため。空の欄は出さず鳴らさない。
    [CreateAssetMenu(fileName = "SurfaceImpactCatalog", menuName = "GameKit/Surface Impact Catalog")]
    public sealed class SurfaceImpactCatalog : ScriptableObject
    {
        public const string CatalogName = "SurfaceImpact";

        public static readonly string ResourcePath = CatalogResourcePath.For(CatalogName);

        [SerializeField, Tooltip("材質ごとの着弾の跡・エフェクト・音。材質の Id は重複させず、default を入れておく")]
        private List<SurfaceImpactAssets> _surfaces = new List<SurfaceImpactAssets>();

        public IReadOnlyList<SurfaceImpactAssets> Surfaces => _surfaces ??= new List<SurfaceImpactAssets>();

        // ゲームの中身のどこにカタログを入れるかはゲームごとに違うので、引き方を受け取る。中身に無ければ Resources の ResourcePath から読む。
        public static SurfaceImpactCatalog Load(Func<SurfaceImpactCatalog> fromContent)
        {
            return CatalogLoader.Load(fromContent, ResourcePath);
        }

        public static SurfaceImpactCatalog Load(Func<SurfaceImpactCatalog> fromContent, Func<string, SurfaceImpactCatalog> fromResources)
        {
            return CatalogLoader.Load(fromContent, ResourcePath, fromResources);
        }

        public void SetSurfaces(IEnumerable<SurfaceImpactAssets> surfaces)
        {
            _surfaces = surfaces == null ? new List<SurfaceImpactAssets>() : new List<SurfaceImpactAssets>(surfaces);
        }

        public bool TryGetSurface(string materialId, out SurfaceImpactAssets assets)
        {
            var id = SurfaceMaterialId.Normalize(materialId);
            foreach (var entry in Surfaces)
            {
                if (entry != null && string.Equals(entry.MaterialId, id, StringComparison.Ordinal))
                {
                    assets = entry;
                    return true;
                }
            }

            assets = null;
            return false;
        }

        public SurfaceImpactAssets Resolve(string materialId)
        {
            if (TryGetSurface(materialId, out var assets))
            {
                return assets;
            }

            return TryGetSurface(SurfaceMaterialId.DefaultId, out var fallback) ? fallback : null;
        }

        // カタログが無ければ null を返し、着弾の側は何も出さず鳴らさない。
        public static SurfaceImpactAssets Resolve(SurfaceImpactCatalog catalog, string materialId)
        {
            return catalog == null ? null : catalog.Resolve(materialId);
        }

        public void Validate()
        {
            var source = string.IsNullOrEmpty(name) ? "(unnamed surface impact catalog)" : name;
            var problems = new List<string>();

            if (Surfaces.Count == 0)
            {
                problems.Add("has no surfaces");
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < Surfaces.Count; i++)
            {
                var entry = Surfaces[i];
                if (entry == null)
                {
                    problems.Add($"surface #{i} is empty");
                    continue;
                }

                var label = $"surface #{i} ('{entry.MaterialId}')";
                if (!seen.Add(entry.MaterialId))
                {
                    problems.Add($"{label} uses a material id already used by another entry");
                }

                if (entry.Decal == null && !entry.EffectReference.IsSet && entry.Sound == null)
                {
                    problems.Add($"{label} has no decal, effect or sound");
                }

                if (!(entry.DecalSize > 0f) || float.IsInfinity(entry.DecalSize))
                {
                    problems.Add($"{label} decal size {entry.DecalSize} is not a finite number > 0");
                }
            }

            if (Surfaces.Count > 0 && !seen.Contains(SurfaceMaterialId.DefaultId))
            {
                problems.Add($"has no '{SurfaceMaterialId.DefaultId}' surface for materials without their own entry");
            }

            if (problems.Count > 0)
            {
                throw new CatalogValidationException($"surface impact catalog '{source}': {string.Join("; ", problems)}");
            }
        }
    }

    [Serializable]
    public sealed class SurfaceImpactAssets
    {
        public const float DefaultDecalSize = 0.12f;

        [SerializeField, Tooltip("材質の Id (SurfaceMaterial の Id と同じ値)。空なら default")]
        private string _materialId = SurfaceMaterialId.DefaultId;

        [SerializeField, Tooltip("着弾の跡の材質。四角い板に貼り、面の法線の側から見える。空なら跡を残さない")]
        private Material _decal;

        [SerializeField, Min(0.001f), Tooltip("着弾の跡の一辺の長さ (m)")]
        private float _decalSize = DefaultDecalSize;

        // 素のプレハブの欄を残したのは、この欄が入る前に作ったカタログの参照を外さないため。
        [SerializeField, Tooltip("当たったところに出すエフェクトのアセット。+Z を面の法線に向けて出す。置いてあれば下のプレハブより先に使う")]
        private EffectAsset _effectAsset;

        [SerializeField, Tooltip("当たったところに出すエフェクトのプレハブ。+Z を面の法線に向けて置く。エフェクトのアセットもこれも空なら出さない")]
        private GameObject _effect;

        [SerializeField, Tooltip("当たったときの音。空なら鳴らさない")]
        private AudioClip _sound;

        public SurfaceImpactAssets()
        {
        }

        public SurfaceImpactAssets(string materialId, Material decal, float decalSize, GameObject effect, AudioClip sound)
        {
            _materialId = SurfaceMaterialId.Normalize(materialId);
            _decal = decal;
            _decalSize = decalSize;
            _effect = effect;
            _sound = sound;
        }

        public SurfaceImpactAssets(string materialId, Material decal, float decalSize, EffectAsset effectAsset, GameObject effect, AudioClip sound)
            : this(materialId, decal, decalSize, effect, sound)
        {
            _effectAsset = effectAsset;
        }

        public string MaterialId => SurfaceMaterialId.Normalize(_materialId);

        // 破棄されたアセットや参照切れも空とみなし、使う側が ?. や is null で比べても黙れるよう、Unity の == null で null にそろえる。
        public Material Decal => _decal != null ? _decal : null;

        public float DecalSize => _decalSize;

        public EffectAsset EffectAsset => _effectAsset != null ? _effectAsset : null;

        public GameObject Effect => _effect != null ? _effect : null;

        public EffectReference EffectReference => new EffectReference(_effectAsset, _effect);

        // 中身の無いアセット (プレハブの空の PrefabEffectAsset など) は置かれていないとみなし、プレハブに回す。
        public EffectAsset PlayableEffectAsset => _effectAsset != null && _effectAsset.IsPlayable ? _effectAsset : null;

        public AudioClip Sound => _sound != null ? _sound : null;
    }
}
