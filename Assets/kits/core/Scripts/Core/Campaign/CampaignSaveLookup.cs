using System;

namespace GameKit.Core
{
    public static class CampaignSaveLookup
    {
        // 壊れている・別のミッションのセーブを再開できないものとするのは、ミッションを走らせる側がそのセーブでは最初から始めるため。
        public static bool TryReadResumable<TPart>(
            ISaveStorage storage,
            string missionId,
            ICampaignSavePartFormat<TPart> format,
            out CampaignSave<TPart> save,
            out string problem)
            where TPart : class, ICampaignSavePart
        {
            if (storage == null)
            {
                throw new ArgumentNullException(nameof(storage));
            }

            if (format == null)
            {
                throw new ArgumentNullException(nameof(format));
            }

            var slot = CampaignSaveSlots.For(missionId);
            save = null;
            problem = null;
            if (!storage.TryRead(slot, out var text))
            {
                return false;
            }

            CampaignSave<TPart> parsed;
            try
            {
                parsed = CampaignSave.FromJson(text, format);
            }
            catch (FormatException e)
            {
                problem = "the save is broken: " + e.Message;
                return false;
            }

            if (!string.Equals(parsed.MissionId, missionId, StringComparison.Ordinal))
            {
                problem = "the save belongs to mission '" + parsed.MissionId + "'";
                return false;
            }

            save = parsed;
            return true;
        }

        public static void Delete(ISaveStorage storage, string missionId)
        {
            if (storage == null)
            {
                throw new ArgumentNullException(nameof(storage));
            }

            storage.Delete(CampaignSaveSlots.For(missionId));
        }
    }
}
