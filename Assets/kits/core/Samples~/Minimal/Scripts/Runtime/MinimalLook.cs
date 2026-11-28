using System;
using GameKit.Runtime;
using UnityEngine;

namespace GameKit.Samples.Minimal
{
    // 差し替えのプレハブの原点を足元にそろえるのは、仮の形 (MinimalShapes) と同じ置き方で入れ替えられるようにするため。
    [Serializable]
    public sealed class MinimalLook
    {
        [SerializeField]
        private AssetOverride<GameObject> _floor;

        [SerializeField]
        private AssetOverride<GameObject> _player;

        [SerializeField]
        private AssetOverride<GameObject> _target;

        [SerializeField]
        private AssetOverride<Material> _material;

        public MinimalLook()
        {
        }

        public MinimalLook(GameObject floor, GameObject player, GameObject target, Material material)
        {
            _floor = floor;
            _player = player;
            _target = target;
            _material = material;
        }

        public AssetOverride<GameObject> Floor => _floor;

        public AssetOverride<GameObject> Player => _player;

        public AssetOverride<GameObject> Target => _target;

        public AssetOverride<Material> Material => _material;
    }
}
