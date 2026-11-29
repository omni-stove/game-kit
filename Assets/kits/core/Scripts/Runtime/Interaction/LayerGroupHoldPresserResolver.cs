using UnityEngine;

namespace GameKit.Runtime
{
    [DisallowMultipleComponent]
    public sealed class LayerGroupHoldPresserResolver : MonoBehaviour, IGroupHoldPresserResolver
    {
        [SerializeField, Tooltip("この端末の入力で押す人とみなす Collider のレイヤー")]
        private LayerMask _layers;

        public LayerMask Layers
        {
            get => _layers;
            set => _layers = value;
        }

        public bool TryResolvePresser(Collider other, out GameObject presser)
        {
            if (other == null || (_layers.value & (1 << other.gameObject.layer)) == 0)
            {
                presser = null;
                return false;
            }

            presser = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
            return true;
        }
    }
}
