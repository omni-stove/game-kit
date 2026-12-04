using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SquadOrderLogKindTests
    {
        private enum Command
        {
            Idle,

            Guard,

            Charge,
        }

        [Test]
        public void AnyKitsOrderKindIsWrittenByItsName()
        {
            Assert.That(
                SquadOrderLog.Issued(Command.Guard, "Gate 1", new Vector3(1f, 0f, 10f), 3, true),
                Is.EqualTo("[Squad] order kind=Guard target=Gate_1 at=(1.00, 0.00, 10.00) recipients=3 squads=true"));
            Assert.That(
                SquadOrderLog.Accepted("Mate_2", Command.Charge, null, Vector3.Zero),
                Is.EqualTo("[Squad] accepted id=Mate_2 kind=Charge target=none at=(0.00, 0.00, 0.00)"));
            Assert.That(
                SquadOrderLog.Done("Mate_2", Command.Charge, "TargetGone", Command.Idle),
                Is.EqualTo("[Squad] done id=Mate_2 kind=Charge reason=TargetGone next=Idle"));
            Assert.That(
                SquadOrderLog.Screen(Command.Guard, new PingScreenPlacement(false, 0f, 0.25f, 0f, PingScreenEdge.Left)),
                Is.EqualTo("[Squad] screen kind=Guard onScreen=false edge=Left at=(0.00, 0.25)"));
        }
    }
}
