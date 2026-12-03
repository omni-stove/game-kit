using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Runtime
{
    public sealed class BoneTurns
    {
        private readonly List<(Transform Bone, Quaternion Before, Quaternion After)> _turned = new List<(Transform, Quaternion, Quaternion)>();

        public void Turn(Transform bone, Quaternion turn)
        {
            if (bone == null)
            {
                return;
            }

            var before = bone.localRotation;
            bone.rotation = turn * bone.rotation;
            _turned.Add((bone, before, bone.localRotation));
        }

        public void Restore()
        {
            // 同じ骨を何度か回していても元へ戻るよう、回したのと逆の順に戻す。
            for (var i = _turned.Count - 1; i >= 0; i--)
            {
                var (bone, before, after) = _turned[i];

                // 動きが書かれないフレームでも回した分が積み重ならないよう、書き換えられていない骨だけ戻す。
                if (bone != null && bone.localRotation == after)
                {
                    bone.localRotation = before;
                }
            }

            _turned.Clear();
        }
    }
}
