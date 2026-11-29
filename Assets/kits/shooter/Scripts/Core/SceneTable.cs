using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Shooter.Core
{
    // シーンの表 (SceneTransitionSpec の scenes) を、キットの置き場に合わせて組み、パスから Id を引く。
    public static class SceneTable
    {
        // この前置きで始まるパスはプロジェクトからのパスとしてそのまま使い、それ以外はシーンのルートからのパスとして読む。
        private static readonly string[] _projectPrefixes = { "Assets/", "Packages/" };

        // 同梱の表はキットやサンプルを取り込んだ場所を知らないので、相対のパスで書いてシーンのルートの下に置き直す。
        public static SceneTransitionSpec Rooted(SceneTransitionSpec spec, string root)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            var normalizedRoot = KitPaths.NormalizeRoot(root);
            var scenes = new SceneEntry[spec.Scenes.Count];
            for (var i = 0; i < scenes.Length; i++)
            {
                var entry = spec.Scenes[i];
                scenes[i] = new SceneEntry(entry.Id, PathUnder(normalizedRoot, entry.ScenePath));
            }

            return new SceneTransitionSpec(spec.FadeOutSeconds, spec.FadeInSeconds, spec.MinimumLoadingSeconds, scenes);
        }

        public static string PathUnder(string root, string scenePath)
        {
            if (string.IsNullOrWhiteSpace(scenePath))
            {
                throw new ArgumentException("scene path must not be empty", nameof(scenePath));
            }

            var normalized = scenePath.Trim().Replace('\\', '/');
            foreach (var prefix in _projectPrefixes)
            {
                if (normalized.StartsWith(prefix, StringComparison.Ordinal))
                {
                    return normalized;
                }
            }

            return KitPaths.Combine(root, normalized);
        }

        // 再読み込みやメニューの曲の判定は今のシーンのパスしか持たないので、表を逆に引いて Id にする。名前やファイル名では比べない。
        public static string IdOfPath(SceneTransitionSpec spec, string scenePath)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (string.IsNullOrWhiteSpace(scenePath))
            {
                return null;
            }

            foreach (var entry in spec.Scenes)
            {
                if (SamePath(entry.ScenePath, scenePath))
                {
                    return entry.Id;
                }
            }

            return null;
        }

        public static bool IsScene(SceneTransitionSpec spec, string sceneId, string scenePath)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (string.IsNullOrWhiteSpace(sceneId) || string.IsNullOrWhiteSpace(scenePath))
            {
                return false;
            }

            var entry = spec.Find(sceneId);
            return entry != null && SamePath(entry.ScenePath, scenePath);
        }

        public static IReadOnlyList<string> Ids(SceneTransitionSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            var ids = new string[spec.Scenes.Count];
            for (var i = 0; i < ids.Length; i++)
            {
                ids[i] = spec.Scenes[i].Id;
            }

            return ids;
        }

        // Unity は Windows でもパスを / で返すが、手で書いた表には \ が混じることがあるので、区切りだけそろえて大文字と小文字は区別する。
        public static bool SamePath(string a, string b)
        {
            if (a == null || b == null)
            {
                return false;
            }

            return string.Equals(a.Trim().Replace('\\', '/'), b.Trim().Replace('\\', '/'), StringComparison.Ordinal);
        }
    }
}
