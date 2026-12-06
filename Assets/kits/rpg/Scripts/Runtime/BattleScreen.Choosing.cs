using System.Collections.Generic;
using Rpg.Core;
using UnityEngine;

namespace Rpg.Runtime
{
    public sealed partial class BattleScreen
    {
        private static readonly BattleCommand[] _commandOrder =
        {
            BattleCommand.Attack, BattleCommand.Skill, BattleCommand.Item, BattleCommand.Guard, BattleCommand.Escape,
        };

        private readonly List<ScreenRow> _rows = new List<ScreenRow>();

        // 一覧の行ごとの Id。指示の一覧では BattleCommand の名前、スキルと道具の一覧ではその Id、相手の一覧では戦う者の Id
        private readonly List<string> _rowIds = new List<string>();

        // このラウンドで指示を決めた順。戻るで前の仲間を選び直すのに使う。
        private readonly List<string> _chosen = new List<string>();

        // 指示を選んでいる仲間の戦う者の Id。選んでいなければ空
        public string ActingId { get; private set; } = string.Empty;

        // 一覧の中の指している番号
        public int Selected { get; private set; }

        // 相手を選ぶ前に決めた指示。スキルと道具のときは PendingUseId にその Id が入る。
        public BattleCommand PendingCommand { get; private set; }

        public string PendingUseId { get; private set; } = string.Empty;

        public IReadOnlyList<string> RowIds => _rowIds;

        public IReadOnlyList<ScreenRow> Rows => _rows;

        public string SelectedId => Selected >= 0 && Selected < _rowIds.Count ? _rowIds[Selected] : string.Empty;

        private void ChooseCommand(ScreenCommand command)
        {
            switch (command)
            {
                case ScreenCommand.Up:
                case ScreenCommand.Left:
                    Move(-1);
                    break;
                case ScreenCommand.Down:
                case ScreenCommand.Right:
                    Move(1);
                    break;
                case ScreenCommand.Confirm:
                    Confirm();
                    break;
                case ScreenCommand.Cancel:
                    Back();
                    break;
            }
        }

        // 端で止めずに反対の端へ回す。一覧が短いので、戻るより回る方が早いため。
        private void Move(int step)
        {
            if (_rows.Count == 0)
            {
                return;
            }

            Selected = Wrap(Selected + step, _rows.Count);
            ScreenSounds.Play(_audio, _sounds.Cursor);
        }

        private void Confirm()
        {
            if (Selected < 0 || Selected >= _rows.Count)
            {
                return;
            }

            if (!_rows[Selected].Enabled)
            {
                ScreenSounds.Play(_audio, _sounds.Refuse);
                return;
            }

            switch (Phase)
            {
                case BattlePhase.Command:
                    ConfirmCommand(_commandOrder[Selected]);
                    break;
                case BattlePhase.Use:
                    ConfirmUse(SelectedId);
                    break;
                case BattlePhase.Target:
                    Submit(ChoiceFor(PendingCommand, PendingUseId, SelectedId));
                    break;
            }
        }

        private void ConfirmCommand(BattleCommand command)
        {
            PendingCommand = command;
            PendingUseId = string.Empty;
            switch (command)
            {
                case BattleCommand.Attack:
                    ScreenSounds.Play(_audio, _sounds.Confirm);
                    AimOrSubmit(Battle.Spec.Attack);
                    break;
                case BattleCommand.Skill:
                case BattleCommand.Item:
                    ScreenSounds.Play(_audio, _sounds.Confirm);
                    ShowUses(command);
                    break;
                default:
                    Submit(ChoiceFor(command, null, null));
                    break;
            }
        }

        private void ConfirmUse(string useId)
        {
            PendingUseId = useId;
            var use = PendingCommand == BattleCommand.Skill ? Battle.Spec.FindSkill(useId) : Battle.Spec.FindItem(useId);
            ScreenSounds.Play(_audio, _sounds.Confirm);
            AimOrSubmit(use.Effect);
        }

        // 1 人に効く技だけ相手を選ばせ、全体や自分に効く技はそのまま決める。
        private void AimOrSubmit(BattleEffectSpec effect)
        {
            if (!effect.TargetsOne)
            {
                Submit(ChoiceFor(PendingCommand, PendingUseId, null));
                return;
            }

            var actor = Battle.Find(ActingId);
            var side = effect.TargetsFoes ? Opposite(actor.Side) : actor.Side;
            var battlers = side == BattleSide.Party ? Battle.PartyBattlers : Battle.TroopBattlers;
            _rows.Clear();
            _rowIds.Clear();
            foreach (var battler in battlers)
            {
                // 仲間は倒れていても並びが変わらないよう薄くして残し、倒れた敵は姿も消えているので一覧から外す。
                if (battler.IsDown && side == BattleSide.Troop)
                {
                    continue;
                }

                _rows.Add(new ScreenRow(NameOf(battler.Id), null, !battler.IsDown));
                _rowIds.Add(battler.Id);
            }

            Phase = BattlePhase.Target;
            Selected = FirstEnabled();
        }

        private void Submit(BattleChoice choice)
        {
            var result = Battle.Choose(ActingId, choice);
            if (result != BattleChoiceResult.Accepted)
            {
                Debug.Log(Log.ChoiceRefused(ActingId, choice.Command, result), this);
                ScreenSounds.Play(_audio, _sounds.Refuse);
                Message = _text.Get(_keys.Refused(result));
                return;
            }

            ScreenSounds.Play(_audio, _sounds.Confirm);
            _chosen.Add(ActingId);
            NextChooser();
        }

        // 相手の一覧からはスキルか道具の一覧へ、そこからは指示の一覧へ、指示の一覧からは前の仲間の指示へ戻る。
        private void Back()
        {
            switch (Phase)
            {
                case BattlePhase.Target when PendingCommand == BattleCommand.Skill || PendingCommand == BattleCommand.Item:
                    ShowUses(PendingCommand);
                    Selected = Mathf.Max(0, _rowIds.IndexOf(PendingUseId));
                    break;
                case BattlePhase.Target:
                case BattlePhase.Use:
                    ShowCommands(ActingId);
                    Selected = System.Array.IndexOf(_commandOrder, PendingCommand);
                    break;
                case BattlePhase.Command:
                    if (_chosen.Count == 0)
                    {
                        return;
                    }

                    var previous = _chosen[_chosen.Count - 1];
                    _chosen.RemoveAt(_chosen.Count - 1);
                    Battle.Withdraw(previous);
                    ShowCommands(previous);
                    break;
                default:
                    return;
            }

            ScreenSounds.Play(_audio, _sounds.Cancel);
        }

        // 指示を待っている仲間の先頭を選ばせる。全員が決め終えたら 1 ラウンドを進めて見せ始める。
        private void NextChooser()
        {
            if (Battle.IsOver)
            {
                ClearChoosing();
                Phase = BattlePhase.Result;
                return;
            }

            var awaiting = Battle.AwaitingChoice;
            if (awaiting.Count > 0)
            {
                ShowCommands(awaiting[0]);
                return;
            }

            ClearChoosing();
            var events = Battle.RunRound();
            Phase = BattlePhase.Playing;
            _playback.Enqueue(events);
        }

        private void ShowCommands(string battlerId)
        {
            ActingId = battlerId;
            Phase = BattlePhase.Command;
            PendingUseId = string.Empty;
            _rows.Clear();
            _rowIds.Clear();
            foreach (var command in _commandOrder)
            {
                var enabled = command == BattleCommand.Skill ? SkillsOf(battlerId).Count > 0 : command != BattleCommand.Item || ItemsInBag().Count > 0;
                _rows.Add(new ScreenRow(_text.Get(_keys.Command(command)), null, enabled));
                _rowIds.Add(command.ToString());
            }

            Selected = 0;
        }

        private void ShowUses(BattleCommand command)
        {
            Phase = BattlePhase.Use;
            _rows.Clear();
            _rowIds.Clear();
            if (command == BattleCommand.Skill)
            {
                var actor = Battle.Find(ActingId);
                foreach (var skillId in SkillsOf(ActingId))
                {
                    var cost = Game.Content.FindSkill(skillId)?.MpCost ?? 0;
                    _rows.Add(new ScreenRow(UseNameOf(skillId), cost.ToString(System.Globalization.CultureInfo.InvariantCulture), cost <= actor.Mp));
                    _rowIds.Add(skillId);
                }
            }
            else
            {
                foreach (var itemId in ItemsInBag())
                {
                    var count = Game.Inventory.CountOf(itemId);
                    _rows.Add(new ScreenRow(UseNameOf(itemId), count.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                    _rowIds.Add(itemId);
                }
            }

            Selected = FirstEnabled();
        }

        // 戦闘での効き目を書いたスキルだけを出す。書いていないスキルは戦闘で使えないため。
        private List<string> SkillsOf(string battlerId)
        {
            var skills = new List<string>();
            var member = Battle.Find(battlerId)?.Member;
            if (member == null)
            {
                return skills;
            }

            foreach (var skillId in member.Spec.SkillIds)
            {
                if (Battle.Spec.FindSkill(skillId) != null)
                {
                    skills.Add(skillId);
                }
            }

            return skills;
        }

        private List<string> ItemsInBag()
        {
            var items = new List<string>();
            foreach (var item in Battle.Spec.Items)
            {
                if (Game.Inventory.CountOf(item.Id) > 0)
                {
                    items.Add(item.Id);
                }
            }

            return items;
        }

        private int FirstEnabled()
        {
            for (var i = 0; i < _rows.Count; i++)
            {
                if (_rows[i].Enabled)
                {
                    return i;
                }
            }

            return 0;
        }

        private void ClearChoosing()
        {
            ActingId = string.Empty;
            PendingUseId = string.Empty;
            Selected = 0;
            _rows.Clear();
            _rowIds.Clear();
            _chosen.Clear();
        }

        private static BattleChoice ChoiceFor(BattleCommand command, string useId, string targetId)
        {
            switch (command)
            {
                case BattleCommand.Attack:
                    return BattleChoice.Attack(targetId);
                case BattleCommand.Skill:
                    return BattleChoice.Skill(useId, targetId);
                case BattleCommand.Item:
                    return BattleChoice.Item(useId, targetId);
                case BattleCommand.Guard:
                    return BattleChoice.Guard();
                default:
                    return BattleChoice.Escape();
            }
        }

        private static BattleSide Opposite(BattleSide side)
        {
            return side == BattleSide.Party ? BattleSide.Troop : BattleSide.Party;
        }
    }
}
