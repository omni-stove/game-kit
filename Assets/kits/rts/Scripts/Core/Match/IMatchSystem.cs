namespace Rts.Core
{
    // ユニットの命令によらず刻みごとに進める仕組み (建物の生産・視界・自動で撃ち返すなど)。命令を進めた後に、MatchSetup に並べた順に呼ぶ。
    public interface IMatchSystem
    {
        void Advance(Game game);
    }
}
