using UnityEngine;

namespace GameKit.Runtime
{
    // 色を材質でなく MaterialPropertyBlock で付けるのは、仮の形どうしで 1 つの材質を分け合い、差し替えた材質も書き換えないため。
    [ExecuteAlways]
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class StandInTint : MonoBehaviour
    {
        private static readonly int _baseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int _color = Shader.PropertyToID("_Color");

        [SerializeField]
        private Color _tint = Color.white;

        private MaterialPropertyBlock _block;

        // 同じ色を入れ直しても塗り直さないのは、状態に合わせて毎フレーム色を入れる使い方で無駄に書き換えないため。
        public Color Color
        {
            get => _tint;
            set
            {
                if (_tint == value)
                {
                    return;
                }

                _tint = value;
                Apply();
            }
        }

        public void Apply()
        {
            var renderer = GetComponent<MeshRenderer>();
            if (renderer == null)
            {
                return;
            }

            // 仮の材質は保存しないので、シーンを開き直すと欄が空になる。そのたびにここで入れ直す。
            if (renderer.sharedMaterial == null)
            {
                renderer.sharedMaterial = StandInShapes.FallbackMaterial();
            }

            _block ??= new MaterialPropertyBlock();
            renderer.GetPropertyBlock(_block);
            _block.SetColor(_baseColor, _tint);
            _block.SetColor(_color, _tint);
            renderer.SetPropertyBlock(_block);
        }

        private void OnEnable()
        {
            Apply();
        }
    }
}
