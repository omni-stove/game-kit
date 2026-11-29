using System;

namespace GameKit.Core
{
    public sealed class SceneTransition
    {
        private readonly SceneTransitionSpec _spec;
        private float _stageSeconds;
        private float _progress;

        public SceneTransition(SceneTransitionSpec spec, string sceneId)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
            SceneId = SpecLists.Id(sceneId, nameof(sceneId));

            // 表に無い Id を投げずに失敗の段階で返すのは、Id がデータから来るので、調整の誤りでゲームを止めず呼んだ側に扱わせるため。
            var scene = spec.Find(SceneId);
            if (scene == null)
            {
                ScenePath = string.Empty;
                Failure = SceneTransitionFailure.UnknownScene;
                Stage = SceneTransitionStage.Failed;
                return;
            }

            ScenePath = scene.ScenePath;
            Stage = spec.FadeOutSeconds > 0f ? SceneTransitionStage.FadingOut : SceneTransitionStage.Loading;
        }

        public string SceneId { get; }

        public string ScenePath { get; }

        public SceneTransitionStage Stage { get; private set; }

        public SceneTransitionFailure Failure { get; private set; }

        public float StageSeconds => _stageSeconds;

        public bool IsOver => Stage == SceneTransitionStage.Finished || Stage == SceneTransitionStage.Failed;

        public float Darkness
        {
            get
            {
                switch (Stage)
                {
                    case SceneTransitionStage.FadingOut:
                        return Fraction(_stageSeconds, _spec.FadeOutSeconds);
                    case SceneTransitionStage.Loading:
                        return 1f;
                    case SceneTransitionStage.FadingIn:
                        return 1f - Fraction(_stageSeconds, _spec.FadeInSeconds);
                    default:
                        // 失敗したときは前のシーンが残っているので、覆ったままにせず見せる。ゲームが失敗を扱わなくても真っ暗なまま止まらないようにするため。
                        return 0f;
                }
            }
        }

        public float Progress => _progress;

        public SceneTransitionFrame Frame => new SceneTransitionFrame(Stage, Darkness, Progress);

        // 段階が変わった呼び出しの余りの時間は次の段階へ持ち越さない。読み込みを始める前の進み具合を読まず、
        // 読み込みの終わりの重いフレームで明転を飛ばさないようにするため。
        public SceneTransitionFrame Advance(float deltaSeconds, float loadProgress)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            if (float.IsNaN(loadProgress))
            {
                throw new ArgumentOutOfRangeException(nameof(loadProgress), loadProgress, "loadProgress must be a number");
            }

            var loaded = Math.Clamp(loadProgress, 0f, 1f);
            switch (Stage)
            {
                case SceneTransitionStage.FadingOut:
                    _stageSeconds += deltaSeconds;
                    if (_stageSeconds >= _spec.FadeOutSeconds)
                    {
                        Enter(SceneTransitionStage.Loading);
                    }

                    break;
                case SceneTransitionStage.Loading:
                    _stageSeconds += deltaSeconds;
                    _progress = Math.Max(_progress, Shown(loaded));
                    if (loaded >= 1f && _stageSeconds >= _spec.MinimumLoadingSeconds)
                    {
                        _progress = 1f;
                        Enter(_spec.FadeInSeconds > 0f ? SceneTransitionStage.FadingIn : SceneTransitionStage.Finished);
                    }

                    break;
                case SceneTransitionStage.FadingIn:
                    _stageSeconds += deltaSeconds;
                    if (_stageSeconds >= _spec.FadeInSeconds)
                    {
                        Enter(SceneTransitionStage.Finished);
                    }

                    break;
            }

            return Frame;
        }

        public SceneTransitionFrame Fail(SceneTransitionFailure failure)
        {
            SpecGuard.Defined(failure, nameof(failure));
            if (failure == SceneTransitionFailure.None)
            {
                throw new ArgumentOutOfRangeException(nameof(failure), failure, "failure must name what went wrong");
            }

            if (IsOver)
            {
                throw new InvalidOperationException("the scene transition to " + SceneId + " is already over (" + Stage + ")");
            }

            Failure = failure;
            Enter(SceneTransitionStage.Failed);
            return Frame;
        }

        private static float Fraction(float seconds, float length)
        {
            return length > 0f ? Math.Min(1f, seconds / length) : 1f;
        }

        // 読み込みの進み具合をそのまま見せず、最低の時間に合わせて伸ばす。すぐ読み終えても棒が一瞬で満ちず、最低の時間の終わりにちょうど満ちるようにするため。
        private float Shown(float loaded)
        {
            return _spec.MinimumLoadingSeconds > 0f ? Math.Min(loaded, _stageSeconds / _spec.MinimumLoadingSeconds) : loaded;
        }

        private void Enter(SceneTransitionStage stage)
        {
            Stage = stage;
            _stageSeconds = 0f;
        }
    }
}
