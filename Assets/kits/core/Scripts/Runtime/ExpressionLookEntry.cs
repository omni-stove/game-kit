using System;
using UnityEngine;
using UnityEngine.Serialization;
using Object = UnityEngine.Object;

namespace GameKit.Runtime
{
    // 立ち絵のように同じ Id でも表情で絵が変わる物を、表情の名前でなく Id で引くため LookEntry<T> と分ける。
    [Serializable]
    public sealed class ExpressionLookEntry<T>
        where T : Object
    {
        [SerializeField]
        private string _id;

        [SerializeField, Tooltip("表情の Id。空なら、その Id で表情の合う行が無いときに使う")]
        private string _expressionId;

        // ジャンル kit ごとにあった欄の名前で、シーンや Prefab に保存した値を読み続けるため。
        [SerializeField, FormerlySerializedAs("_sprite")]
        private AssetOverride<T> _asset;

        public ExpressionLookEntry()
        {
        }

        public ExpressionLookEntry(string id, T asset, string expressionId = null)
        {
            _id = id;
            _asset = asset;
            _expressionId = expressionId;
        }

        public string Id => _id ?? string.Empty;

        public string ExpressionId => _expressionId ?? string.Empty;

        public AssetOverride<T> Asset => _asset;
    }
}
