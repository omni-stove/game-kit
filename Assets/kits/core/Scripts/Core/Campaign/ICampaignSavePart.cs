namespace GameKit.Core
{
    // 持ち物などジャンルごとの項目は、セーブの根に並ぶ項目として部品に書かせる。前の版のセーブと同じ形の JSON を読み書きし続けるため。
    public interface ICampaignSavePart
    {
        void Write(CampaignSaveWriter writer);
    }
}
