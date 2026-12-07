using UnityEngine;

namespace GameKit.Runtime
{
    public static class UnityObjects
    {
        // EditMode のテストやエディタのスクリプトでは Destroy が使えないので、Play 中でないときは DestroyImmediate で消す。
        // 破棄済みの物や null は何もしない。後片付けを何度呼んでもよいようにするため。
        public static void DestroySafely(Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(target);
            }
            else
            {
                Object.DestroyImmediate(target);
            }
        }
    }
}
