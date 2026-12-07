using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.World;

namespace Brawler.Core
{
    // 1 回の Step で 1 フレーム進める。全員を動かしてから当たりを見るので、同じフレームに出た技は並びの順によらず当たる。
    public sealed class Brawl
    {
        private readonly List<Fighter> _fighters = new List<Fighter>();
        private readonly HitStop _hitStop;
        private readonly SlowMotion _slowMotion;
        private readonly bool _networkSession;
        private readonly List<PendingHit> _pending = new List<PendingHit>();
        private bool[] _frozen = Array.Empty<bool>();
        private int[] _grabTargets = Array.Empty<int>();
        private float[] _grabDistances = Array.Empty<float>();
        private bool[] _grabbing = Array.Empty<bool>();
        private int[] _takenBy = Array.Empty<int>();

        public Brawl(Tuning tuning, MoveCatalog moves, HitStop hitStop, SlowMotion slowMotion, bool networkSession)
        {
            Tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            Moves = moves ?? throw new ArgumentNullException(nameof(moves));
            _hitStop = hitStop ?? throw new ArgumentNullException(nameof(hitStop));
            _slowMotion = slowMotion;
            _networkSession = networkSession;
        }

        public Tuning Tuning { get; }

        public MoveCatalog Moves { get; }

        public IReadOnlyList<Fighter> Fighters => _fighters;

        public int Add(int team, float x, float z, int facing)
        {
            return Add(team, x, z, facing, Tuning.MaxHealth);
        }

        public int Add(int team, float x, float z, int facing, int health)
        {
            _fighters.Add(new Fighter(team, x, Tuning.ClampToLane(z), facing, Tuning.MaxHealth, health));
            return _fighters.Count - 1;
        }

        public int Add(int team, float x, float z, int facing, int maxHealth, MoveSpec attack, float speedScale, bool grabbable)
        {
            if (attack != null && attack.Grab)
            {
                throw new ArgumentException("attack names the grab '" + attack.Id + "', which only the grab input may start", nameof(attack));
            }

            var fighter = new Fighter(team, x, Tuning.ClampToLane(z), facing, maxHealth, maxHealth)
            {
                Attack = attack,
                SpeedScale = SpecGuard.PositiveFinite(speedScale, nameof(speedScale)),
                Grabbable = grabbable,
            };
            _fighters.Add(fighter);
            return _fighters.Count - 1;
        }

        // つかみを放さずに戻すと、立ち直った後に前のつかみの投げが当たったり、つかまれたままになったりするので、両向きとも放す。
        public void Revive(int index, float x, float z)
        {
            if (index < 0 || index >= _fighters.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, nameof(index) + " must name a fighter");
            }

            if (float.IsNaN(x) || float.IsInfinity(x))
            {
                throw new ArgumentOutOfRangeException(nameof(x), x, nameof(x) + " must be finite");
            }

            var fighter = _fighters[index];
            Release(index, fighter);
            if (fighter.HeldBy != Fighter.NoOne && _fighters[fighter.HeldBy].Holding == index)
            {
                _fighters[fighter.HeldBy].Holding = Fighter.NoOne;
            }

            fighter.EndMove();
            fighter.HeldBy = Fighter.NoOne;
            fighter.Health = fighter.MaxHealth;
            fighter.X = x;
            fighter.Y = 0f;
            fighter.Z = Tuning.ClampToLane(z);
            fighter.VelocityX = 0f;
            fighter.VelocityY = 0f;
            fighter.StateFrames = 0;
            fighter.HitStopFrames = 0;
            fighter.UsedAirAttack = false;
            fighter.State = FighterState.Idle;
        }

        public void Step(IReadOnlyList<InputFrame> inputs, ICollection<BrawlEvent> events)
        {
            if (events == null)
            {
                throw new ArgumentNullException(nameof(events));
            }

            if (_frozen.Length != _fighters.Count)
            {
                _frozen = new bool[_fighters.Count];
            }

            // 技の終わりを Tick で見ると、硬直が 0 の技は最後の持続のフレームの当たりを見る前に終わってしまうので、次のフレームの頭で終える。
            // つかみを決める前に終えるのは、硬直が明けたフレームに押したつかみと、技を終えたばかりの相手へのつかみを落とさないため。
            for (var i = 0; i < _fighters.Count; i++)
            {
                var fighter = _fighters[i];
                if (fighter.HitStopFrames <= 0 && fighter.State == FighterState.Attacking && fighter.MoveFrame >= fighter.Move.TotalFrames)
                {
                    Release(i, fighter);
                    fighter.EndMove();
                    fighter.State = fighter.IsAirborne ? FighterState.Jumping : FighterState.Idle;
                }
            }

            PlanGrabs(inputs);

            for (var i = 0; i < _fighters.Count; i++)
            {
                var fighter = _fighters[i];
                _frozen[i] = fighter.HitStopFrames > 0;
                if (_frozen[i])
                {
                    fighter.HitStopFrames--;
                    continue;
                }

                var input = inputs != null && i < inputs.Count ? inputs[i] : InputFrame.None;
                Control(i, fighter, input, events);
                Travel(i, fighter, events);
                Tick(i, fighter, events);
            }

            for (var i = 0; i < _fighters.Count; i++)
            {
                if (!_frozen[i])
                {
                    Strike(i);
                }
            }

            // 当たりを全部集めてからまとめて当てる。1 人ずつ当てると、先に当たった側の技が消えて後の相手の当たりが落ち、並びの順で勝ち負けが決まるため。
            foreach (var pending in _pending)
            {
                // 同じフレームの前の当たりで倒れた相手には当て直さない。無敵は見ず体力だけを見るのは、相打ちを落とさないため。
                if (_fighters[pending.Target].Health <= 0)
                {
                    continue;
                }

                Hit(pending.Attacker, _fighters[pending.Attacker], pending.Target, _fighters[pending.Target], pending.Move, events);
            }

            _pending.Clear();
        }

        // つかみは動く前に全員分の入力と状態から決める。動きながら Held にすると、先に動いた側が勝ち、並びの順で結果が変わるため。
        // つかむ側同士はつかめず、同じ相手を狙うなら近い方 (同じ近さなら若い番号) が取り、同じフレームに技を出す相手もつかみが先になる。
        private void PlanGrabs(IReadOnlyList<InputFrame> inputs)
        {
            if (_grabTargets.Length != _fighters.Count)
            {
                _grabTargets = new int[_fighters.Count];
                _grabDistances = new float[_fighters.Count];
                _grabbing = new bool[_fighters.Count];
                _takenBy = new int[_fighters.Count];
            }

            var special = Moves.Special;
            var grabbing = _grabbing;
            for (var i = 0; i < _fighters.Count; i++)
            {
                _grabTargets[i] = Fighter.NoOne;
                var fighter = _fighters[i];
                var input = inputs != null && i < inputs.Count ? inputs[i] : InputFrame.None;
                var grounded = fighter.State == FighterState.Idle || fighter.State == FighterState.Walking || fighter.State == FighterState.Running;
                grabbing[i] = input.Grab && grounded && fighter.HitStopFrames <= 0 && !(input.Special && fighter.Health > special.HealthCost);
            }

            var taken = _takenBy;
            for (var j = 0; j < taken.Length; j++)
            {
                taken[j] = Fighter.NoOne;
            }

            for (var i = 0; i < _fighters.Count; i++)
            {
                if (!grabbing[i])
                {
                    continue;
                }

                var fighter = _fighters[i];
                var target = Fighter.NoOne;
                var nearest = float.MaxValue;
                for (var j = 0; j < _fighters.Count; j++)
                {
                    var other = _fighters[j];
                    if (j == i || grabbing[j] || other.Team == fighter.Team || !CanBeGrabbed(other) || !Tuning.WithinHitDepth(fighter.Z, other.Z))
                    {
                        continue;
                    }

                    var distance = Math.Abs(other.X - fighter.X);
                    if (distance <= Tuning.GrabRange && distance < nearest)
                    {
                        nearest = distance;
                        target = j;
                    }
                }

                if (target == Fighter.NoOne)
                {
                    continue;
                }

                var rival = taken[target];
                if (rival == Fighter.NoOne || nearest < _grabDistances[rival])
                {
                    if (rival != Fighter.NoOne)
                    {
                        _grabTargets[rival] = Fighter.NoOne;
                    }

                    taken[target] = i;
                    _grabTargets[i] = target;
                    _grabDistances[i] = nearest;
                }
            }

            for (var i = 0; i < _fighters.Count; i++)
            {
                var target = _grabTargets[i];
                if (target == Fighter.NoOne)
                {
                    continue;
                }

                var held = _fighters[target];
                held.EndMove();
                held.State = FighterState.Held;
                held.HeldBy = i;
                held.VelocityX = 0f;
            }
        }

        private readonly struct PendingHit
        {
            public PendingHit(int attacker, int target, MoveSpec move)
            {
                Attacker = attacker;
                Target = target;
                Move = move;
            }

            public int Attacker { get; }

            public int Target { get; }

            public MoveSpec Move { get; }
        }

        private void Control(int index, Fighter fighter, InputFrame input, ICollection<BrawlEvent> events)
        {
            switch (fighter.State)
            {
                case FighterState.Idle:
                case FighterState.Walking:
                case FighterState.Running:
                    Grounded(index, fighter, input, events);
                    break;
                case FighterState.Jumping:
                    if (input.Attack && !fighter.UsedAirAttack)
                    {
                        fighter.UsedAirAttack = true;
                        fighter.StartMove(Moves.JumpAttack);
                    }

                    break;
                case FighterState.Attacking:
                    // 当たる前に押した分も覚えておき、当たった次のフレームにつなぐ (当たりを見てから押すのでは間に合わない速さの技があるため)。
                    if (input.Attack && fighter.Move.Next != null)
                    {
                        fighter.ChainBuffered = true;
                    }

                    if (fighter.ChainBuffered && fighter.MoveHit && fighter.Move.Next != null)
                    {
                        fighter.StartMove(Moves.Find(fighter.Move.Next));
                    }

                    break;
            }
        }

        private void Grounded(int index, Fighter fighter, InputFrame input, ICollection<BrawlEvent> events)
        {
            if (input.Special && TrySpecial(index, fighter, events))
            {
                return;
            }

            if (input.Grab && TryGrab(index, fighter, events))
            {
                return;
            }

            if (input.Attack)
            {
                fighter.StartMove(fighter.State == FighterState.Running ? Moves.DashAttack : fighter.Attack ?? Moves.Light);
                return;
            }

            var running = input.Run && input.MoveX != 0f;
            fighter.VelocityX = input.MoveX * (running ? Tuning.RunSpeed : Tuning.WalkSpeed) * fighter.SpeedScale;
            if (input.MoveX != 0f)
            {
                fighter.Facing = input.MoveX < 0f ? -1 : 1;
            }

            if (input.Jump)
            {
                fighter.VelocityY = Tuning.JumpSpeed;
                fighter.UsedAirAttack = false;
                fighter.State = FighterState.Jumping;
                return;
            }

            fighter.Z = Tuning.ClampToLane(fighter.Z + (input.MoveZ * Tuning.DepthSpeed * fighter.SpeedScale * Tuning.StepSeconds));
            if (running)
            {
                fighter.State = FighterState.Running;
            }
            else
            {
                fighter.State = input.MoveX != 0f || input.MoveZ != 0f ? FighterState.Walking : FighterState.Idle;
            }
        }

        private bool TrySpecial(int index, Fighter fighter, ICollection<BrawlEvent> events)
        {
            var move = Moves.Special;

            // 払って 0 になると自分の技で倒れてしまうので、残りがちょうど払う分のときも出さない。
            if (fighter.Health <= move.HealthCost)
            {
                events.Add(new BrawlEvent(BrawlEventKind.SpecialRefused, index, Fighter.NoOne, move.Id, move.HealthCost));
                return false;
            }

            fighter.Health -= move.HealthCost;
            fighter.StartMove(move);
            events.Add(new BrawlEvent(BrawlEventKind.SpecialPaid, index, Fighter.NoOne, move.Id, move.HealthCost));
            return true;
        }

        private bool TryGrab(int index, Fighter fighter, ICollection<BrawlEvent> events)
        {
            var target = index < _grabTargets.Length ? _grabTargets[index] : Fighter.NoOne;
            if (target == Fighter.NoOne)
            {
                return false;
            }

            var held = _fighters[target];
            if (held.X != fighter.X)
            {
                fighter.Facing = held.X < fighter.X ? -1 : 1;
            }

            fighter.Holding = target;
            fighter.StartMove(Moves.Grab);
            events.Add(new BrawlEvent(BrawlEventKind.Grabbed, index, target, Moves.Grab.Id, 0));
            return true;
        }

        private static bool CanBeGrabbed(Fighter fighter)
        {
            if (!fighter.Grabbable || fighter.IsAirborne || fighter.IsInvincible)
            {
                return false;
            }

            switch (fighter.State)
            {
                case FighterState.Idle:
                case FighterState.Walking:
                case FighterState.Running:
                case FighterState.Hitstun:
                    return true;
                default:
                    return false;
            }
        }

        private void Travel(int index, Fighter fighter, ICollection<BrawlEvent> events)
        {
            switch (fighter.State)
            {
                case FighterState.Attacking:
                    if (!fighter.IsAirborne)
                    {
                        var moving = fighter.MoveFrame < fighter.Move.Startup + fighter.Move.Active;
                        fighter.VelocityX = moving ? fighter.Facing * fighter.Move.Advance : 0f;
                    }

                    break;
                case FighterState.Held:
                case FighterState.Down:
                case FighterState.GettingUp:
                case FighterState.Defeated:
                    fighter.VelocityX = 0f;
                    break;
            }

            var step = Tuning.StepSeconds;
            fighter.X += fighter.VelocityX * step;

            // 浮かせの無い技で倒したときは高さも上向きの速さも 0 なので、Launched のときは地面にいても一度落として着地させる。
            if (fighter.IsAirborne || fighter.State == FighterState.Launched)
            {
                // 落ちる速さに上限を設けないのは、床が高さ 0 の平らな面だけで、浮いている間がどれも短く、速さが際限なく増えないため。
                var vertical = fighter.VelocityY;
                fighter.Y += VerticalStep.Advance(ref vertical, Tuning.Gravity, float.PositiveInfinity, step);
                fighter.VelocityY = vertical;
                if (fighter.Y <= 0f)
                {
                    fighter.Y = 0f;
                    fighter.VelocityY = 0f;
                    Land(index, fighter, events);
                }
            }
        }

        private void Land(int index, Fighter fighter, ICollection<BrawlEvent> events)
        {
            switch (fighter.State)
            {
                case FighterState.Jumping:
                    fighter.State = FighterState.Idle;
                    fighter.VelocityX = 0f;
                    break;
                case FighterState.Attacking:
                    fighter.EndMove();
                    fighter.State = FighterState.Idle;
                    fighter.VelocityX = 0f;
                    break;
                case FighterState.Launched:
                    fighter.VelocityX = 0f;
                    if (fighter.Health <= 0)
                    {
                        fighter.State = FighterState.Defeated;
                        events.Add(new BrawlEvent(BrawlEventKind.Defeated, Fighter.NoOne, index, null, 0));
                    }
                    else
                    {
                        fighter.State = FighterState.Down;
                        fighter.StateFrames = Tuning.DownFrames;
                        events.Add(new BrawlEvent(BrawlEventKind.Down, Fighter.NoOne, index, null, 0));
                    }

                    break;
            }
        }

        private void Tick(int index, Fighter fighter, ICollection<BrawlEvent> events)
        {
            switch (fighter.State)
            {
                case FighterState.Attacking:
                    fighter.MoveFrame++;
                    if (fighter.Move.Grab && fighter.MoveFrame == fighter.Move.Startup + 1)
                    {
                        Throw(index, fighter, events);
                    }

                    break;
                case FighterState.Hitstun:
                    fighter.StateFrames--;
                    if (fighter.StateFrames <= 0)
                    {
                        fighter.State = FighterState.Idle;
                        fighter.VelocityX = 0f;
                    }

                    break;
                case FighterState.Down:
                    fighter.StateFrames--;
                    if (fighter.StateFrames <= 0)
                    {
                        fighter.State = FighterState.GettingUp;
                        fighter.StateFrames = Tuning.GetUpFrames;
                    }

                    break;
                case FighterState.GettingUp:
                    fighter.StateFrames--;
                    if (fighter.StateFrames <= 0)
                    {
                        fighter.State = FighterState.Idle;
                        events.Add(new BrawlEvent(BrawlEventKind.GotUp, Fighter.NoOne, index, null, 0));
                    }

                    break;
            }
        }

        private void Throw(int index, Fighter fighter, ICollection<BrawlEvent> events)
        {
            var target = fighter.Holding;
            fighter.Holding = Fighter.NoOne;
            if (target == Fighter.NoOne)
            {
                return;
            }

            var held = _fighters[target];
            if (held.State != FighterState.Held || held.HeldBy != index)
            {
                return;
            }

            // 投げられた側は当たりを当てるまで Held のままにする。ここで Idle にすると、同じフレームの後で動く側だけ自由に動けてしまう。
            _pending.Add(new PendingHit(index, target, fighter.Move));
        }

        private void Release(int index, Fighter fighter)
        {
            var target = fighter.Holding;
            fighter.Holding = Fighter.NoOne;
            if (target == Fighter.NoOne)
            {
                return;
            }

            var held = _fighters[target];
            if (held.State == FighterState.Held && held.HeldBy == index)
            {
                held.HeldBy = Fighter.NoOne;
                held.State = FighterState.Idle;
            }
        }

        private void Strike(int index)
        {
            var attacker = _fighters[index];
            if (attacker.State != FighterState.Attacking || attacker.Move.Grab || !attacker.Move.IsActiveAt(attacker.MoveFrame))
            {
                return;
            }

            var move = attacker.Move;
            var box = move.HitBox(attacker);
            for (var j = 0; j < _fighters.Count; j++)
            {
                var target = _fighters[j];
                if (j == index || target.Team == attacker.Team || target.IsInvincible || target.State == FighterState.Held || attacker.HasStruck(j))
                {
                    continue;
                }

                if (Tuning.WithinHitDepth(attacker.Z, target.Z) && box.Overlaps(Tuning.BodyBox(target.X, target.Y)))
                {
                    _pending.Add(new PendingHit(index, j, move));
                }
            }
        }

        private void Hit(int index, Fighter attacker, int targetIndex, Fighter target, MoveSpec move, ICollection<BrawlEvent> events)
        {
            attacker.MarkStruck(targetIndex);
            target.HeldBy = Fighter.NoOne;
            var damage = Math.Min(move.Damage, target.Health);
            target.Health -= damage;

            int away;
            if (target.X > attacker.X)
            {
                away = 1;
            }
            else if (target.X < attacker.X)
            {
                away = -1;
            }
            else
            {
                away = attacker.Facing;
            }

            Release(targetIndex, target);
            target.EndMove();
            target.Facing = -away;
            target.VelocityX = away * move.Knockback;
            if (target.Health <= 0 || move.KnocksAirborne || target.IsAirborne)
            {
                target.State = FighterState.Launched;
                target.VelocityY = move.Launch;
                target.StateFrames = 0;
            }
            else
            {
                target.State = FighterState.Hitstun;
                target.StateFrames = move.Hitstun;
            }

            var stop = _hitStop.Hit(move.HitStop, _slowMotion, _networkSession);

            // 時間を遅くできたときは全員が止まるので、ここでも止めると止まる長さが倍になる。遅くできないとき (オンライン・スローを切った) だけ、二人をフレームで止める。
            if (stop.Outcome == HitStopOutcome.Refused)
            {
                var frames = Tuning.FramesOf(stop.Seconds);
                attacker.HitStopFrames = Math.Max(attacker.HitStopFrames, frames);
                target.HitStopFrames = Math.Max(target.HitStopFrames, frames);
            }

            events.Add(new BrawlEvent(BrawlEventKind.Hit, index, targetIndex, move.Id, damage, stop));
        }
    }
}
