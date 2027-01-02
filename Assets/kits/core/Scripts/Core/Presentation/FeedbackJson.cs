using System.Collections.Generic;

namespace GameKit.Core
{
    public static class FeedbackJson
    {
        public const string ResourcePath = "Tuning/feedback";

        public const string FeedbacksItem = "feedbacks";

        public const string KeyItem = "key";
        public const string HitStopItem = "hitStop";
        public const string RumbleItem = "rumble";
        public const string ScreenEffectItem = "screenEffect";
        public const string SoundItem = "sound";

        public const string LowItem = "low";
        public const string HighItem = "high";
        public const string SecondsItem = "seconds";

        private const string _kind = "feedback JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { FeedbacksItem };

        public static IReadOnlyList<string> FeedbackItemNames { get; } = new[] { KeyItem, HitStopItem, RumbleItem, ScreenEffectItem, SoundItem };

        public static IReadOnlyList<string> RumbleItemNames { get; } = new[] { LowItem, HighItem, SecondsItem };

        public static FeedbackSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var feedbacks = SpecJsonReader.ReadUniqueList(
                    fields, FeedbacksItem, KeyItem, FeedbackItemNames, ReadFeedback, e => e.Key, "feedback", MissingList.Empty);
                return SpecJsonReader.Build(fields, ItemNames, () => new FeedbackSpec(feedbacks));
            });
        }

        private static FeedbackEntry ReadFeedback(ServerDataJson.Fields entry)
        {
            var key = SpecJsonReader.RequireText(entry, KeyItem);
            var hitStop = entry.Has(HitStopItem) ? SpecJsonReader.RequireText(entry, HitStopItem) : null;
            var rumble = ReadRumble(entry);
            var screenEffect = entry.Has(ScreenEffectItem) ? SpecJsonReader.RequireText(entry, ScreenEffectItem) : null;
            var sound = entry.Has(SoundItem) ? SpecJsonReader.RequireText(entry, SoundItem) : null;
            return new FeedbackEntry(key, hitStop, rumble, screenEffect, sound);
        }

        // low と high の釣り合いと長さは 1 つの振動として決めるので、片方だけの既定を混ぜないよう 3 つとも書かせる。
        private static RumblePulse? ReadRumble(ServerDataJson.Fields entry)
        {
            var rumble = entry.Object(RumbleItem, RumbleItemNames);
            if (rumble == null)
            {
                return null;
            }

            var low = rumble.ToFloat(rumble.ItemPath(LowItem), rumble.Require(LowItem));
            var high = rumble.ToFloat(rumble.ItemPath(HighItem), rumble.Require(HighItem));
            var seconds = rumble.ToFloat(rumble.ItemPath(SecondsItem), rumble.Require(SecondsItem));

            // RumblePulse は 0 秒を「揺らさない」として通すが、書いた振動が出ないのは書き誤りなので、ここでは 0 秒を断る。
            return SpecJsonReader.Build(
                rumble,
                RumbleItemNames,
                () => new RumblePulse(low, high, SpecGuard.PositiveFinite(seconds, SecondsItem)));
        }
    }
}
