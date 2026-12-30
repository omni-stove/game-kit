using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // OnTriggerEnter / Exit で数えないのは、ワープしたときや、範囲を無効にしたりシーンごと消したりしたときに Exit が来ず、数がずれるため。
    [DisallowMultipleComponent]
    [AddComponentMenu("GameKit/Music Area Zone")]
    public sealed class MusicAreaZone : MonoBehaviour
    {
        private static readonly List<MusicAreaZone> _zones = new List<MusicAreaZone>();

        [SerializeField, Tooltip("エリアの Id。MusicCatalog の Areas の Id と合わせる。離れた範囲に同じ Id を付ければ同じエリアになる")]
        private string _areaId = string.Empty;

        [SerializeField, Tooltip("範囲が重なったときの優先度。大きいほうを使う。平原の中の町なら町を大きくする")]
        private int _priority;

        private Collider[] _shapes;

        public string AreaId
        {
            get => SpecGuard.ReferenceId(_areaId);
            set => _areaId = value;
        }

        public int Priority
        {
            get => _priority;
            set => _priority = value;
        }

        public static string AreaAt(Vector3 position, string currentId)
        {
            MusicAreaZone best = null;
            foreach (var zone in _zones)
            {
                if (zone != null && zone.AreaId.Length > 0 && (best == null || zone.Beats(best, currentId)) && zone.Contains(position))
                {
                    best = zone;
                }
            }

            return best != null ? best.AreaId : string.Empty;
        }

        public void Attach()
        {
            if (_zones.Contains(this))
            {
                return;
            }

            _zones.Add(this);
            _shapes = Array.FindAll(GetComponents<Collider>(), CanMeasure);
            if (AreaId.Length == 0)
            {
                Debug.LogWarning(MusicPlaybackLog.ZoneWithoutId(name), this);
            }

            if (_shapes.Length == 0)
            {
                Debug.LogWarning(MusicPlaybackLog.ZoneWithoutShape(name), this);
            }
        }

        public void Detach()
        {
            _zones.Remove(this);
        }

        public bool Contains(Vector3 position)
        {
            foreach (var shape in _shapes ?? Array.Empty<Collider>())
            {
                // 無効な Collider の ClosestPoint は渡した位置をそのまま返し、中にいるように見えるので先に除く。
                if (shape != null && shape.enabled && shape.bounds.Contains(position) && (shape.ClosestPoint(position) - position).sqrMagnitude < 1e-6f)
                {
                    return true;
                }
            }

            return false;
        }

        // ドメインの再読み込みを切った Play で、前の Play の範囲への参照が残らないようにする。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            _zones.Clear();
        }

        private void OnEnable()
        {
            Attach();
        }

        private void OnDisable()
        {
            Detach();
        }

        // 同じ優先度なら今のエリアを保つ。どちらでもなければ、読み込んだ順で結果が変わらないよう Id の順で決める。
        private bool Beats(MusicAreaZone other, string currentId)
        {
            if (_priority != other._priority)
            {
                return _priority > other._priority;
            }

            var isCurrent = AreaId == currentId;
            var otherIsCurrent = other.AreaId == currentId;
            return isCurrent != otherIsCurrent ? isCurrent : string.CompareOrdinal(AreaId, other.AreaId) < 0;
        }

        // ClosestPoint は凸でないメッシュと地形では使えず、エラーになる。
        private static bool CanMeasure(Collider shape)
        {
            return shape is BoxCollider || shape is SphereCollider || shape is CapsuleCollider || (shape is MeshCollider mesh && mesh.convex);
        }
    }
}
