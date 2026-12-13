using UnityEngine;

namespace GameKit.Runtime
{
    // core は Effekseer などの再生系を知らずにおくため、出し方は継いだアセットに任せる。別の kit はこれを継いで自分の再生系をつなぐ。
    public abstract class EffectAsset : ScriptableObject
    {
        // 中身の無いアセットが欄に置かれていても、呼び手の fallback に回せるようにするため。
        public virtual bool IsPlayable => true;

        public abstract IEffectHandle Play(Vector3 worldPosition, Quaternion worldRotation, Transform parent);
    }
}
