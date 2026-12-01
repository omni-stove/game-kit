using System;
using UnityEngine;

namespace GameKit.Cloth.Editor
{
    [CreateAssetMenu(fileName = "ClothPreset", menuName = "Game Kit/Cloth Preset")]
    public sealed class ClothPreset : ScriptableObject
    {
        [SerializeField, Tooltip("揺れの種類の Id。ClothSettingFactory はこの Id でプリセットを引き、作る部位の Id にも使う")]
        private string _id = string.Empty;

        [SerializeField, Tooltip("表示名のキー。文言はテキストの表で引く")]
        private string _displayNameKey = string.Empty;

        [SerializeField]
        private ClothMotionSpec _motion = new ClothMotionSpec();

        [SerializeField]
        private ClothCollisionSpec _collision = new ClothCollisionSpec();

        [SerializeField, Tooltip("軽量モード。揺れの質より計算の軽さを取る")]
        private bool _lightweight = ClothPart.DefaultLightweight;

        [SerializeField, Tooltip("計算する粒子の減らし方")]
        private ClothReductionKind _reduction = ClothPart.DefaultReduction;

        [SerializeField, Range(0.01f, 1f), Tooltip("減らした後に残す粒子の、元の頂点数に対する比率")]
        private float _reductionRatio = ClothPart.DefaultReductionRatio;

        [SerializeField, Min(0f), Tooltip("この距離 (メッシュの単位) 以内に重なる頂点を 1 つの粒子にまとめる")]
        private float _weldDistance = ClothPart.DefaultWeldDistance;

        [SerializeField]
        private ClothPinSpec _pin = new ClothPinSpec();

        public string Id
        {
            get => _id ?? string.Empty;
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    throw new ArgumentException("a cloth preset needs an id", nameof(Id));
                }

                _id = value;
            }
        }

        public string DisplayNameKey
        {
            get => _displayNameKey ?? string.Empty;
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    throw new ArgumentException("a cloth preset needs a display name key", nameof(DisplayNameKey));
                }

                _displayNameKey = value;
            }
        }

        public ClothMotionSpec Motion => _motion ??= new ClothMotionSpec();

        public ClothCollisionSpec Collision => _collision ??= new ClothCollisionSpec();

        public ClothPinSpec Pin => _pin ??= new ClothPinSpec();

        public bool Lightweight
        {
            get => _lightweight;
            set => _lightweight = value;
        }

        public ClothReductionKind Reduction
        {
            get => _reduction;
            set => _reduction = value;
        }

        public float ReductionRatio
        {
            get => _reductionRatio;
            set => _reductionRatio = value;
        }

        public float WeldDistance
        {
            get => _weldDistance;
            set => _weldDistance = value;
        }

        // 範囲の確かめは ClothPart の setter に任せ、プリセットと部位で決まりが食い違わないようにする。
        public void ApplyTo(ClothPart part)
        {
            if (part == null)
            {
                throw new ArgumentNullException(nameof(part));
            }

            var source = string.IsNullOrEmpty(name) ? Id : name;
            try
            {
                part.Lightweight = _lightweight;
                part.Reduction = _reduction;
                part.ReductionRatio = _reductionRatio;
                part.WeldDistance = _weldDistance;
                part.SetMotion(Motion);
                part.SetCollision(Collision);
            }
            catch (ArgumentException e)
            {
                throw new InvalidOperationException($"cloth preset '{source}': {e.Message}", e);
            }
        }

        // Inspector で入った値は setter を通らないので、使う前にここでまとめて見る。
        public void Validate()
        {
            var source = string.IsNullOrEmpty(name) ? "(unnamed cloth preset)" : name;
            try
            {
                Id = _id;
                DisplayNameKey = _displayNameKey;
                Pin.Validate();
                ApplyTo(new ClothPart(Id));
            }
            catch (ArgumentException e)
            {
                throw new InvalidOperationException($"cloth preset '{source}': {e.Message}", e);
            }
        }
    }
}
