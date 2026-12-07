using UnityEngine;

namespace Shooter.Runtime
{
    // 一人称の腕のプレハブで、片腕の Renderer を持つ子に付ける目印。FirstPersonArms は子の名前でなくこれで腕を見分ける。
    [DisallowMultipleComponent]
    public sealed class FirstPersonArmSide : MonoBehaviour
    {
        [SerializeField, Tooltip("右腕なら入れる。外すと左腕")]
        private bool _right;

        public bool IsRight
        {
            get => _right;
            set => _right = value;
        }

        public static FirstPersonArmSide Mark(GameObject target, bool right)
        {
            var side = target.GetComponent<FirstPersonArmSide>();
            if (side == null)
            {
                side = target.AddComponent<FirstPersonArmSide>();
            }

            side.IsRight = right;
            return side;
        }

        // 同じ側の目印が 2 つあっても、毎回同じものを選ぶよう、子を並びの順に見て最初のものを返す。
        public static Renderer Find(Transform root, bool right)
        {
            if (root == null)
            {
                return null;
            }

            foreach (var side in root.GetComponentsInChildren<FirstPersonArmSide>(true))
            {
                var renderer = side.IsRight == right ? side.GetComponent<Renderer>() : null;
                if (renderer != null)
                {
                    return renderer;
                }
            }

            return null;
        }
    }
}
