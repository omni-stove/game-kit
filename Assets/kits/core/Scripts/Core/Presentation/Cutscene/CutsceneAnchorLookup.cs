namespace GameKit.Core
{
    // 目印は動くものに付いていることがあるので、再生は進めるたびにこれで今の姿勢を引き直す。
    public delegate bool CutsceneAnchorLookup(string anchorId, out CutsceneAnchorPose pose);
}
