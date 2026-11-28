using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class StateMachineTests
    {
        private static readonly string[] _startLog = { "enter idle" };
        private static readonly string[] _changeLog = { "enter idle", "tick idle", "exit idle", "enter chase", "tick chase" };
        private static readonly string[] _changeToLog = { "enter idle", "exit idle", "enter dead" };
        private static readonly string[] _stopLog = { "enter idle", "exit idle" };

        private enum Mode
        {
            Idle,
            Chase,
            Dead,
        }

        [Test]
        public void StartEntersTheFirstState()
        {
            var log = new List<string>();
            var machine = Logged(log);

            machine.Start("idle");

            Assert.That(machine.IsStarted, Is.True);
            Assert.That(machine.Current, Is.EqualTo("idle"));
            Assert.That(machine.HasPrevious, Is.False);
            Assert.That(machine.TicksInState, Is.EqualTo(0));
            Assert.That(log, Is.EqualTo(_startLog));
        }

        [Test]
        public void ATransitionExitsEntersAndTicksTheNewStateInTheSameTick()
        {
            var log = new List<string>();
            var machine = Logged(log);
            var sees = false;
            machine.AddTransition("idle", "chase", () => sees);
            machine.Start("idle");

            Assert.That(machine.Tick(), Is.False);
            sees = true;
            Assert.That(machine.Tick(), Is.True);

            Assert.That(machine.Current, Is.EqualTo("chase"));
            Assert.That(machine.Previous, Is.EqualTo("idle"));
            Assert.That(machine.TicksInState, Is.EqualTo(1));
            Assert.That(machine.TickCount, Is.EqualTo(2));
            Assert.That(log, Is.EqualTo(_changeLog));
        }

        [Test]
        public void TicksInStateLetsAConditionWaitForTicks()
        {
            var machine = new StateMachine<Mode>();
            machine.AddState(Mode.Idle);
            machine.AddState(Mode.Chase);
            machine.AddTransition(Mode.Idle, Mode.Chase, () => machine.TicksInState >= 3);
            machine.Start(Mode.Idle);

            machine.Tick();
            machine.Tick();
            machine.Tick();
            Assert.That(machine.Current, Is.EqualTo(Mode.Idle));

            machine.Tick();
            Assert.That(machine.Current, Is.EqualTo(Mode.Chase));
        }

        [Test]
        public void TheFirstTransitionAddedWins()
        {
            var machine = new StateMachine<Mode>();
            machine.AddState(Mode.Idle);
            machine.AddState(Mode.Chase);
            machine.AddState(Mode.Dead);
            machine.AddTransition(Mode.Idle, Mode.Chase, () => true);
            machine.AddTransition(Mode.Idle, Mode.Dead, () => true);
            machine.Start(Mode.Idle);

            machine.Tick();

            Assert.That(machine.Current, Is.EqualTo(Mode.Chase));
        }

        [Test]
        public void AnAnyTransitionGoesFirstAndSkipsTheStateItLeadsTo()
        {
            var machine = new StateMachine<Mode>();
            var enters = 0;
            machine.AddState(Mode.Idle);
            machine.AddState(Mode.Chase);
            machine.AddState(Mode.Dead, () => enters++, null, null);
            machine.AddTransition(Mode.Idle, Mode.Chase, () => true);
            machine.AddAnyTransition(Mode.Dead, () => true);
            machine.Start(Mode.Idle);

            machine.Tick();
            machine.Tick();
            machine.Tick();

            Assert.That(machine.Current, Is.EqualTo(Mode.Dead));
            Assert.That(enters, Is.EqualTo(1), "the dead state is not entered again every tick");
        }

        [Test]
        public void OnlyOneTransitionHappensInATick()
        {
            var machine = new StateMachine<Mode>();
            machine.AddState(Mode.Idle);
            machine.AddState(Mode.Chase);
            machine.AddTransition(Mode.Idle, Mode.Chase, () => true);
            machine.AddTransition(Mode.Chase, Mode.Idle, () => true);
            machine.Start(Mode.Idle);

            machine.Tick();
            Assert.That(machine.Current, Is.EqualTo(Mode.Chase));

            machine.Tick();
            Assert.That(machine.Current, Is.EqualTo(Mode.Idle));
        }

        [Test]
        public void ChangeToAndStopRunTheExitAndEnterHandlers()
        {
            var changeLog = new List<string>();
            var changed = Logged(changeLog);
            changed.Start("idle");
            changed.ChangeTo("dead");

            Assert.That(changed.Current, Is.EqualTo("dead"));
            Assert.That(changed.TicksInState, Is.EqualTo(0));
            Assert.That(changeLog, Is.EqualTo(_changeToLog));

            var stopLog = new List<string>();
            var stopped = Logged(stopLog);
            stopped.Start("idle");
            stopped.Stop();
            stopped.Stop();

            Assert.That(stopped.IsStarted, Is.False);
            Assert.That(stopped.Previous, Is.EqualTo("idle"));
            Assert.That(stopLog, Is.EqualTo(_stopLog));
            Assert.Throws<InvalidOperationException>(() => _ = stopped.Current);
        }

        [Test]
        public void AHandlerCannotChangeTheState()
        {
            var machine = new StateMachine<Mode>();
            machine.AddState(Mode.Idle, null, () => machine.ChangeTo(Mode.Chase), null);
            machine.AddState(Mode.Chase);
            machine.Start(Mode.Idle);

            Assert.Throws<InvalidOperationException>(() => machine.Tick());

            var conditional = new StateMachine<Mode>();
            conditional.AddState(Mode.Idle);
            conditional.AddState(Mode.Chase);
            conditional.AddTransition(Mode.Idle, Mode.Chase, () =>
            {
                conditional.ChangeTo(Mode.Chase);
                return false;
            });
            conditional.Start(Mode.Idle);

            Assert.Throws<InvalidOperationException>(() => conditional.Tick());
        }

        [Test]
        public void BrokenSetupIsRejected()
        {
            var machine = new StateMachine<string>();
            machine.AddState("idle");

            Assert.Throws<ArgumentException>(() => machine.AddState("idle"));
            Assert.Throws<ArgumentNullException>(() => machine.AddState(null));
            Assert.Throws<ArgumentException>(() => machine.AddTransition("idle", "missing", () => true));
            Assert.Throws<ArgumentException>(() => machine.AddAnyTransition("missing", () => true));
            Assert.Throws<ArgumentNullException>(() => machine.AddTransition("idle", "idle", null));
            Assert.Throws<InvalidOperationException>(() => machine.Tick());
            Assert.Throws<ArgumentException>(() => machine.Start("missing"));

            machine.Start("idle");
            Assert.Throws<InvalidOperationException>(() => machine.Start("idle"));
        }

        [Test]
        public void AComparerCanMakeKeysCaseInsensitive()
        {
            var machine = new StateMachine<string>(StringComparer.OrdinalIgnoreCase);
            machine.AddState("Idle");

            Assert.That(machine.Has("IDLE"), Is.True);
            Assert.Throws<ArgumentException>(() => machine.AddState("idle"));
        }

        private static StateMachine<string> Logged(List<string> log)
        {
            var machine = new StateMachine<string>();
            foreach (var name in new List<string> { "idle", "chase", "dead" })
            {
                machine.AddState(name, () => log.Add("enter " + name), () => log.Add("tick " + name), () => log.Add("exit " + name));
            }

            return machine;
        }
    }
}
