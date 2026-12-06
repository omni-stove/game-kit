namespace Rpg.Core
{
    // フィールド・戦闘・メニューの中身はゲームやこの後のキットの部品が持つ。進行はモードを切り替えて知らせるだけで、中で何をするかは知らない。
    public interface IMode
    {
        ModeKind Kind { get; }

        void Enter(Game game);

        void Leave(Game game);

        void Tick(Game game, float deltaSeconds);
    }
}
