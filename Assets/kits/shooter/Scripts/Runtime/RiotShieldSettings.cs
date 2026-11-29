using System;
using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    [Serializable]
    public sealed class RiotShieldSettings
    {
        [SerializeField, Tooltip("盾の武器にする。持っている間は前に盾を出して弾を止め、撃てなくなり、攻撃のボタンで盾で殴る")]
        private bool _enabled;

        [SerializeField, UnityEngine.Range(1f, RiotShieldSpec.MaxBlockArcDegrees), Tooltip("盾の正面を中心に、弾を止める向きの扇の全体の角度 (度)。外から撃たれた弾は止めずに持ち主へ通す")]
        private float _blockArcDegrees = RiotShieldSpec.DefaultBlockArcDegrees;

        [SerializeField, Min(0.01f), Tooltip("見た目が空のときに作る板の幅 (m)")]
        private float _width = RiotShieldSpec.DefaultWidth;

        [SerializeField, Min(0.01f), Tooltip("見た目が空のときに作る板の高さ (m)")]
        private float _height = RiotShieldSpec.DefaultHeight;

        [SerializeField, UnityEngine.Range(0.01f, 1f), Tooltip("盾を構えている間に移動の速さへ掛ける倍率。走って盾を下げている間は掛けない")]
        private float _moveSpeedMultiplier = RiotShieldSpec.DefaultMoveSpeedMultiplier;

        [SerializeField, Min(1), Tooltip("盾で殴る一撃のダメージ")]
        private int _bashDamage = RiotShieldSpec.DefaultBashDamage;

        [SerializeField, Min(0.01f), Tooltip("殴りの届く距離 (m)")]
        private float _bashReach = RiotShieldSpec.DefaultBashReach;

        [SerializeField, UnityEngine.Range(1f, MeleeSpec.MaxArcDegrees), Tooltip("殴りの前方の扇の全体の角度 (度)")]
        private float _bashArcDegrees = RiotShieldSpec.DefaultBashArcDegrees;

        [SerializeField, Min(0.01f), Tooltip("殴りの振りの秒数")]
        private float _bashSwingSeconds = RiotShieldSpec.DefaultBashSwingSeconds;

        [SerializeField, Min(0f), Tooltip("振り終えてから次に殴れるまでの秒数")]
        private float _bashCooldownSeconds = RiotShieldSpec.DefaultBashCooldownSeconds;

        [SerializeField, Min(0f), Tooltip("振り始めから当たりを判定するまでの秒数。振りの秒数以下")]
        private float _bashImpactSeconds = RiotShieldSpec.DefaultBashImpactSeconds;

        [SerializeField, Min(0f), Tooltip("殴るときに前へ踏み込む距離 (m)")]
        private float _bashLungeDistance = RiotShieldSpec.DefaultBashLungeDistance;

        [SerializeField, Tooltip("普段は脇に持ち、覗き込みのボタンを押している間だけ正面に構える (丸盾)。切ればいつも正面に構える")]
        private bool _guardsOnAim;

        [SerializeField, Tooltip("ガードしていない間の盾の横の位置 (m)。右が +")]
        private float _restRight = RiotShieldRestSpec.DefaultRight;

        [SerializeField, Tooltip("ガードしていない間の盾の前の位置 (m)")]
        private float _restForward = RiotShieldRestSpec.DefaultForward;

        [SerializeField, UnityEngine.Range(-RiotShieldRestSpec.MaxYawDegrees, RiotShieldRestSpec.MaxYawDegrees), Tooltip("ガードしていない間の盾の向き (度)。上から見て右回りが +")]
        private float _restYawDegrees = RiotShieldRestSpec.DefaultYawDegrees;

        [SerializeField, Min(0f), Tooltip("歩いたときに盾が左右に揺れる幅 (m)。当たり判定も一緒に動く")]
        private float _swayHorizontalMeters = RiotShieldSwaySpec.DefaultHorizontalMeters;

        [SerializeField, Min(0f), Tooltip("歩いたときに一歩ごとに盾が沈む幅 (m)")]
        private float _swayVerticalMeters = RiotShieldSwaySpec.DefaultVerticalMeters;

        [SerializeField, Min(0f), Tooltip("1 m 進むあいだに盾が左右に往復する回数。1 往復が 2 歩")]
        private float _swayCyclesPerMeter = RiotShieldSwaySpec.DefaultCyclesPerMeter;

        [SerializeField, Min(0.01f), Tooltip("揺れの幅が上の値のとおりになる水平の速さ (m/s)")]
        private float _swayReferenceSpeed = RiotShieldSwaySpec.DefaultReferenceSpeed;

        [SerializeField, Min(0.01f), Tooltip("基準の速さより速く走ったときに、揺れの幅を速さに比べて伸ばす上限の倍率")]
        private float _swayMaxScale = RiotShieldSwaySpec.DefaultMaxScale;

        [SerializeField, Min(0.01f), Tooltip("動き出し・止まり際に揺れの幅が追いつく鋭さ (1/秒)")]
        private float _swaySharpness = RiotShieldSwaySpec.DefaultSharpness;

        [SerializeField, Min(0f), Tooltip("歩いたときに盾が振れた側へ傾く角度 (度)")]
        private float _swayRollDegrees = RiotShieldSwaySpec.DefaultRollDegrees;

        [SerializeField, Min(0f), Tooltip("歩いたときに盾の正面が左右に振れる角度 (度)")]
        private float _swayYawDegrees = RiotShieldSwaySpec.DefaultYawDegrees;

        [SerializeField, Min(0f), Tooltip("歩いたときに一歩ごとに盾が前へ倒れる角度 (度)")]
        private float _swayPitchDegrees = RiotShieldSwaySpec.DefaultPitchDegrees;

        [SerializeField, UnityEngine.Range(0f, 1f), Tooltip("走って盾を下げている間に、腕を前へ振りきったところで構えの位置へ戻す割合。0 なら下げたまま")]
        private float _swaySprintLift = RiotShieldSwaySpec.DefaultSprintLift;

        [SerializeField, Tooltip("持っている間に出す盾の見た目と当たり判定。持ち主の原点 (体の中心) から見た位置で、前が +Z。、根にコライダーが要る。空なら幅と高さの板を作る")]
        private GameObject _prefab;

        public bool Enabled { get => _enabled; set => _enabled = value; }

        public float BlockArcDegrees { get => _blockArcDegrees; set => _blockArcDegrees = value; }

        public float Width { get => _width; set => _width = value; }

        public float Height { get => _height; set => _height = value; }

        public float MoveSpeedMultiplier { get => _moveSpeedMultiplier; set => _moveSpeedMultiplier = value; }

        public int BashDamage { get => _bashDamage; set => _bashDamage = value; }

        public float BashReach { get => _bashReach; set => _bashReach = value; }

        public float BashArcDegrees { get => _bashArcDegrees; set => _bashArcDegrees = value; }

        public float BashSwingSeconds { get => _bashSwingSeconds; set => _bashSwingSeconds = value; }

        public float BashCooldownSeconds { get => _bashCooldownSeconds; set => _bashCooldownSeconds = value; }

        public float BashImpactSeconds { get => _bashImpactSeconds; set => _bashImpactSeconds = value; }

        public float BashLungeDistance { get => _bashLungeDistance; set => _bashLungeDistance = value; }

        public bool GuardsOnAim { get => _guardsOnAim; set => _guardsOnAim = value; }

        public float RestRight { get => _restRight; set => _restRight = value; }

        public float RestForward { get => _restForward; set => _restForward = value; }

        public float RestYawDegrees { get => _restYawDegrees; set => _restYawDegrees = value; }

        public GameObject Prefab { get => _prefab; set => _prefab = value; }

        public AssetOverride<GameObject> PrefabOverride => new AssetOverride<GameObject>(_prefab);

        public RiotShieldSpec ToSpec()
        {
            if (!_enabled)
            {
                return null;
            }

            var bash = new MeleeSpec(
                _bashDamage, _bashReach, _bashArcDegrees, _bashSwingSeconds, _bashCooldownSeconds, _bashImpactSeconds, _bashLungeDistance);
            var rest = _guardsOnAim ? new RiotShieldRestSpec(_restRight, _restForward, _restYawDegrees) : null;
            var sway = new RiotShieldSwaySpec(
                _swayHorizontalMeters,
                _swayVerticalMeters,
                _swayCyclesPerMeter,
                _swayReferenceSpeed,
                _swayMaxScale,
                _swaySharpness,
                _swayRollDegrees,
                _swayYawDegrees,
                _swayPitchDegrees,
                _swaySprintLift);
            return new RiotShieldSpec(_blockArcDegrees, _width, _height, _moveSpeedMultiplier, bash, rest, sway);
        }

        // 見た目 (Prefab) は spec に無いので、入っているものを残す。
        public void Set(RiotShieldSpec spec)
        {
            _enabled = spec != null;
            if (spec == null)
            {
                return;
            }

            _blockArcDegrees = spec.BlockArcDegrees;
            _width = spec.Width;
            _height = spec.Height;
            _moveSpeedMultiplier = spec.MoveSpeedMultiplier;
            _bashDamage = spec.Bash.Damage;
            _bashReach = spec.Bash.Reach;
            _bashArcDegrees = spec.Bash.ArcDegrees;
            _bashSwingSeconds = spec.Bash.SwingSeconds;
            _bashCooldownSeconds = spec.Bash.CooldownSeconds;
            _bashImpactSeconds = spec.Bash.ImpactSeconds;
            _bashLungeDistance = spec.Bash.LungeDistance;
            _swayHorizontalMeters = spec.Sway.HorizontalMeters;
            _swayVerticalMeters = spec.Sway.VerticalMeters;
            _swayCyclesPerMeter = spec.Sway.CyclesPerMeter;
            _swayReferenceSpeed = spec.Sway.ReferenceSpeed;
            _swayMaxScale = spec.Sway.MaxScale;
            _swaySharpness = spec.Sway.Sharpness;
            _swayRollDegrees = spec.Sway.RollDegrees;
            _swayYawDegrees = spec.Sway.YawDegrees;
            _swayPitchDegrees = spec.Sway.PitchDegrees;
            _swaySprintLift = spec.Sway.SprintLift;
            _guardsOnAim = spec.Rest != null;
            if (spec.Rest != null)
            {
                _restRight = spec.Rest.Right;
                _restForward = spec.Rest.Forward;
                _restYawDegrees = spec.Rest.YawDegrees;
            }
        }
    }
}
