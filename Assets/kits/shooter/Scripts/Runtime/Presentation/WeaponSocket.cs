using UnityEngine;

namespace Shooter.Runtime
{
    // 差し替えた銃のモデルの子の名前を Socket_* に揃えさせないための目印。WeaponSockets と WeaponAttachmentModels は名前より先にこれを見る。
    [DisallowMultipleComponent]
    public sealed class WeaponSocket : MonoBehaviour
    {
        [SerializeField, Tooltip("ソケットのキー。Socket_Muzzle・Socket_ShellEject・Socket_Sight か、付ける物の枠の Socket_<枠>")]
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
