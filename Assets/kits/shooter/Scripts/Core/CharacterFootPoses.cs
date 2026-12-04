namespace Shooter.Core
{
    public static class CharacterFootPoses
    {
        // 重なるときは、足が地面から離れる姿勢・足の運びをクリップが決める姿勢を先に選び、地面に立つ姿勢の重みで IK を当てないようにする。
        public static CharacterFootPose Classify(CharacterPoseParameters parameters, bool riding, bool emoting, bool prone)
        {
            if (parameters.Dead)
            {
                return CharacterFootPose.Dead;
            }

            if (parameters.Downed)
            {
                return CharacterFootPose.Downed;
            }

            if (emoting)
            {
                return CharacterFootPose.Emote;
            }

            if (riding)
            {
                return CharacterFootPose.Riding;
            }

            if (parameters.Swimming)
            {
                return CharacterFootPose.Swim;
            }

            if (parameters.WallRun != CharacterPose.WallRunNone)
            {
                return CharacterFootPose.WallRun;
            }

            if (parameters.Parkour != CharacterPose.ParkourNone)
            {
                return CharacterFootPose.Parkour;
            }

            if (parameters.Slide)
            {
                return CharacterFootPose.Slide;
            }

            // 伏せは姿勢のパラメーターに無く、しゃがみや歩きの値のまま届くので、それらより先に見る。
            if (prone)
            {
                return CharacterFootPose.Prone;
            }

            if (parameters.Cover != CharacterPose.CoverNone)
            {
                return CharacterFootPose.Cover;
            }

            if (parameters.Aim)
            {
                return CharacterFootPose.Aim;
            }

            if (parameters.Crouch)
            {
                return CharacterFootPose.Crouch;
            }

            if (parameters.Speed > CharacterPose.WalkSpeedValue)
            {
                return CharacterFootPose.Run;
            }

            return parameters.Speed > CharacterPose.IdleSpeedValue ? CharacterFootPose.Walk : CharacterFootPose.Stand;
        }
    }
}
