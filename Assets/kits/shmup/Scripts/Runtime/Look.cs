using System;
using System.Collections.Generic;
using GameKit.Runtime;
using UnityEngine;

namespace Shmup.Runtime
{
    // 差し替えのプレハブは中心を原点にした直径 1 の大きさで、+Y を前にして作る。キットが当たりの大きさに合わせて伸ばし、弾は進む向きへ回す。
    // 弾はプレハブを複製せず、根か子の MeshFilter のメッシュと MeshRenderer の材質だけで描く。数千発を GameObject 無しでまとめて描くため。
    // 空の Id は GameKit.Runtime の StandInTint で色を付けた仮の形 (円・三角) で作る。
    [Serializable]
    public sealed class Look
    {
        [SerializeField]
        private List<LookEntry<GameObject>> _entries = new List<LookEntry<GameObject>>();

        [SerializeField, Tooltip("遊ぶ範囲の背景。中心を原点にした 1 x 1 の板として作り、範囲の大きさに伸ばす")]
        private AssetOverride<GameObject> _field;

        [SerializeField, Tooltip("仮の形に使う材質。空なら光の当たらない材質をコードで作る")]
        private AssetOverride<Material> _material;

        public Look()
        {
        }

        public Look(IEnumerable<LookEntry<GameObject>> entries = null, GameObject field = null, Material material = null)
        {
            _entries = new List<LookEntry<GameObject>>(entries ?? Array.Empty<LookEntry<GameObject>>());
            _field = field;
            _material = material;
        }

        public IReadOnlyList<LookEntry<GameObject>> Entries => _entries ?? (IReadOnlyList<LookEntry<GameObject>>)Array.Empty<LookEntry<GameObject>>();

        public AssetOverride<GameObject> Field => _field;

        public AssetOverride<Material> Material => _material;

        // 入っていない Id や、プレハブの欄が空の行は null を返し、呼ぶ側に仮の形を作らせる。
        public GameObject Prefab(string visualId) => LookEntries.Find(_entries, visualId);
    }
}
