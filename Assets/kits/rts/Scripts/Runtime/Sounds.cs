using System;
using GameKit.Runtime;
using UnityEngine;

namespace Rts.Runtime
{
    // 音は仮の物を作れないので、空なら鳴らさない。
    [Serializable]
    public sealed class Sounds
    {
        [SerializeField]
        private AssetOverride<AudioClip> _select;

        [SerializeField]
        private AssetOverride<AudioClip> _command;

        [SerializeField]
        private AssetOverride<AudioClip> _refused;

        [SerializeField]
        private AssetOverride<AudioClip> _shot;

        [SerializeField]
        private AssetOverride<AudioClip> _unitDestroyed;

        [SerializeField]
        private AssetOverride<AudioClip> _buildingDestroyed;

        [SerializeField]
        private AssetOverride<AudioClip> _buildingPlaced;

        [SerializeField]
        private AssetOverride<AudioClip> _constructed;

        [SerializeField]
        private AssetOverride<AudioClip> _produced;

        [SerializeField]
        private AssetOverride<AudioClip> _won;

        [SerializeField]
        private AssetOverride<AudioClip> _lost;

        public Sounds()
        {
        }

        public Sounds(
            AudioClip select = null,
            AudioClip command = null,
            AudioClip refused = null,
            AudioClip shot = null,
            AudioClip unitDestroyed = null,
            AudioClip buildingDestroyed = null,
            AudioClip buildingPlaced = null,
            AudioClip constructed = null,
            AudioClip produced = null,
            AudioClip won = null,
            AudioClip lost = null)
        {
            _select = select;
            _command = command;
            _refused = refused;
            _shot = shot;
            _unitDestroyed = unitDestroyed;
            _buildingDestroyed = buildingDestroyed;
            _buildingPlaced = buildingPlaced;
            _constructed = constructed;
            _produced = produced;
            _won = won;
            _lost = lost;
        }

        public AssetOverride<AudioClip> Select => _select;

        public AssetOverride<AudioClip> Command => _command;

        // 命令や経済の頼みを断られたとき。
        public AssetOverride<AudioClip> Refused => _refused;

        // 見えている所で誰かが撃ったとき。
        public AssetOverride<AudioClip> Shot => _shot;

        public AssetOverride<AudioClip> UnitDestroyed => _unitDestroyed;

        public AssetOverride<AudioClip> BuildingDestroyed => _buildingDestroyed;

        public AssetOverride<AudioClip> BuildingPlaced => _buildingPlaced;

        public AssetOverride<AudioClip> Constructed => _constructed;

        public AssetOverride<AudioClip> Produced => _produced;

        public AssetOverride<AudioClip> Won => _won;

        public AssetOverride<AudioClip> Lost => _lost;

        // 空の欄を鳴らそうとしても何もしない。呼ぶ側が欄ごとに確かめずに済むようにするため。
        public static bool Play(AudioSource source, AssetOverride<AudioClip> clip)
        {
            if (source == null || !clip.IsSet)
            {
                return false;
            }

            source.PlayOneShot(clip.Asset);
            return true;
        }
    }
}
