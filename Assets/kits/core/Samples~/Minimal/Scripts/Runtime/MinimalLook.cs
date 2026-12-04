using System;
using GameKit.Runtime;
using UnityEngine;

namespace GameKit.Samples.Minimal
{
    // 差し替えのプレハブの原点を足元にそろえるのは、仮の形 (GameKit.Runtime の StandInShapes) と同じ置き方で入れ替えられるようにするため。
    [Serializable]
    public sealed class MinimalLook
    {
        [SerializeField]
        private AssetOverride<GameObject> _floor;

        [SerializeField]
        private AssetOverride<GameObject> _player;

        [SerializeField]
        private AssetOverride<GameObject> _target;

        [SerializeField, Tooltip("敵でない的の形。空なら色を変えた仮の形を作る")]
        private AssetOverride<GameObject> _friendlyTarget;

        [SerializeField]
        private AssetOverride<Material> _material;

        [SerializeField, Tooltip("的に当てたときの音。空ならコードで短い音を作る")]
        private AssetOverride<AudioClip> _hitSound;

        [SerializeField, Tooltip("ファストトラベルの移動先の目印。空なら床に置く薄い板の仮の形を作る")]
        private AssetOverride<GameObject> _travelPoint;

        public MinimalLook()
        {
        }

        public MinimalLook(GameObject floor, GameObject player, GameObject target, Material material)
            : this(floor, player, target, null, material, null)
        {
        }

        public MinimalLook(GameObject floor, GameObject player, GameObject target, GameObject friendlyTarget, Material material, AudioClip hitSound)
        {
            _floor = floor;
            _player = player;
            _target = target;
            _friendlyTarget = friendlyTarget;
            _material = material;
            _hitSound = hitSound;
        }

        public AssetOverride<GameObject> Floor => _floor;

        public AssetOverride<GameObject> Player => _player;

        public AssetOverride<GameObject> Target => _target;

        public AssetOverride<GameObject> FriendlyTarget => _friendlyTarget;

        public AssetOverride<Material> Material => _material;

        public AssetOverride<AudioClip> HitSound => _hitSound;

        public AssetOverride<GameObject> TravelPoint => _travelPoint;
    }
}
