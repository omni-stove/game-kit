using System;
using UnityEngine;

namespace GameKit.Editor
{
    [CreateAssetMenu(fileName = "HumanoidModelImportSettings", menuName = "Game Kit/Humanoid Model Import Settings")]
    public sealed class HumanoidModelImportSettings : ScriptableObject
    {
        public const string DefaultNormalMapSuffix = "_normal";

        [SerializeField, Tooltip("人型として取り込むモデルのフォルダ。空なら何もしない")]
        private HumanoidModelFolder[] _folders = Array.Empty<HumanoidModelFolder>();

        public HumanoidModelFolder[] Folders
        {
            get => _folders;
            set => _folders = value ?? Array.Empty<HumanoidModelFolder>();
        }
    }

    [Serializable]
    public sealed class HumanoidModelFolder
    {
        [SerializeField, Tooltip("このフォルダの下のモデルを、自分のアバターを持つ人型として取り込む。Assets/ から始め、/ で終える")]
        private string _folder = string.Empty;

        [SerializeField, Tooltip("空でなければ、このフォルダの下のモデルはこの FBX のアバターを写して使う。スキンの無いアニメーションのファイルは T ポーズを持たないので、T ポーズのファイルを指す")]
        private string _avatarSourcePath = string.Empty;

        [SerializeField, Tooltip("キットが IHumanoidLoopedClips で渡すループするクリップのほかに、ループさせるクリップのファイル名 (拡張子なし、大文字小文字を区別しない)")]
        private string[] _extraLoopedClips = Array.Empty<string>();

        [SerializeField, Tooltip("この語で終わる名前のテクスチャを法線マップとして取り込む。空なら変えない")]
        private string _normalMapSuffix = HumanoidModelImportSettings.DefaultNormalMapSuffix;

        public string Folder
        {
            get => _folder;
            set => _folder = value ?? string.Empty;
        }

        public string AvatarSourcePath
        {
            get => _avatarSourcePath;
            set => _avatarSourcePath = value ?? string.Empty;
        }

        public string[] ExtraLoopedClips
        {
            get => _extraLoopedClips;
            set => _extraLoopedClips = value ?? Array.Empty<string>();
        }

        public string NormalMapSuffix
        {
            get => _normalMapSuffix;
            set => _normalMapSuffix = value ?? string.Empty;
        }
    }
}
