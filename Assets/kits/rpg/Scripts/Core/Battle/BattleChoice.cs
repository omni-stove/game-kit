using GameKit.Core;

namespace Rpg.Core
{
    // 対象を書かない単体の技は、使うときに生きている相手から選ぶ。
    public sealed class BattleChoice
    {
        private BattleChoice(BattleCommand command, string useId, string targetId)
        {
            Command = command;
            UseId = SpecGuard.ReferenceId(useId);
            TargetId = SpecGuard.ReferenceId(targetId);
        }

        public BattleCommand Command { get; }

        public string UseId { get; }

        public string TargetId { get; }

        public static BattleChoice Attack(string targetId = null)
        {
            return new BattleChoice(BattleCommand.Attack, null, targetId);
        }

        public static BattleChoice Skill(string skillId, string targetId = null)
        {
            return new BattleChoice(BattleCommand.Skill, SpecLists.Id(skillId, nameof(skillId)), targetId);
        }

        public static BattleChoice Item(string itemId, string targetId = null)
        {
            return new BattleChoice(BattleCommand.Item, SpecLists.Id(itemId, nameof(itemId)), targetId);
        }

        public static BattleChoice Guard()
        {
            return new BattleChoice(BattleCommand.Guard, null, null);
        }

        public static BattleChoice Escape()
        {
            return new BattleChoice(BattleCommand.Escape, null, null);
        }
    }
}
