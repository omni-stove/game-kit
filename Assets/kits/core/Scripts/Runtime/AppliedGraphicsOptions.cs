using System;
using GameKit.Core;

namespace GameKit.Runtime
{
    // 画面の無い実行かの判定と既定値はゲームごとに違う (専用サーバーのビルドの見分け方やチューニングの置き場所) ので、キットは決めずに受け取る。
    public sealed class AppliedGraphicsOptions
    {
        private readonly Func<GraphicsSpec> _spec;
        private readonly Func<bool> _isHeadless;

        // spec を関数で受けるのは、ゲームがチューニングを読み直したときに、組み立て直さずに新しい値を使うため。
        public AppliedGraphicsOptions(Func<GraphicsSpec> spec, Func<bool> isHeadless, bool isDedicatedServer)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _isHeadless = isHeadless ?? throw new ArgumentNullException(nameof(isHeadless));
            IsDedicatedServer = isDedicatedServer;
        }

        public static AppliedGraphicsOptions Default { get; } =
            new AppliedGraphicsOptions(() => GraphicsSpec.Default, () => false, false);

        // 返す値が null でも止めず kit の既定値にするのは、起動の途中で画質の設定のために落とさないため。
        public GraphicsSpec Spec => _spec() ?? GraphicsSpec.Default;

        public bool IsHeadless => _isHeadless();

        // 専用サーバーは自分の刻みで回すので、プレイヤー向けの画質の設定を読まず、入れもしない。
        public bool IsDedicatedServer { get; }
    }
}
