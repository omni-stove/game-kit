using System;
using UnityEngine;

namespace GameKit.Editor
{
    [CreateAssetMenu(fileName = "SpriteImportSettings", menuName = "Game Kit/Sprite Import Settings")]
    public sealed class SpriteImportSettings : ScriptableObject
    {
        public const FilterMode DefaultFilterMode = FilterMode.Point;
        public const bool DefaultMipmaps = false;
        public const bool DefaultCompressed = false;
        public const bool DefaultSprite = true;
        public const float DefaultPixelsPerUnit = 100f;
        public const bool DefaultBuildsAtlas = true;
        public const int DefaultAtlasPadding = 2;

        [SerializeField, Tooltip("取り込み設定を当てるテクスチャのフォルダ。どれにも当たらないテクスチャは変えない")]
        private SpriteImportFolder[] _folders = Array.Empty<SpriteImportFolder>();

        public SpriteImportFolder[] Folders
        {
            get => _folders;
            set => _folders = value ?? Array.Empty<SpriteImportFolder>();
        }
    }

    [Serializable]
    public sealed class SpriteImportFolder
    {
        [SerializeField, Tooltip("このフォルダの下のテクスチャに当てる。Assets/ から始め、/ で終える。深いフォルダの設定が先に当たる")]
        private string _folder = string.Empty;

        [SerializeField, Tooltip("テクスチャの種類を Sprite にする。切ると種類は変えない")]
        private bool _sprite = SpriteImportSettings.DefaultSprite;

        [SerializeField, Tooltip("拡大縮小のときの補間。ドット絵は Point")]
        private FilterMode _filterMode = SpriteImportSettings.DefaultFilterMode;

        [SerializeField, Tooltip("ミップマップを作る")]
        private bool _mipmaps = SpriteImportSettings.DefaultMipmaps;

        [SerializeField, Min(0.0001f), Tooltip("Sprite の 1 ユニットに当たるピクセル数")]
        private float _pixelsPerUnit = SpriteImportSettings.DefaultPixelsPerUnit;

        [SerializeField, Tooltip("圧縮する。切ると色が崩れない代わりに大きくなる")]
        private bool _compressed = SpriteImportSettings.DefaultCompressed;

        [SerializeField, Tooltip("Tools > Game Kit > Build Sprite Atlases で、このフォルダの Sprite を 1 枚のアトラスにまとめる")]
        private bool _buildsAtlas = SpriteImportSettings.DefaultBuildsAtlas;

        [SerializeField, Min(0), Tooltip("アトラスで隣の Sprite との間に空けるピクセル数")]
        private int _atlasPadding = SpriteImportSettings.DefaultAtlasPadding;

        public string Folder
        {
            get => _folder;
            set => _folder = value ?? string.Empty;
        }

        public bool Sprite
        {
            get => _sprite;
            set => _sprite = value;
        }

        public FilterMode FilterMode
        {
            get => _filterMode;
            set => _filterMode = value;
        }

        public bool Mipmaps
        {
            get => _mipmaps;
            set => _mipmaps = value;
        }

        public float PixelsPerUnit
        {
            get => _pixelsPerUnit;
            set => _pixelsPerUnit = value;
        }

        public bool Compressed
        {
            get => _compressed;
            set => _compressed = value;
        }

        public bool BuildsAtlas
        {
            get => _buildsAtlas;
            set => _buildsAtlas = value;
        }

        public int AtlasPadding
        {
            get => _atlasPadding;
            set => _atlasPadding = value;
        }
    }
}
