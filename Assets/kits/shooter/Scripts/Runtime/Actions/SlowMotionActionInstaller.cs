using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    // 持ち主をプレイヤーにするのは、プレイヤーが消える (シーンを離れる) とルールを Off に戻すため。
    public sealed class SlowMotionActionInstaller : IPlayerActionInstaller
    {
        // ほかのアクションのコンポーネントは読まないので、並びは問わない。
        public const int InstallOrder = 350;

        // GameUi.Pause は後から差し替えられるので、今の Pause を渡さず、毎回 GameUi に聞きに行くものを渡す。
        private static readonly IPauseState _gameUiPause = new GameUiPause();

        public int Order => InstallOrder;

        // 要求はルールが On のときしか通らず、On にするのはここだけなので、専用サーバーかと一時停止もルールと一緒に渡す。
        // 時間の速さはプレイヤーではなく全体のものなので、プレイヤーにはコンポーネントを付けない。
        public void Install(GameObject player, GameRules rules)
        {
            TimeScaleArbiter.IsDedicatedServer = NetStartup.IsDedicatedServerBuild;
            TimeScaleArbiter.Pause = _gameUiPause;
            TimeScaleArbiter.ApplyRules(rules.Actions.SlowMotion, player);
        }

        private sealed class GameUiPause : IPauseState
        {
            public bool IsOpen => GameUi.IsPauseOpen;
        }
    }
}
