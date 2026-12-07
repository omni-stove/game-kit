namespace Rts.Core
{
    // 声の命令を断った訳。None は受けた。返事の文言キーは RtsVoiceSpec.RefusedKeyPrefix に VoiceOrderRefusals.KeyOf を付けたもの。
    public enum VoiceOrderRefusal
    {
        None,

        // 文法に合わないか、枠の値が決まらなかった。
        NotUnderstood,

        // この試合に、その命令を受ける命令の種類か経済が無い。
        Unavailable,

        // 班に生きているユニットがいない。
        NoUnits,

        // 「さっきの班」と言ったが、直前に選んだか話した班が無い。
        NoLastSquad,

        // 「あれ」と言ったが、直前に指したか話した目印や相手が無いか、もういない。
        NoLastTarget,

        // 言った種類の敵が、いま見えていない。
        TargetNotVisible,

        // この命令には、目印か相手が要る。
        NoTarget,

        // 退く先にする建物が無い。
        NoHome,

        // 言った種類の建物を持っていない。
        NoBuilding,

        // 以下は経済が断った訳 (EconomyRefusal) をそのまま返す。
        UnderConstruction,
        CannotProduce,
        MissingRequirement,
        QueueFull,
        NotEnoughResources,
        PopulationCapped,

        // 採りに行かせたが、班に作業員がいない。
        NoWorkers,

        // 採りに行かせたが、見たことのある尽きていない資源の置き場が無い。
        NoResource,
    }

    public static class VoiceOrderRefusals
    {
        // 文言キーの後ろに付ける名前。enum の名前を変えても、ゲームが書いた文言キーが外れないよう、ここに書いて固定する。
        public static string KeyOf(VoiceOrderRefusal refusal)
        {
            switch (refusal)
            {
                case VoiceOrderRefusal.None:
                    return "none";
                case VoiceOrderRefusal.NotUnderstood:
                    return "notUnderstood";
                case VoiceOrderRefusal.Unavailable:
                    return "unavailable";
                case VoiceOrderRefusal.NoUnits:
                    return "noUnits";
                case VoiceOrderRefusal.NoLastSquad:
                    return "noLastSquad";
                case VoiceOrderRefusal.NoLastTarget:
                    return "noLastTarget";
                case VoiceOrderRefusal.TargetNotVisible:
                    return "targetNotVisible";
                case VoiceOrderRefusal.NoTarget:
                    return "noTarget";
                case VoiceOrderRefusal.NoHome:
                    return "noHome";
                case VoiceOrderRefusal.NoBuilding:
                    return "noBuilding";
                case VoiceOrderRefusal.UnderConstruction:
                    return "underConstruction";
                case VoiceOrderRefusal.CannotProduce:
                    return "cannotProduce";
                case VoiceOrderRefusal.MissingRequirement:
                    return "missingRequirement";
                case VoiceOrderRefusal.QueueFull:
                    return "queueFull";
                case VoiceOrderRefusal.NotEnoughResources:
                    return "notEnoughResources";
                case VoiceOrderRefusal.PopulationCapped:
                    return "populationCapped";
                case VoiceOrderRefusal.NoWorkers:
                    return "noWorkers";
                case VoiceOrderRefusal.NoResource:
                    return "noResource";
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(refusal), refusal, "not a voice order refusal");
            }
        }

        // 声で頼んだ生産を経済が断った訳。建物を持っているかは声の側が先に確かめるので、それ以外は作れないとまとめる。
        public static VoiceOrderRefusal FromEconomy(EconomyRefusal refusal)
        {
            switch (refusal)
            {
                case EconomyRefusal.None:
                    return VoiceOrderRefusal.None;
                case EconomyRefusal.UnderConstruction:
                    return VoiceOrderRefusal.UnderConstruction;
                case EconomyRefusal.MissingRequirement:
                    return VoiceOrderRefusal.MissingRequirement;
                case EconomyRefusal.QueueFull:
                    return VoiceOrderRefusal.QueueFull;
                case EconomyRefusal.NotEnoughResources:
                    return VoiceOrderRefusal.NotEnoughResources;
                case EconomyRefusal.PopulationCapped:
                    return VoiceOrderRefusal.PopulationCapped;
                case EconomyRefusal.UnknownBuilding:
                case EconomyRefusal.NotOwned:
                    return VoiceOrderRefusal.NoBuilding;
                default:
                    return VoiceOrderRefusal.CannotProduce;
            }
        }
    }
}
