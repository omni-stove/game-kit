using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace Action3D.Core
{
    // ハブの扉からステージへ入り、星を集める遊びの進行。Unity に依存させないのは、EditMode のテストと dotnet のテストで同じ規則を機器無しで進めるため。
    // 出来事は [Action3D] のログ行とイベントで知らせ、画面に出す文は持たない。
    public sealed class Game
    {
        public const string DefaultSaveSlot = "action3d";

        // 落ちて体力を失ったときに、PlayerHurt とログで示す出どころ。
        public const string FallSourceId = "fall";

        // これより短い水平の向きは、はじく向きに使わない。敵の真上や真下から触れたときに向きが定まらないため。
        private const float _minAway = 1e-4f;

        private readonly ISaveStorage _storage;
        private readonly string _slot;
        private readonly Action<string> _log;
        private readonly FixedStep _clock;
        private readonly HashSet<string> _stars = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _bestCoins = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly HashSet<string> _coinsTaken = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<Enemy> _enemies = new List<Enemy>();
        private string _memorySave;
        private float _invulnerable;

        // ステージに入るたびに増やす。イベントの受け手が Restart を呼んだり、星や扉でステージが替わったりしたら、その刻みの残りを打ち切るのに使う。
        private int _generation;

        // storage が null なら、セーブはこの Game の中にだけ残す。log には [Action3D] の行が 1 行ずつ渡る。
        public Game(Content content, ISaveStorage storage = null, string saveSlot = DefaultSaveSlot, Action<string> log = null)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            _storage = storage;
            _slot = SpecLists.Id(saveSlot, nameof(saveSlot));
            _log = log;
            _clock = new FixedStep(content.Spec.StepsPerSecond, content.Spec.MaxStepsPerFrame);
            Enemies = new ReadOnlyCollection<Enemy>(_enemies);
            Player = new Player(content.Spec, content.World.Hub.Start);
            Begin();
        }

        // 扉から入ったときは door にその扉が、ハブへ戻ったときと始めは null が渡る。
        public event Action<StageSpec, DoorSpec> StageEntered;

        // 前にも取った星をまた取ったときは first が false。
        public event Action<StageSpec, PickupSpec, bool> StarTaken;

        public event Action<StageSpec, PickupSpec> CoinTaken;

        // 扉を置いたステージと開いた扉。
        public event Action<StageSpec, DoorSpec> DoorOpened;

        public event Action<Enemy> EnemyStomped;

        // 自機の 1 刻みで起きたこと (跳んだ・踏みつけを始めた・着いたなど)。何も起きなかった刻みでは来ない。
        // Player.Events は最後の刻みの分しか持たず、1 フレームで刻みを何度か進めると前の刻みの分を見落とすので、刻みごとに渡す。
        public event Action<PlayerEvent> PlayerMoved;

        // チェックポイントにまだ触れていなければ checkpoint は null で、ステージの始めに戻った。
        public event Action<StageSpec, Checkpoint> Fell;

        public event Action<int, string> PlayerHurt;

        // 残りの残機が渡る。0 なら続けて Ended が来る。
        public event Action<int> LifeLost;

        public event Action<Progress> Saved;

        public event Action<Outcome> Ended;

        public Content Content { get; }

        public Spec Spec => Content.Spec;

        public WorldSpec World => Content.World;

        // 今いるステージの定義。
        public StageSpec Current { get; private set; }

        // 今いるステージの当たり。ステージに入るたびに作り直す。
        public Stage Stage { get; private set; }

        public Player Player { get; }

        // 残機を失ったときと Restart で作り直すので、受け手はその後に付け直す。
        public Health Health { get; private set; }

        public int Lives { get; private set; }

        // 今のステージに入ってから取ったコインの数。
        public int Coins { get; private set; }

        public IReadOnlyList<Enemy> Enemies { get; }

        public Outcome Outcome { get; private set; }

        public double ElapsedSeconds { get; private set; }

        public int StarCount => _stars.Count;

        // 最後に読めたか書けたセーブ。まだ無ければ null。
        public Progress LastSave { get; private set; }

        public bool IsInvulnerable => _invulnerable > 0f;

        public float InvulnerableSeconds => _invulnerable;

        public bool IsStarTaken(string starId)
        {
            return starId != null && _stars.Contains(starId);
        }

        // 今のステージに入ってから取ったコインか。
        public bool IsCoinTaken(string coinId)
        {
            return coinId != null && _coinsTaken.Contains(coinId);
        }

        public bool IsOpen(DoorSpec door)
        {
            if (door == null)
            {
                throw new ArgumentNullException(nameof(door));
            }

            return door.IsOpenWith(_stars.Count);
        }

        // そのステージで星を取ったときに持っていたコインの最高数。
        public int BestCoins(string stageId)
        {
            return stageId != null && _bestCoins.TryGetValue(stageId, out var coins) ? coins : 0;
        }

        // 1 フレームぶんの入力と、そのフレームの秒で進める。動きは Spec の固定の刻みでだけ進め、押し始めは最初の刻みにだけ渡す。
        public void Step(InputFrame input, float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            if (Outcome != Outcome.None)
            {
                return;
            }

            var steps = _clock.Advance(deltaSeconds);
            if (steps == 0)
            {
                // 刻みが進まないフレームの押し始めは Player が次の刻みへ持ち越す。
                Player.Advance(input, Stage, 0);
                return;
            }

            for (var i = 0; i < steps && Outcome == Outcome.None; i++)
            {
                StepOnce(i == 0 ? input : input.HeldOnly());
            }
        }

        // 残機を戻し、セーブを読み直してハブから遊び直す。負けた後に続けるときに呼ぶ。
        public void Restart()
        {
            Begin();
        }

        private void Begin()
        {
            Outcome = Outcome.None;
            ElapsedSeconds = 0.0;
            Lives = Spec.Lives;
            Health = new Health(Spec.MaxHealth);
            _clock.Reset();
            _stars.Clear();
            _bestCoins.Clear();

            var progress = ReadSave();
            LastSave = progress;
            if (progress != null)
            {
                foreach (var star in progress.Stars)
                {
                    _stars.Add(star);
                }

                foreach (var pair in progress.BestCoins)
                {
                    _bestCoins[pair.Key] = pair.Value;
                }
            }

            Enter(World.Hub, null);
        }

        private void StepOnce(InputFrame input)
        {
            var generation = _generation;
            ElapsedSeconds += Spec.StepSeconds;
            _invulnerable = Math.Max(_invulnerable - Spec.StepSeconds, 0f);

            var before = Player.Feet;
            var events = Player.Advance(input, Stage, 1);
            if (events != PlayerEvent.None)
            {
                PlayerMoved?.Invoke(events);
                if (!Running(generation))
                {
                    return;
                }
            }

            if ((events & PlayerEvent.Respawned) != 0)
            {
                OnFell();
                if (!Running(generation))
                {
                    return;
                }
            }

            TakeCoins();
            if (!Running(generation))
            {
                return;
            }

            TakeStar();
            if (!Running(generation))
            {
                return;
            }

            EnterDoor();
            if (!Running(generation))
            {
                return;
            }

            foreach (var enemy in _enemies)
            {
                enemy.Step(Stage, Player.Feet, Spec);
            }

            foreach (var enemy in _enemies)
            {
                Touch(enemy, before);
                if (!Running(generation))
                {
                    return;
                }
            }
        }

        private bool Running(int generation)
        {
            return Outcome == Outcome.None && generation == _generation;
        }

        private void Enter(StageSpec stage, DoorSpec through)
        {
            _generation++;
            Current = stage;
            var closed = new List<Aabb3>();
            foreach (var door in stage.Doors)
            {
                if (!IsOpen(door))
                {
                    closed.Add(door.Area);
                }
            }

            Stage = stage.CreateStage(closed);
            Health.Heal(Health.Max);
            Coins = 0;
            _coinsTaken.Clear();
            _invulnerable = 0f;
            _enemies.Clear();
            foreach (var placed in stage.Enemies)
            {
                _enemies.Add(new Enemy(placed, Content.Enemies.Find(placed.Kind)));
            }

            Player.Restart(stage.Start);
            Write(Log.StageEntered(stage.Id, through?.Id));
            StageEntered?.Invoke(stage, through);
        }

        private void OnFell()
        {
            var generation = _generation;
            var checkpoint = Player.LastCheckpoint;
            Write(Log.Fell(Current.Id, checkpoint?.Id));
            Fell?.Invoke(Current, checkpoint);
            if (!Running(generation))
            {
                return;
            }

            // 落ちたのは敵に触れたのとは別なので、触れた後の無敵の間でも体力を失う。
            Hurt(Spec.FallDamage, FallSourceId, null, true);
        }

        private void TakeCoins()
        {
            var generation = _generation;
            var stage = Current;
            var body = Player.Box;
            foreach (var coin in stage.Coins)
            {
                if (_coinsTaken.Contains(coin.Id) || !body.Overlaps(coin.Area(Spec.PickupRadius)))
                {
                    continue;
                }

                _coinsTaken.Add(coin.Id);
                Coins++;
                if (Coins % Spec.CoinsPerHeal == 0)
                {
                    Health.Heal(1);
                }

                CoinTaken?.Invoke(stage, coin);
                if (!Running(generation))
                {
                    return;
                }
            }
        }

        private void TakeStar()
        {
            var stage = Current;
            var body = Player.Box;
            foreach (var star in stage.Stars)
            {
                if (body.Overlaps(star.Area(Spec.PickupRadius)))
                {
                    Take(stage, star);
                    return;
                }
            }
        }

        private void Take(StageSpec stage, PickupSpec star)
        {
            var generation = _generation;
            var before = _stars.Count;
            var first = _stars.Add(star.Id);
            if (Coins > BestCoins(stage.Id))
            {
                _bestCoins[stage.Id] = Coins;
            }

            Write(Log.StarTaken(stage.Id, star.Id, first, _stars.Count, World.TotalStars));
            StarTaken?.Invoke(stage, star, first);
            if (!Running(generation))
            {
                return;
            }

            foreach (var place in World.Stages)
            {
                foreach (var door in place.Doors)
                {
                    if (!door.IsOpenWith(before) && door.IsOpenWith(_stars.Count))
                    {
                        Write(Log.DoorOpened(place.Id, door.Id, door.To, door.StarsNeeded));
                        DoorOpened?.Invoke(place, door);
                        if (!Running(generation))
                        {
                            return;
                        }
                    }
                }
            }

            Save();
            if (!Running(generation))
            {
                return;
            }

            if (_stars.Count >= World.TotalStars)
            {
                End(Outcome.Won);
                return;
            }

            Enter(World.Hub, null);
        }

        private void EnterDoor()
        {
            var body = Player.Box;
            foreach (var door in Current.Doors)
            {
                if (IsOpen(door) && body.Overlaps(door.Area))
                {
                    Enter(World.Find(door.To), door);
                    return;
                }
            }
        }

        private void Touch(Enemy enemy, Vector3 before)
        {
            if (!enemy.Active || !Player.Box.Overlaps(enemy.Box))
            {
                return;
            }

            // 前の刻みで足元が敵の頭より上にあれば、上から踏んだ。敵は自機の当たりにならないので、踏んだ刻みでは体が敵にめり込んでいる。
            var fromAbove = before.Y >= enemy.Box.Max.Y - StageCollision.Skin;
            if (fromAbove && enemy.Kind.Stompable)
            {
                enemy.Defeat();
                Player.Bounce(Spec.StompBounceSpeed);
                Write(Log.EnemyStomped(Current.Id, enemy.Id, enemy.Kind.Id));
                EnemyStomped?.Invoke(enemy);
                return;
            }

            Hurt(enemy.Kind.Damage, enemy.Kind.Id, enemy.Box.Center, false);
        }

        private void Hurt(int damage, string sourceId, Vector3? from, bool ignoreInvulnerable)
        {
            if (damage <= 0 || Outcome != Outcome.None || (!ignoreInvulnerable && _invulnerable > 0f))
            {
                return;
            }

            var generation = _generation;
            Health.TakeDamage(damage);
            _invulnerable = Spec.InvulnerableSeconds;
            if (from.HasValue)
            {
                var offset = Player.Box.Center - from.Value;
                var away = new Vector3(offset.X, 0f, offset.Z);
                if (away.Length() < _minAway)
                {
                    away = -Player.FacingDirection;
                }

                Player.Knock(away, Spec.KnockbackSpeed, Spec.KnockbackVerticalSpeed, Spec.KnockbackSeconds);
            }

            Write(Log.Hurt(sourceId, damage, Health.Current));
            PlayerHurt?.Invoke(damage, sourceId);
            if (!Running(generation) || !Health.IsDead)
            {
                return;
            }

            LoseLife();
        }

        // 体力が尽きたら、今のステージで取ったコインを捨ててハブへ戻る。星は取った時点でハブへ戻るので、捨てる星は無い。
        private void LoseLife()
        {
            var generation = _generation;
            Lives--;
            Write(Log.LifeLost(Current.Id, Coins, Lives));
            LifeLost?.Invoke(Lives);
            if (!Running(generation))
            {
                return;
            }

            if (Lives <= 0)
            {
                End(Outcome.Lost);
                return;
            }

            Health = new Health(Spec.MaxHealth);
            Enter(World.Hub, null);
        }

        private void Save()
        {
            var progress = new Progress(_stars, _bestCoins);
            var text = ProgressJson.Write(progress);
            if (_storage == null)
            {
                _memorySave = text;
            }
            else
            {
                // 書けなくても遊びは止めない。取った星はこの Game の中には残る。
                try
                {
                    _storage.Write(_slot, text);
                }
                catch (IOException e)
                {
                    Write(Log.SaveFailed(e.Message));
                    return;
                }
                catch (UnauthorizedAccessException e)
                {
                    Write(Log.SaveFailed(e.Message));
                    return;
                }
            }

            LastSave = progress;
            Write(Log.Saved(progress.Stars.Count));
            Saved?.Invoke(progress);
        }

        private Progress ReadSave()
        {
            string text;
            if (_storage == null)
            {
                text = _memorySave;
            }
            else
            {
                try
                {
                    if (!_storage.TryRead(_slot, out text))
                    {
                        text = null;
                    }
                }
                catch (IOException e)
                {
                    Write(Log.SaveRejected("the save '" + _slot + "' could not be read: " + e.Message));
                    return null;
                }
                catch (UnauthorizedAccessException e)
                {
                    Write(Log.SaveRejected("the save '" + _slot + "' could not be read: " + e.Message));
                    return null;
                }
            }

            if (text == null)
            {
                return null;
            }

            try
            {
                return ProgressJson.Read(text, _slot, World);
            }
            catch (FormatException e)
            {
                Write(Log.SaveRejected(e.Message));
                return null;
            }
        }

        private void End(Outcome outcome)
        {
            Outcome = outcome;
            Write(Log.Ended(outcome, ElapsedSeconds));
            Ended?.Invoke(outcome);
        }

        private void Write(string line)
        {
            _log?.Invoke(line);
        }
    }
}
