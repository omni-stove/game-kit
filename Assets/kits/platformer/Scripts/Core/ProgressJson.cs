using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Platformer.Core
{
    // 進み具合を core の ISaveStorage に書く JSON にする。壊れたセーブや今の内容に無い Id は、項目の場所を付けた FormatException で断る。
    public static class ProgressJson
    {
        public const int CurrentVersion = 1;

        public const string VersionItem = "version";
        public const string RoomItem = "room";
        public const string SavePointItem = "savePoint";
        public const string AbilitiesItem = "abilities";
        public const string TakenItem = "taken";

        private const string _kind = "platformer save JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { VersionItem, RoomItem, SavePointItem, AbilitiesItem, TakenItem };

        public static string Write(Progress progress)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }

            var writer = new JsonWriter();
            writer.Int(VersionItem, CurrentVersion);
            writer.String(RoomItem, progress.Room);
            writer.String(SavePointItem, progress.SavePoint);
            writer.StringArray(AbilitiesItem, progress.Abilities);
            writer.StringArray(TakenItem, progress.Taken);
            return writer.Finish();
        }

        public static Progress Read(string text, string sourceName, Content content)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            var source = ServerDataJson.SourceOf(sourceName, _kind);
            try
            {
                var root = new ServerDataJson.Fields(source, _kind, ServerDataJson.ParseDocument(text, source, _kind), string.Empty, ItemNames);
                var version = root.ToInt(VersionItem, root.Require(VersionItem));
                if (version != CurrentVersion)
                {
                    throw root.Rejected(VersionItem, "is " + version + ", but only version " + CurrentVersion + " can be read");
                }

                var roomId = SpecJsonReader.RequireText(root, RoomItem);
                var room = content.Map.Find(roomId) ?? throw root.Rejected(RoomItem, "the room '" + roomId + "' is not in the rooms");
                var savePoint = SpecJsonReader.RequireText(root, SavePointItem);
                if (room.FindSavePoint(savePoint) == null)
                {
                    throw root.Rejected(SavePointItem, "room '" + roomId + "' has no save point '" + savePoint + "'");
                }

                root.Require(AbilitiesItem);
                var abilities = SpecJsonReader.ReadStrings(root, AbilitiesItem);
                for (var i = 0; i < abilities.Count; i++)
                {
                    if (!content.Abilities.Contains(abilities[i]))
                    {
                        throw root.Rejected(root.ElementPath(AbilitiesItem, i), "the ability '" + abilities[i] + "' is not in the abilities");
                    }
                }

                root.Require(TakenItem);
                var taken = SpecJsonReader.ReadStrings(root, TakenItem);
                for (var i = 0; i < taken.Count; i++)
                {
                    if (content.Map.FindPickup(taken[i]) == null)
                    {
                        throw root.Rejected(root.ElementPath(TakenItem, i), "the pickup '" + taken[i] + "' is not in the rooms");
                    }
                }

                return new Progress(roomId, savePoint, abilities, taken);
            }
            catch (ServerDataJsonException e)
            {
                throw new FormatException(e.Message, e);
            }
        }
    }
}
