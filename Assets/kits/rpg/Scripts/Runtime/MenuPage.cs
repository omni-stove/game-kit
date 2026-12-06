namespace Rpg.Runtime
{
    public enum MenuPage
    {
        // メニューが開いていない
        Closed,

        // ステータス・装備・道具・店・宿・閉じるの一覧
        Top,

        // 仲間を選んでステータスを見る
        Status,

        // 仲間の装備のスロットの一覧
        Gear,

        // スロットに付ける装備の候補。指している候補に付け替えた後のステータスの差を見せる
        GearPick,

        // 持っている物の一覧
        Items,

        // 道具を使う仲間を選ぶ
        ItemTarget,

        // 買う・売る・出るの一覧
        Shop,

        // 店の品揃え
        Buy,

        // 売れる持ち物
        Sell,

        // 泊まる・出るの一覧
        Inn,
    }
}
