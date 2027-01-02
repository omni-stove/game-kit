using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 音は仮の物を作れないので、Id の無いクリップは SoundPlayer が黙って鳴らさない。カタログが無ければどの音も鳴らさない。
    [CreateAssetMenu(fileName = "SoundCatalog", menuName = "GameKit/Sound Catalog")]
    public sealed class SoundCatalog : ScriptableObject
    {
        public const string CatalogName = "Sound";

        public static readonly string ResourcePath = CatalogResourcePath.For(CatalogName);

        [SerializeField, Tooltip("クリップの Id (sounds.json の clips に書く値) ごとの効果音。sounds.json に行の無いキーは、同じ Id のクリップを既定の値で鳴らす")]
        private List<LookEntry<AudioClip>> _clips = new List<LookEntry<AudioClip>>();

        public IReadOnlyList<LookEntry<AudioClip>> Clips
        {
            get => _clips ??= new List<LookEntry<AudioClip>>();
            set => _clips = value != null ? new List<LookEntry<AudioClip>>(value) : new List<LookEntry<AudioClip>>();
        }

        // ゲームの中身のどこにカタログを入れるかはゲームごとに違うので、引き方を受け取る。中身に無ければ Resources の ResourcePath から読む。
        public static SoundCatalog Load(Func<SoundCatalog> fromContent)
        {
            return CatalogLoader.Load(fromContent, ResourcePath);
        }

        public static SoundCatalog Load(Func<SoundCatalog> fromContent, Func<string, SoundCatalog> fromResources)
        {
            return CatalogLoader.Load(fromContent, ResourcePath, fromResources);
        }

        public AudioClip Find(string clipId)
        {
            return LookEntries.Find(Clips, SpecGuard.ReferenceId(clipId));
        }

        public void Validate()
        {
            var source = string.IsNullOrEmpty(name) ? "(unnamed sound catalog)" : name;
            var problems = new List<string>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < Clips.Count; i++)
            {
                var entry = Clips[i];

                // Id は前後の空白を落として引くので、空白の付いた Id はどのキーとも合わない。
                if (entry == null || entry.Id.Length == 0 || entry.Id != SpecGuard.ReferenceId(entry.Id))
                {
                    problems.Add($"clip {i} has an empty id or spaces around it");
                    continue;
                }

                if (!ids.Add(entry.Id))
                {
                    problems.Add($"clip {i} repeats the id '{entry.Id}'");
                }

                if (!entry.Asset.IsSet)
                {
                    problems.Add($"clip {i} ('{entry.Id}') has no audio clip");
                }
            }

            if (problems.Count > 0)
            {
                throw new CatalogValidationException($"sound catalog '{source}': {string.Join("; ", problems)}");
            }
        }
    }
}
