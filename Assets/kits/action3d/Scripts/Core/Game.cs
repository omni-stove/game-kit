using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
        private readonly HashSet<string> _stars = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _bestCoins = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly HashSet<string> _coinsTaken = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<Enemy> _enemies = new List<Enemy>();

        // 読めなかったセーブの上に書かないのは、読めないのが置き場の一時の失敗でも中身の誤りでも、書き潰すと元のセーブを取り戻せなくなるため。
        private bool _saveUnreadable;

        // ステージに入るたびに増やす。イベントの受け手が Restart を呼んだり、星や扉でステージが替わったりしたら、その刻みの残りを打ち切るのに使う。
        private int _generation;

        // storage が null なら、セーブはこの Game の中にだけ残す。log には [Action3D] の行が 1 行ずつ渡る。
        public Game(Content content, ISaveStorage storage = null, string saveSlot = DefaultSaveSlot, Action<string> log = null)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            _storage = storage;
            _slot = SpecLists.Id(saveSlot, nameof(saveSlot));
            _log = log;
            Enemies = new ReadOnlyCollection<Enemy>(_enemies);
            Player = new Player(content.Spec, content.World.Hub.Start);
            Invulnerability = new HitInvulnerability(content.Spec.BlinkSeconds);
            Load();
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

        public StageSpec Current { get; private set; }

        // 今いるステージの当たり。ステージに入るたびに作り直す。
        public Stage Stage { get; private set; }

        public Player Player { get; }

        // 残機を失ったときと Restart で作り直すので、受け手はその後に付け直す。
        public Health Health { get; private set; }

        public int Lives { get; private set; }

        public int Coins { get; private set; }

        public IReadOnlyList<Enemy> Enemies { get; }

        public Outcome Outcome { get; private set; }

        public double ElapsedSeconds { get; private set; }

        public int StarCount => _stars.Count;

        public Progress LastSave { get; private set; }

        // 体力を失った後の無敵の残りと、その間の点滅の位相。
        public HitInvulnerability Invulnerability { get; }

        public bool IsInvulnerable => Invulnerability.IsActive;

        public float InvulnerableSeconds => Invulnerability.RemainingSeconds;

        public bool IsStarTaken(string starId)
        {
            return starId != null && _stars.Contains(starId);
        }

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

        public int BestCoins(string stageId)
        {
            return stageId != null && _bestCoins.TryGetValue(stageId, out var coins) ? coins : 0;
        }

        // Spec の固定の刻みを 1 つ進める。描画のフレームを刻みの数に直すのと、刻みが進まなかったフレームの押し始めを預けるのは呼び手が core の FixedStep と ButtonLatch で受け持つ。
        public void Step(InputFrame input)
        {
            if (Outcome != Outcome.None)
            {
                return;
            }

            StepOnce(input);
        }

        // 残機を戻してハブから遊び直す。負けた後に続けるときに呼ぶ。
        // セーブを読み直さないのは、置き場に書けなかった星や、読めなかったセーブの上で取った星はこの Game の中にしか無く、読み直すと消えるため。
        public void Restart()
        {
            Begin();
        }

        private void Load()
        {
            var progress = ReadSave(out _saveUnreadable);
            LastSave = progress;
            if (progress == null)
            {
                return;
            }

            foreach (var star in progress.Stars)
            {
                _stars.Add(star);
            }

            foreach (var pair in progress.BestCoins)
            {
                _bestCoins[pair.Key] = pair.Value;
            }
        }

        private void Begin()
        {
            Outcome = Outcome.None;
            ElapsedSeconds = 0.0;
            Lives = Spec.Lives;
            Health = new Health(Spec.MaxHealth);
            Enter(World.Hub, null);
        }

        private void StepOnce(InputFrame input)
        {
            var generation = _generation;
            ElapsedSeconds += Spec.StepSeconds;
            Invulnerability.Tick(Spec.StepSeconds);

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
            Invulnerability.Clear();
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
            if (damage <= 0 || Outcome != Outcome.None || (!ignoreInvulnerable && Invulnerability.IsActive))
            {
                return;
            }

            var generation = _generation;
            Health.TakeDamage(damage);
            Invulnerability.Start(Spec.InvulnerableSeconds);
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
            if (_saveUnreadable)
            {
                Write(Log.SaveNotWritten(_slot, _stars.Count));
                return;
            }

            var progress = new Progress(_stars, _bestCoins);
            if (_storage != null && !SaveText.Write(_storage, _slot, ProgressJson.Write(progress), reason => Write(Log.SaveFailed(reason))))
            {
                return;
            }

            LastSave = progress;
            Write(Log.Saved(progress.Stars.Count));
            Saved?.Invoke(progress);
        }

        // 置き場に何も無いときと読めなかったときはどちらも null を返すので、読めなかったことは unreadable で分ける。
        private Progress ReadSave(out bool unreadable)
        {
            unreadable = false;
            if (_storage == null)
            {
                return null;
            }

            var failed = false;
            var progress = SaveText.Read(
                _storage,
                _slot,
                text => ProgressJson.Read(text, _slot, World, reason => Write(Log.SaveLeftOut(reason))),
                reason =>
                {
                    failed = true;
                    Write(Log.SaveRejected(reason));
                });
            unreadable = failed;
            return progress;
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
