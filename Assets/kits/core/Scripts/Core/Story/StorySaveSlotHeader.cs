using System;

namespace GameKit.Core
{
    // セーブ画面の一覧に出す見出し。章の名前は言語ごとにゲームが引くので、Id だけを持つ。
    public sealed class StorySaveSlotHeader
    {
        public StorySaveSlotHeader(DateTime savedAtUtc, string chapterId)
        {
            // 端末の時差で並び順が変わらないよう、Local や Unspecified は受け取らずに呼び出し側で UTC にさせる。
            if (savedAtUtc.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException("savedAtUtc must be a UTC time", nameof(savedAtUtc));
            }

            SavedAtUtc = savedAtUtc;
            ChapterId = SpecGuard.ReferenceId(chapterId);
        }

        public DateTime SavedAtUtc { get; }

        // 空なら章を分けていない。
        public string ChapterId { get; }
    }
}
