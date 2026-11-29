using System;
using Shooter.Core;

namespace Shooter.NetV2
{
    // 当たりとダメージはサーバー (ServerMelee) が決めるので、ここは押した瞬間に振る見た目を出すかだけを決める。
    // サーバーの答えを待つと往復ぶん遅れて振るので、サーバーと同じ MeleeSwing で振れるかと待ち時間を手元で数える。
    // 当てたかどうかはサーバーの HitConfirmMessage で出す。
    public sealed class ClientMelee
    {
        private readonly MeleeSwing _swing;
        private readonly MeleeCombo _combo = new MeleeCombo();
        private bool _held;

        public ClientMelee(MeleeSpec spec)
        {
            _swing = new MeleeSwing(spec ?? throw new ArgumentNullException(nameof(spec)));
        }

        // 振る見た目を始めるとき。値は振りの長さ (SwingSeconds) と当たりの瞬間 (ImpactSeconds) に見た目を合わせるため
        public event Action<MeleeSpec> SwingStarted;

        // 振っている途中で倒れた・ダウンしたなどで振りをやめたとき。見た目を途中で止めるため
        public event Action SwingCancelled;

        public MeleeSpec Spec
        {
            get => _swing.Spec;
            set => _swing.Spec = value ?? throw new ArgumentNullException(nameof(value));
        }

        // 持っている近接武器。溜められない近接武器はサーバーが押した瞬間にコンボの次の段で振るので (ServerMelee.PressWeapon)、手元も同じ段で振る。
        // 溜められる近接武器は離した長さでサーバーが振りを決めるので、手元は今までどおり Spec で振る見た目だけを出す
        public MeleeWeaponSpec Weapon { get; set; }

        // 持っている盾の武器の殴り (WeaponSpec.ShieldBash)。サーバーは盾の武器を持つ人の振りをこの値で振るので (ServerMelee.PressShield)、手元も同じ値で振る
        public MeleeSpec ShieldBash { get; set; }

        public bool IsSwinging => _swing.IsSwinging;

        public float Elapsed => _swing.Elapsed;

        public float CooldownRemaining => _swing.CooldownRemaining;

        // ルールの Melee は銃で殴る振りだけに効き、近接武器 (WeaponSpec.IsMelee) と盾の武器 (WeaponSpec.IsShield) は Off でも振れる。
        // サーバーの ServerMelee.Check と CheckWeapon の分け方と揃えないと、サーバーが振るのに手元で振りが出ない
        public static bool IsAllowed(Melee rule, WeaponSpec held)
        {
            return rule == Melee.On || (held != null && (held.IsMelee || held.IsShield));
        }

        // 手元で踏み込みを予測する振り (ClientMatch.QueueLunge)。振り始めた振り (SwingStarted の値) はサーバーが振るのと同じ振りなので、そのまま使う。
        // 溜められる近接武器は離した長さでサーバーが振りを決めるので null を返し、サーバーの状態 (OwnerSnapshot.Lunge) を待たせる
        public static MeleeSpec LungeSpec(MeleeSpec started, WeaponSpec held)
        {
            return held != null && held.IsMelee && held.Melee.CanCharge ? null : started;
        }

        // 毎フレーム、近接のボタン (InputButtons.Melee と同じ入力) を押しているかと、今振れる状態か
        // (IsAllowed・生きていてダウンしていない・乗り物に乗っていない・はしごにいない) を渡す。
        // サーバーと同じく押し始めた瞬間だけ振り、押し続けても振り直さない。振り始めたら true
        public bool Update(bool held, bool canSwing, float deltaSeconds)
        {
            return Update(held, canSwing, canSwing, deltaSeconds);
        }

        // 振り始めてよいか (canStart) と、振っている途中で続けてよいか (canContinue) を分ける。
        // サーバーは持ち替えでは振りを止めず、倒れたときなどだけ止めるので、持ち替えで手元の振りを消さないため
        public bool Update(bool held, bool canStart, bool canContinue, float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be a non-negative finite number");
            }

            var pressed = held && !_held;
            _held = held;
            if (_swing.IsSwinging && !canContinue)
            {
                _swing.Cancel();
                SwingCancelled?.Invoke();
            }

            _combo.Advance(deltaSeconds, _swing.IsSwinging);
            _swing.Tick(deltaSeconds);
            if (!pressed || !canStart || !_swing.CanStart)
            {
                return false;
            }

            var weapon = Weapon;
            var normal = _swing.Spec;
            if (weapon != null && !weapon.CanCharge)
            {
                _swing.Spec = _combo.Take(weapon);
            }
            else if (weapon == null && ShieldBash != null)
            {
                _swing.Spec = ShieldBash;
                _combo.Reset();
            }

            _swing.TryStart();
            _swing.Spec = normal;
            SwingStarted?.Invoke(_swing.CurrentSpec);
            return true;
        }

        // 出現し直したとき・試合やマップが替わったときに呼ぶ。サーバーも同じときに振りと待ち時間を捨てる。
        // 押しているかは捨てない。サーバーも捨てないので、押したまま出現すれば離して押し直すまでどちらも振らない
        public void Reset()
        {
            var wasSwinging = _swing.IsSwinging;
            _swing.Reset();
            _combo.Reset();
            if (wasSwinging)
            {
                SwingCancelled?.Invoke();
            }
        }
    }
}
