using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace Brawler.Core
{
    // 1 回の Step で 1 フレーム進める。区画の出入りと敵の考えを決めてから Brawl を進め、その結果から倒した・拾った・勝ち負けを決める。
    public sealed class Game
    {
        public const int PlayerTeam = 0;
        public const int EnemyTeam = 1;

        private readonly List<Enemy> _enemies = new List<Enemy>();
        private readonly List<Prop> _props = new List<Prop>();
        private readonly List<Pickup> _pickups = new List<Pickup>();
        private readonly List<BrawlEvent> _brawlEvents = new List<BrawlEvent>();
        private readonly List<HostileCandidate> _candidates = new List<HostileCandidate>();
        private readonly Dictionary<int, Enemy> _enemyByFighter = new Dictionary<int, Enemy>();
        private readonly ProximityGrid _neighbors;
        private readonly CrowdSeparation _separation;
        private InputFrame[] _inputs = Array.Empty<InputFrame>();
        private int _wave;

        public Game(Content content, string stageId, HitStop hitStop, SlowMotion slowMotion, bool networkSession)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            Stage = content.Stages.Find(stageId) ?? throw new ArgumentException("no stage has the id '" + stageId + "'", nameof(stageId));
            Brawl = new Brawl(content.Tuning, content.Moves, hitStop, slowMotion, networkSession);
            Player = Brawl.Add(PlayerTeam, Stage.PlayerX, Stage.PlayerZ, 1);
            Lives = content.Stages.Lives;
            Section = -1;
            MinX = Stage.Left;
            MaxX = Stage.Sections[0].Right;

            for (var i = 0; i < Stage.Sections.Count; i++)
            {
                foreach (var prop in Stage.Sections[i].Props)
                {
                    _props.Add(new Prop(prop, i));
                }
            }

            var enemies = content.Enemies;
            var tuning = content.Tuning;

            // 近くの敵を引く格子はステージの広さに合わせる。既定の広さのままだと、長いステージの先で全員が端のマスに詰まり、毎回全員と比べることになるため。
            var cell = enemies.SeparationRadius > 0f ? enemies.SeparationRadius : 1f;

            // 離す距離が極端に小さいとマス数が CrowdSpec の上限を超えて落ちるので、収まるまでマスを広げる。
            double width = Stage.Right - Stage.Left;
            double depth = tuning.LaneDepth;
            while ((width / cell + 3) * (depth / cell + 3) > CrowdSpec.MaxCells / 2)
            {
                cell *= 2f;
            }

            var crowd = new CrowdSpec(
                cellSize: cell,
                originX: Stage.Left,
                originZ: 0f,
                columns: (int)Math.Ceiling((Stage.Right - Stage.Left) / cell) + 1,
                rows: (int)Math.Ceiling(tuning.LaneDepth / cell) + 1,
                neighborCellSize: cell,
                separationRadius: enemies.SeparationRadius,
                separationStrength: enemies.SeparationStrength);
            _neighbors = new ProximityGrid(crowd);
            _separation = new CrowdSeparation(crowd);
        }

        public Content Content { get; }

        public StageSpec Stage { get; }

        public Brawl Brawl { get; }

        public int Player { get; }

        public Fighter PlayerFighter => Brawl.Fighters[Player];

        public IReadOnlyList<Enemy> Enemies => _enemies;

        public IReadOnlyList<Prop> Props => _props;

        public IReadOnlyList<Pickup> Pickups => _pickups;

        public int Section { get; private set; }

        public bool Locked { get; private set; }

        public float MinX { get; private set; }

        public float MaxX { get; private set; }

        public int Lives { get; private set; }

        public int Score { get; private set; }

        public Outcome Outcome { get; private set; }

        public bool IsOver => Outcome != Outcome.None;

        public void Step(InputFrame input, ICollection<GameEvent> events, ICollection<BrawlEvent> brawlEvents = null)
        {
            if (events == null)
            {
                throw new ArgumentNullException(nameof(events));
            }

            if (IsOver)
            {
                return;
            }

            Enter(events);
            AssignAttackRights();

            if (_inputs.Length != Brawl.Fighters.Count)
            {
                _inputs = new InputFrame[Brawl.Fighters.Count];
            }

            _inputs[Player] = input;
            Think();

            _brawlEvents.Clear();
            Brawl.Step(_inputs, _brawlEvents);
            if (brawlEvents != null)
            {
                foreach (var e in _brawlEvents)
                {
                    brawlEvents.Add(e);
                }
            }

            var player = PlayerFighter;
            player.X = Math.Min(Math.Max(player.X, MinX), MaxX);

            StrikeProps(events);
            Collect(events);
            Settle(events);
            if (!IsOver)
            {
                Advance(events);
            }

            foreach (var enemy in _enemies)
            {
                if (enemy.Cooldown > 0)
                {
                    enemy.Cooldown--;
                }
            }
        }

        private SectionSpec CurrentSection => Stage.Sections[Section];

        private string SectionId => Section < 0 ? string.Empty : CurrentSection.Id;

        private void Enter(ICollection<GameEvent> events)
        {
            var next = Section + 1;
            if (Locked || next >= Stage.Sections.Count || PlayerFighter.X < Stage.SectionLeft(next))
            {
                return;
            }

            Section = next;
            Locked = true;
            MinX = Stage.SectionLeft(next);
            MaxX = CurrentSection.Right;
            _wave = 0;
            events.Add(new GameEvent(GameEventKind.SectionLocked, SectionId, score: Score));
            if (CurrentSection.Waves.Count == 0)
            {
                Clear(events);
            }
            else
            {
                Spawn(CurrentSection.Waves[0]);
            }
        }

        private void Spawn(WaveSpec wave)
        {
            var player = PlayerFighter;
            foreach (var spawn in wave.Enemies)
            {
                var spec = Content.Enemies.Find(spawn.Enemy);
                var facing = spawn.X > player.X ? -1 : 1;
                var fighter = Brawl.Add(EnemyTeam, spawn.X, spawn.Z, facing, spec.Health, Content.Moves.Find(spec.Attack), spec.SpeedScale, spec.Grabbable);
                var enemy = new Enemy(_enemies.Count, spec, fighter, Section, _wave, spawn.Boss);
                _enemies.Add(enemy);
                _enemyByFighter.Add(fighter, enemy);
            }
        }

        // 倒れた・つかまれた敵は権利を返す。返さないと、その敵が起き上がるまで誰も攻めず、自機が一息つけてしまうため。
        private void AssignAttackRights()
        {
            var holders = 0;
            foreach (var enemy in _enemies)
            {
                if (enemy.HasAttackRight && !CanKeepRight(Brawl.Fighters[enemy.Fighter]))
                {
                    enemy.HasAttackRight = false;
                }

                if (enemy.HasAttackRight)
                {
                    holders++;
                }
            }

            var player = PlayerFighter;
            var playerPosition = new Vector3(player.X, 0f, player.Z);
            var playerSide = new Side(PlayerTeam);
            while (holders < Content.Enemies.Attackers)
            {
                _candidates.Clear();
                foreach (var enemy in _enemies)
                {
                    var fighter = Brawl.Fighters[enemy.Fighter];
                    var eligible = !enemy.HasAttackRight && CanAct(fighter);
                    _candidates.Add(new HostileCandidate(new Side(EnemyTeam), new Vector3(fighter.X, 0f, fighter.Z), eligible));
                }

                var nearest = HostileSelector.Nearest(playerSide, playerPosition, _candidates);
                if (nearest < 0)
                {
                    break;
                }

                _enemies[nearest].HasAttackRight = true;
                holders++;
            }

            // 権利を持つ者が同じ側に寄ると、片側からしか攻めず囲めないので、空いている側へ回らせる。毎フレーム決め直しても行き来しないよう、若い番号の者から今いる側を取る。
            var left = false;
            var right = false;
            foreach (var enemy in _enemies)
            {
                if (!enemy.HasAttackRight)
                {
                    continue;
                }

                var side = SideOf(enemy);
                if ((side < 0 ? left : right) && !(side < 0 ? right : left))
                {
                    side = -side;
                }

                enemy.Side = side;
                if (side < 0)
                {
                    left = true;
                }
                else
                {
                    right = true;
                }
            }
        }

        private void Think()
        {
            _neighbors.Clear();
            foreach (var enemy in _enemies)
            {
                var fighter = Brawl.Fighters[enemy.Fighter];
                if (!fighter.IsDefeated)
                {
                    _neighbors.Add(enemy.Fighter, new Vector3(fighter.X, 0f, fighter.Z));
                }
            }

            var tuning = Content.Tuning;
            var player = PlayerFighter;
            foreach (var enemy in _enemies)
            {
                var fighter = Brawl.Fighters[enemy.Fighter];
                _inputs[enemy.Fighter] = InputFrame.None;

                // 止まっている間は Brawl が入力を読まないので、ここで技を出したことにすると間を空けるだけで技が出ない。
                if (!CanAct(fighter) || fighter.HitStopFrames > 0)
                {
                    continue;
                }

                if (!enemy.HasAttackRight)
                {
                    enemy.Side = SideOf(enemy);
                }

                var toward = player.X < fighter.X ? -1 : 1;
                fighter.Facing = toward;
                var move = fighter.Attack ?? Content.Moves.Light;
                if (enemy.HasAttackRight && enemy.Cooldown == 0 && InReach(fighter, move, player))
                {
                    _inputs[enemy.Fighter] = new InputFrame(0f, 0f, attack: true);
                    enemy.Cooldown = enemy.Spec.AttackInterval;
                    continue;
                }

                float goalX;
                var goalZ = fighter.Z;
                var moveX = 0f;
                var moveZ = 0f;
                if (enemy.HasAttackRight)
                {
                    goalX = player.X + (enemy.Side * move.BoxX);
                    goalZ = player.Z;

                    // 反対の側へ回るときは、自機と同じ奥行きのまま横切ると自機の体を通り抜けるので、当たる奥行きの外へ出てから横切る。
                    // 道が狭くて外へ出られないときは、止まったまま回れなくならないよう、そのまま横切る。
                    if (enemy.Side != SideOf(enemy))
                    {
                        var pass = tuning.HitDepth + tuning.BodyWidth;
                        goalZ = tuning.ClampToLane(player.Z + pass <= tuning.LaneDepth ? player.Z + pass : player.Z - pass);
                        var canPass = !tuning.WithinHitDepth(goalZ, player.Z);
                        if (canPass && tuning.WithinHitDepth(fighter.Z, player.Z) && Math.Abs(fighter.X - player.X) <= tuning.BodyWidth)
                        {
                            goalX = fighter.X;
                        }
                    }
                }
                else
                {
                    goalX = player.X + (enemy.Side * Content.Enemies.WaitDistance);
                }

                var stepX = tuning.WalkSpeed * fighter.SpeedScale * tuning.StepSeconds;
                var stepZ = tuning.DepthSpeed * fighter.SpeedScale * tuning.StepSeconds;
                if (Math.Abs(goalX - fighter.X) > stepX)
                {
                    moveX = goalX > fighter.X ? 1f : -1f;
                }

                if (Math.Abs(goalZ - fighter.Z) > stepZ)
                {
                    moveZ = goalZ > fighter.Z ? 1f : -1f;
                }

                var push = _separation.Push(_neighbors, enemy.Fighter, new Vector3(fighter.X, 0f, fighter.Z));
                _inputs[enemy.Fighter] = new InputFrame(moveX + push.X, moveZ + push.Y);
            }
        }

        private bool InReach(Fighter fighter, MoveSpec move, Fighter player)
        {
            var tuning = Content.Tuning;
            if (player.IsInvincible || !tuning.WithinHitDepth(fighter.Z, player.Z))
            {
                return false;
            }

            var boxCenter = fighter.X + (fighter.Facing * move.BoxX);
            return Math.Abs(boxCenter - player.X) < (move.BoxWidth / 2f) + (tuning.BodyWidth / 2f);
        }

        private int SideOf(Enemy enemy)
        {
            var x = Brawl.Fighters[enemy.Fighter].X;
            var player = PlayerFighter.X;
            if (x != player)
            {
                return x < player ? -1 : 1;
            }

            // 自機と同じ位置にいると側が決まらないので、番号の偶奇で左右に分け、重なった敵が同じ側へ寄らないようにする。
            return enemy.Number % 2 == 0 ? -1 : 1;
        }

        private void StrikeProps(ICollection<GameEvent> events)
        {
            var player = PlayerFighter;
            var tuning = Content.Tuning;
            var active = player.State == FighterState.Attacking && !player.Move.Grab && player.Move.IsActiveAt(player.MoveFrame);
            var box = active ? Box.OfMove(player, player.Move) : default;
            foreach (var prop in _props)
            {
                if (prop.IsBroken)
                {
                    continue;
                }

                if (!active)
                {
                    prop.StruckBy = null;
                    continue;
                }

                if (prop.StruckBy == player.Move || !tuning.WithinHitDepth(player.Z, prop.Spec.Z))
                {
                    continue;
                }

                var body = new Box(prop.Spec.X - (tuning.BodyWidth / 2f), prop.Spec.X + (tuning.BodyWidth / 2f), 0f, tuning.BodyHeight);
                if (!box.Overlaps(body))
                {
                    continue;
                }

                prop.StruckBy = player.Move;
                prop.Health -= Math.Min(player.Move.Damage, prop.Health);
                if (!prop.IsBroken)
                {
                    continue;
                }

                events.Add(new GameEvent(GameEventKind.PropBroken, Stage.Sections[prop.Section].Id, prop.Spec.Drop, score: Score));
                if (prop.Spec.Drops)
                {
                    _pickups.Add(new Pickup(Content.Stages.Item(prop.Spec.Drop), prop.Spec.X, prop.Spec.Z));
                }
            }
        }

        // 倒れている間やつかまれている間に拾うと、殴られながら体力が戻ってしまうので、自分で動ける間だけ拾う。
        private void Collect(ICollection<GameEvent> events)
        {
            var player = PlayerFighter;
            if (!CanAct(player) || player.IsAirborne)
            {
                return;
            }

            var tuning = Content.Tuning;
            foreach (var pickup in _pickups)
            {
                if (pickup.Taken || Math.Abs(pickup.X - player.X) > tuning.BodyWidth / 2f || !tuning.WithinHitDepth(pickup.Z, player.Z))
                {
                    continue;
                }

                pickup.Taken = true;
                var healed = Math.Min(pickup.Item.Heal, player.MaxHealth - player.Health);
                player.Health += healed;
                Score += pickup.Item.Score;
                events.Add(new GameEvent(GameEventKind.PickedUp, SectionId, pickup.Item.Id, amount: healed, score: Score));
            }
        }

        private void Settle(ICollection<GameEvent> events)
        {
            foreach (var e in _brawlEvents)
            {
                if (IsOver)
                {
                    return;
                }

                if (e.Kind != BrawlEventKind.Down && e.Kind != BrawlEventKind.Defeated)
                {
                    continue;
                }

                if (e.Target == Player)
                {
                    if (e.Kind == BrawlEventKind.Defeated)
                    {
                        LoseLife(events);
                    }

                    continue;
                }

                if (!_enemyByFighter.TryGetValue(e.Target, out var enemy))
                {
                    continue;
                }

                var section = Stage.Sections[enemy.Section].Id;
                if (e.Kind == BrawlEventKind.Down)
                {
                    events.Add(new GameEvent(GameEventKind.KnockedDown, section, enemy.Spec.Id, enemy.Number, score: Score));
                    continue;
                }

                enemy.HasAttackRight = false;
                Score += enemy.Spec.Score;
                events.Add(new GameEvent(GameEventKind.Defeated, section, enemy.Spec.Id, enemy.Number, enemy.Spec.Score, Score));
                if (enemy.Boss && AllBossesDefeated())
                {
                    Outcome = Outcome.Won;
                    events.Add(new GameEvent(GameEventKind.Won, section, score: Score));
                }
            }
        }

        private void LoseLife(ICollection<GameEvent> events)
        {
            if (Lives == 0)
            {
                Outcome = Outcome.Lost;
                events.Add(new GameEvent(GameEventKind.Lost, SectionId, score: Score));
                return;
            }

            Lives--;
            var player = PlayerFighter;
            Brawl.Revive(Player, Math.Min(Math.Max(player.X, MinX), MaxX), player.Z);
            events.Add(new GameEvent(GameEventKind.LifeLost, SectionId, amount: Lives, score: Score));
        }

        // ボスを何体置いても、後の波のボスも含めて全部倒すまで勝ちにしない。1 体目で勝つと、残りのボスを置いた意味が無くなるため。
        private bool AllBossesDefeated()
        {
            if (Section != Stage.Sections.Count - 1 || LaterWavesHaveBoss())
            {
                return false;
            }

            foreach (var enemy in _enemies)
            {
                if (enemy.Boss && !Brawl.Fighters[enemy.Fighter].IsDefeated)
                {
                    return false;
                }
            }

            return true;
        }

        private bool LaterWavesHaveBoss()
        {
            for (var w = _wave + 1; w < CurrentSection.Waves.Count; w++)
            {
                foreach (var spawn in CurrentSection.Waves[w].Enemies)
                {
                    if (spawn.Boss)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void Advance(ICollection<GameEvent> events)
        {
            if (!Locked)
            {
                return;
            }

            foreach (var enemy in _enemies)
            {
                if (enemy.Section == Section && enemy.Wave == _wave && !Brawl.Fighters[enemy.Fighter].IsDefeated)
                {
                    return;
                }
            }

            _wave++;
            if (_wave < CurrentSection.Waves.Count)
            {
                Spawn(CurrentSection.Waves[_wave]);
                return;
            }

            Clear(events);
        }

        private void Clear(ICollection<GameEvent> events)
        {
            Locked = false;
            MaxX = Stage.Right;
            events.Add(new GameEvent(GameEventKind.SectionCleared, SectionId, score: Score));
        }

        private static bool CanAct(Fighter fighter)
        {
            return fighter.State == FighterState.Idle || fighter.State == FighterState.Walking || fighter.State == FighterState.Running;
        }

        private static bool CanKeepRight(Fighter fighter)
        {
            switch (fighter.State)
            {
                case FighterState.Held:
                case FighterState.Launched:
                case FighterState.Down:
                case FighterState.GettingUp:
                case FighterState.Defeated:
                    return false;
                default:
                    return true;
            }
        }
    }
}
