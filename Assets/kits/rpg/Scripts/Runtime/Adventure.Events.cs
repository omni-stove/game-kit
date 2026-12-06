using GameKit.Core;
using Rpg.Core;
using UnityEngine;

namespace Rpg.Runtime
{
    public sealed partial class Adventure
    {
        // 店・宿・戦闘・セーブ・クリアの命令で止まっているイベントと、その命令。止まっていなければ null
        public StoryScriptRunner WaitingEvent { get; private set; }

        public StoryCommand WaitingCommand { get; private set; }

        private void OnEventStarted(StoryScriptRunner runner)
        {
            runner.Suspended += command => OnSuspended(runner, command);
        }

        private void OnSuspended(StoryScriptRunner runner, StoryCommand command)
        {
            // 前のゲームのイベントが、新しいゲームに替わった後で止まっても開かない。
            if (_field == null || !ReferenceEquals(_field.RunningEvent, runner))
            {
                return;
            }

            WaitingEvent = runner;
            WaitingCommand = command;

            // 開く画面の下に前の台詞が残らないよう、窓を外す。続けるときにつなぎ直す。
            if (Bootstrap.Window != null)
            {
                Bootstrap.Window.Unbind();
            }

            switch (command.Type)
            {
                case FieldCommands.ShopId:
                    OpenFacility(MenuMode.OpenShop(((FieldFacility)command.Data).Id));
                    break;
                case FieldCommands.InnId:
                    OpenFacility(MenuMode.OpenInn(((FieldFacility)command.Data).Id));
                    break;
                case FieldCommands.BattleId:
                    var battle = (FieldBattle)command.Data;
                    var started = _game.StartBattle(battle.TroopId);
                    if (started != ModeSwitchResult.Switched)
                    {
                        Refused(started.ToString());
                        ResumeEvent(battle.Otherwise);
                    }

                    break;
                case FieldCommands.SaveId:
                    if (Saves == null)
                    {
                        Refused("no save storage is in use");
                        ResumeEvent(null);
                        break;
                    }

                    Open(SystemPage.Save);
                    break;
                case FieldCommands.ClearId:
                    Debug.Log(Log.Cleared(runner.Script.Id), this);
                    DropEvent();
                    Open(SystemPage.Cleared);
                    break;
                default:
                    // ゲームが足した命令で止まったときは、ゲームが Resume を呼ぶので触らない。
                    WaitingEvent = null;
                    WaitingCommand = null;
                    Rebind(runner);
                    break;
            }
        }

        private void OpenFacility(MenuOpenResult result)
        {
            if (result != MenuOpenResult.Opened)
            {
                Refused(result.ToString());
                ResumeEvent(null);
            }
        }

        private void Refused(string reason)
        {
            Debug.LogWarning(Log.EventCommandRefused(WaitingEvent.Script.Id, WaitingCommand.Type, reason), this);
        }

        // 店か宿を閉じたら、開いたイベントを続ける。
        private void EndFacilityCommand()
        {
            if (WaitingCommand != null && (WaitingCommand.Type == FieldCommands.ShopId || WaitingCommand.Type == FieldCommands.InnId))
            {
                ResumeEvent(null);
            }
        }

        // 勝てば次の命令へ、逃げたら otherwise のラベルへ進む。
        private void EndBattleCommand(BattleOutcome outcome)
        {
            if (WaitingCommand == null || WaitingCommand.Type != FieldCommands.BattleId)
            {
                return;
            }

            ResumeEvent(outcome == BattleOutcome.Won ? null : ((FieldBattle)WaitingCommand.Data).Otherwise);
        }

        // セーブの一覧を閉じたら、開いたイベントを続ける。
        private void EndSaveCommand()
        {
            if (WaitingCommand != null && WaitingCommand.Type == FieldCommands.SaveId)
            {
                ResumeEvent(null);
            }
        }

        private void ResumeEvent(string label)
        {
            var runner = WaitingEvent;
            WaitingEvent = null;
            WaitingCommand = null;
            if (runner == null || runner.State != StoryRunnerState.Suspended)
            {
                return;
            }

            // 続きの台詞を窓に出すため、続ける前につなぎ直す。
            Rebind(runner);
            runner.Resume(string.IsNullOrEmpty(label) ? null : label);
        }

        private void Rebind(StoryScriptRunner runner)
        {
            if (Bootstrap.Window != null)
            {
                Bootstrap.Window.Bind(runner);
            }
        }

        // 全滅やクリアでタイトルへ戻るときは、止めたイベントを続けずに捨てる。次のゲームを始めるとブートストラップが窓から外す。
        private void DropEvent()
        {
            WaitingEvent = null;
            WaitingCommand = null;
        }
    }
}
