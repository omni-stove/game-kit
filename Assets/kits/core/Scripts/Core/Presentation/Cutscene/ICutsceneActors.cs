namespace GameKit.Core
{
    // 役者の姿勢の読み書きをシーンの側に任せ、CutscenePlayback が Transform に触らずに済むようにする。
    public interface ICutsceneActors
    {
        bool TryGetPose(string actorId, out CutsceneAnchorPose pose);

        void Place(string actorId, CutsceneAnchorPose pose);

        // offsetSeconds はステートに入ってからの秒数。飛ばした先で動きの途中から見せるのに使う。blend が false なら切り替える。
        void Animate(string actorId, CutsceneActorMotion motion, float offsetSeconds, bool blend);
    }
}
