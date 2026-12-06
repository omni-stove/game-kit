using System;
using GameKit.Runtime;
using UnityEngine;

namespace Rpg.Runtime
{
    // マップの BGM。マップの Id でなく visualId (maps.json のキー) で引くのは、町どうしのように同じ曲を流すマップへ 1 つの欄で当てられるようにするため。
    [Serializable]
    public sealed class MusicEntry
    {
        [SerializeField]
        private string _visualId;

        [SerializeField]
        private AssetOverride<AudioClip> _clip;

        public MusicEntry()
        {
        }

        public MusicEntry(string visualId, AudioClip clip)
        {
            _visualId = visualId;
            _clip = clip;
        }

        public string VisualId => _visualId ?? string.Empty;

        public AssetOverride<AudioClip> Clip => _clip;
    }
}
