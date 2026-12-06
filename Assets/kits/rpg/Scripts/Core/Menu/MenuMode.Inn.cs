namespace Rpg.Core
{
    public sealed partial class MenuMode
    {
        // 倒れた仲間も起こす。宿を全滅からの立て直しの場にするため。
        public InnResult Stay()
        {
            if (!IsOpen || Inn == null)
            {
                return InnResult.NotOpen;
            }

            if (!Game.TrySpendMoney(Inn.Price))
            {
                return InnResult.NotEnoughMoney;
            }

            foreach (var member in Game.Party.Members)
            {
                Ailments.CureAll(member.Id);
                member.SetHp(member.MaxHp);
                member.SetMp(member.MaxMp);
            }

            return InnResult.Done;
        }
    }
}
