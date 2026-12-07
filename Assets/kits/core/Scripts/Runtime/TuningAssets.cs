using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 調整値の JSON を、欄に入れた物を先に、空なら Resources の決まった場所から読み、読めなければ既定値で続ける。
    // 部品ごとに読み方と Resources.UnloadAsset の有無がばらつかないよう、キットの部品はここを通して読む。
    public static class TuningAssets
    {
        // Resources から読んだ物は文字を写した後で外す。文字だけを使い、TextAsset を持ち続けないため。
        public static ContentSource Read(TextAsset fromContent, string resourcePath)
        {
            return Read(fromContent, resourcePath, Resources.Load<TextAsset>, Resources.UnloadAsset);
        }

        // Resources を読まずに確かめられるよう、読み方を差し替えられる形も出す。渡された読み方が返した物は呼んだ側の物なので外さない。
        public static ContentSource Read(TextAsset fromContent, string resourcePath, Func<string, TextAsset> fromResources)
        {
            return Read(fromContent, resourcePath, fromResources, _ => { });
        }

        public static ContentSource Read(TextAsset fromContent, string resourcePath, Func<string, TextAsset> fromResources, Action<TextAsset> release)
        {
            if (fromResources == null)
            {
                throw new ArgumentNullException(nameof(fromResources));
            }

            if (release == null)
            {
                throw new ArgumentNullException(nameof(release));
            }

            var sourceName = KitDataPaths.SourceName(resourcePath);

            // 破棄されたアセットも空とみなすため、?? ではなく Unity の != null で比べる。
            if (fromContent != null)
            {
                return new ContentSource(fromContent.text, fromContent.name);
            }

            var loaded = fromResources(resourcePath);
            if (loaded == null)
            {
                return new ContentSource(null, sourceName);
            }

            var text = loaded.text;
            release(loaded);
            return new ContentSource(text, sourceName);
        }

        // text が null なら黙って既定値を返す。無いことを知らせたい部品は ContentSourceReader.ReadOr で Missing を受ける。
        public static T ReadOr<T>(string text, string sourceName, Func<string, string, T> parse, T fallback, Action<string> rejected)
        {
            if (rejected == null)
            {
                throw new ArgumentNullException(nameof(rejected));
            }

            return ContentSourceReader.ReadOr(new ContentSource(text, sourceName), parse, fallback, (problem, detail) =>
            {
                if (problem == ContentSourceProblem.Rejected)
                {
                    rejected(detail);
                }
            });
        }

        public static T Load<T>(TextAsset fromContent, string resourcePath, Func<string, string, T> parse, T fallback, Action<string> rejected)
        {
            var source = Read(fromContent, resourcePath);
            return ReadOr(source.Text, source.Name, parse, fallback, rejected);
        }
    }
}
