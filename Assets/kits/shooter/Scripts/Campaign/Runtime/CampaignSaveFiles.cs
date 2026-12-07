using System;
using GameKit.Core;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    // CampaignRunner (書く・戻す) とメニュー (続きから遊べるかを調べる・消す) が、同じ世代の決まりと同じ読める判定でセーブを扱うよう、組み立てはここでだけ行う。
    public static class CampaignSaveFiles
    {
        public const string LogTag = BackupSaveLog.Tag;

        public static BackupSaveSpec LoadedBackupSpec => _loadedSpec ??= LoadBackupSpec();

        private static BackupSaveSpec _loadedSpec;

        public static SaveBundle Open(ISaveStorage storage, BackupSaveSpec spec = null)
        {
            if (storage == null)
            {
                throw new ArgumentNullException(nameof(storage));
            }

            // 戻したことは遊んでいる人には見えないので、Console で気付けるよう警告で出す。
            return new SaveBundle(storage, spec ?? LoadedBackupSpec, CanReadBody, message => Debug.LogWarning(message));
        }

        public static bool CanReadBody(string text)
        {
            if (text == null)
            {
                return false;
            }

            try
            {
                return CampaignCloudSave.CanRead(text);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        // 世代のスロット (campaign-<Id>-backup<N>) も CampaignSaveSlots.IsSlot を通るので、本体と取り違えないようここで外す。
        public static bool IsBodySlot(string slot)
        {
            return CampaignSaveSlots.IsSlot(slot) && !IsGenerationOfBody(slot);
        }

        public static bool IsInfoSlot(string slot)
        {
            return SaveSlotInfoSlots.TryGetBodySlot(slot, out var body) && IsBodySlot(body);
        }

        public static bool IsWorldStateSlot(string slot)
        {
            return SaveBundle.TryGetBodySlotOfWorldState(slot, out var body) && IsBodySlot(body);
        }

        // "-backup<N>" で終わる Id は、別のミッションのセーブの世代と同じスロット名になるので使えない。
        // Id が "-backup1" のように始まると本体が "campaign-" と読まれて IsBodySlot を通るが、Core はこの名前を本体に使えないので、Core の判定も合わせる。
        public static bool IsUsableMissionId(string missionId)
        {
            return CampaignLaunch.IsValidMissionId(missionId)
                && IsBodySlot(CampaignSaveSlots.For(missionId))
                && SaveSlotInfoSlots.IsValidBodySlot(CampaignSaveSlots.For(missionId));
        }

        public static BackupSaveSpec ReadBackupSpec(string text, string sourceName)
        {
            if (text == null)
            {
                return BackupSaveSpec.Default;
            }

            try
            {
                return BackupSaveJson.Parse(text, sourceName);
            }
            catch (TuningJsonException e)
            {
                // 世代数の誤りでセーブを止めず、既定の世代数で続けて誤りの場所をログに残す。
                Debug.LogError($"{LogTag} {e.Message}; using the built-in defaults");
                return BackupSaveSpec.Default;
            }
        }

        public static BackupSaveSpec LoadBackupSpec(TextAsset tuning = null)
        {
            var asset = tuning != null ? tuning : Resources.Load<TextAsset>(BackupSaveJson.ResourcePath);
            return ReadBackupSpec(asset != null ? asset.text : null, asset != null ? asset.name : BackupSaveJson.ResourcePath);
        }

        // Enter Play Mode でドメインを読み直さない設定なので、Play の間に書き換えた世代数を次の Play で読み直す。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            _loadedSpec = null;
        }

        private static bool IsGenerationOfBody(string slot)
        {
            return BackupSaveStorage.TryParseGenerationSlot(slot, out var body, out _) && CampaignSaveSlots.IsSlot(body);
        }
    }
}
