using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Shooter.Core
{
    public static class TutorialStepsJson
    {
        public const string ResourcePath = "Tuning/tutorial";

        public const string MoveMetersItem = "moveMeters";

        public const string AimSecondsItem = "aimSeconds";

        public const string HitsRequiredItem = "hitsRequired";

        public const string TeleportMetersItem = "teleportMeters";

        public const string CompletedDisplaySecondsItem = "completedDisplaySeconds";

        private const string _kind = "tutorial JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            MoveMetersItem,
            AimSecondsItem,
            HitsRequiredItem,
            TeleportMetersItem,
            CompletedDisplaySecondsItem,
        };

        public static TutorialStepsSpec Parse(string text, string sourceName)
        {
            var source = ServerDataJson.SourceOf(sourceName, _kind);
            try
            {
                var fields = new ServerDataJson.Fields(source, _kind, ServerDataJson.ParseDocument(text, source, _kind), string.Empty, ItemNames);
                var moveMeters = fields.ReadFloat(MoveMetersItem, TutorialStepsSpec.DefaultMoveMeters);
                var aimSeconds = fields.ReadFloat(AimSecondsItem, TutorialStepsSpec.DefaultAimSeconds);
                var hitsRequired = fields.ReadInt(HitsRequiredItem, TutorialStepsSpec.DefaultHitsRequired);
                var teleportMeters = fields.ReadFloat(TeleportMetersItem, TutorialStepsSpec.DefaultTeleportMeters);
                var completedDisplaySeconds = fields.ReadFloat(CompletedDisplaySecondsItem, TutorialStepsSpec.DefaultCompletedDisplaySeconds);
                try
                {
                    return new TutorialStepsSpec(moveMeters, aimSeconds, hitsRequired, teleportMeters, completedDisplaySeconds);
                }
                catch (ArgumentException e)
                {
                    throw fields.Rejected(ItemOf(e.ParamName), e.Message, e);
                }
            }
            catch (ServerDataJsonException e)
            {
                // KitTuning は TuningJsonException だけを「読めないので既定値で続ける」と扱う。
                var inner = e.InnerException is ArgumentException rejected ? (Exception)rejected : e;
                throw new TuningJsonException(e.SourceName, e.Item, e.Message, inner);
            }
        }

        private static string ItemOf(string paramName)
        {
            foreach (var item in ItemNames)
            {
                if (string.Equals(item, paramName, StringComparison.Ordinal))
                {
                    return item;
                }
            }

            return null;
        }
    }
}
