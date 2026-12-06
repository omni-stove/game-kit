namespace Rts.Core
{
    // 経済の頼みを断った訳。None は受けた。画面の文や音はゲームがこれから選ぶ。
    public enum EconomyRefusal
    {
        None,
        UnknownBuilding,
        NotOwned,
        UnderConstruction,
        CannotProduce,
        CannotBuild,
        MissingRequirement,
        QueueFull,
        QueueEmpty,
        NotEnoughResources,
        PopulationCapped,
        CannotPlace,
    }
}
