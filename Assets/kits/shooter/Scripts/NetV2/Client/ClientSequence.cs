namespace Shooter.NetV2
{
    // サーバーは前に受けた番号以下を古い要求として捨てる (ServerVehicles.Drive・ServerDeployables.Drone) ので、使い切っても 0 や負へ一周させない。
    // 一周させると、それより後の要求が二度と受け付けられなくなるため。毎 tick 送り続けても使い切るのは 1 年余り先になる
    public static class ClientSequence
    {
        public static int Next(int current)
        {
            return current < int.MaxValue ? current + 1 : int.MaxValue;
        }
    }
}
