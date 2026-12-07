using System;
using GameKit.World;

namespace Shooter.Core
{
    // 決まりは core の JumpGrace に置き、ここでは MotorSpec から秒数を読むだけにする。呼び手が秒数の出どころを毎回選ばずに済むため。
    public static class JumpGraceStep
    {
        public static bool IsOpen(bool grounded, float graceLeft)
        {
            return JumpGrace.IsOpen(grounded, graceLeft);
        }

        public static float Step(float graceLeft, bool startedGrounded, bool jumpPressed, MotorSpec spec, float deltaSeconds)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            return JumpGrace.Step(graceLeft, startedGrounded, jumpPressed, spec.JumpGraceSeconds, deltaSeconds);
        }
    }
}
