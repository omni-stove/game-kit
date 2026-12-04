using GameKit.Core;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    // 本体のクラウドセーブはキャンペーンのセーブの形を知らないので、キャンペーンの側からスロットと読める判定を渡す。
    // 本体・一覧情報・配置物の状態は形が違うので、判定ごとに分けて登録する。
    // 世代のスロットは端末の中で壊れたときに戻すためのものなので、どれにも入れずクラウドへ送らない。
    public static class CampaignCloudSave
    {
        public static void Register()
        {
            CloudSaveBootstrap.RegisterSlots(CampaignSaveFiles.IsBodySlot, System.Array.Empty<string>(), CanRead);
            CloudSaveBootstrap.RegisterSlots(CampaignSaveFiles.IsInfoSlot, System.Array.Empty<string>(), CanReadInfo);
            CloudSaveBootstrap.RegisterSlots(CampaignSaveFiles.IsWorldStateSlot, System.Array.Empty<string>(), CanReadWorldState);
        }

        public static bool CanRead(string text)
        {
            CampaignSave.FromJson(text, CampaignLoadout.Format);
            return true;
        }

        public static bool CanReadInfo(string text)
        {
            SaveSlotInfoJson.FromJson(text);
            return true;
        }

        public static bool CanReadWorldState(string text)
        {
            WorldStateLedger.FromJson(text);
            return true;
        }

        // 同期は CloudSaveBootstrap.Storage を最初に引いたとき (BeforeSceneLoad 以降) に作られ、そのとき起動時のスロットを受け取るので、それより前に入れる。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void RegisterOnPlay()
        {
            Register();
        }
    }
}
