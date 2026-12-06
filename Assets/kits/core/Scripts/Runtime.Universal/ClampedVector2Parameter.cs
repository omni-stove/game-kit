using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace GameKit.Runtime.Universal
{
    [Serializable]
    public sealed class ClampedVector2Parameter : Vector2Parameter
    {
        public ClampedVector2Parameter(Vector2 value, Vector2 min, Vector2 max, bool overrideState = false)
            : base(Clamp(value, min, max), overrideState)
        {
            this.min = min;
            this.max = max;
        }

        [NonSerialized]
        public Vector2 min;

        [NonSerialized]
        public Vector2 max;

        public override Vector2 value
        {
            get => m_Value;
            set => m_Value = Clamp(value, min, max);
        }

        private static Vector2 Clamp(Vector2 value, Vector2 min, Vector2 max)
        {
            return new Vector2(Mathf.Clamp(value.x, min.x, max.x), Mathf.Clamp(value.y, min.y, max.y));
        }
    }
}
