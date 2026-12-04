using UnityEngine;

namespace Shooter.Runtime
{
    // 差し替えた銃のモデルのソケットを名前で決めないための目印。WeaponSockets と WeaponAttachmentModels はこれだけを見る。
    [DisallowMultipleComponent]
    public sealed class WeaponSocket : MonoBehaviour
    {
        [SerializeField, Tooltip("ソケットのキー。Socket_Muzzle・Socket_ShellEject・Socket_Sight・Socket_Support (左手の支点)・Socket_Magazine (リロードで左手を運ぶ弾倉) か、付ける物の枠の Socket_<枠>")]
        private string _socketKey;

        public string SocketKey
        {
            get => _socketKey;
            set => _socketKey = value;
        }

        public static WeaponSocket Mark(GameObject target, string socketKey)
        {
            var socket = target.GetComponent<WeaponSocket>();
            if (socket == null)
            {
                socket = target.AddComponent<WeaponSocket>();
            }

            socket.SocketKey = socketKey;
            return socket;
        }
    }
}
