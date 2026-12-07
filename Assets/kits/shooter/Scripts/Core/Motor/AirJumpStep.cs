using System;
using GameKit.World;

namespace Shooter.Core
{
    // 決まりは core の AirJump に置き、ここでは MotorSpec から回数を読むだけにする。
    // 跳んだ後の速度と Jumped の知らせは、オフラインの PlayerMotor もネットの CharacterMotorSimulation も通る PlayerMotor.StepAirJump の 1 か所で決める。
    public static class AirJumpStep
    {
        public static int Step(int airJumpsUsed, bool grounded, bool jumpPressed, MotorSpec spec, out bool jumped)
        {
            return Step(airJumpsUsed, grounded, false, jumpPressed, spec, out jumped);
        }

        public static int Step(int airJumpsUsed, bool grounded, bool inJumpGrace, bool jumpPressed, MotorSpec spec, out bool jumped)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (airJumpsUsed < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(airJumpsUsed), airJumpsUsed, "airJumpsUsed must not be negative");
            }

            return AirJump.Step(airJumpsUsed, grounded, inJumpGrace, jumpPressed, spec.AirJumps, out jumped);
        }
    }
}
