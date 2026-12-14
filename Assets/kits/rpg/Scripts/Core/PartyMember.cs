using System;
using GameKit.Core;

namespace Rpg.Core
{
    // 所持品との出し入れは Game が受け持つ。ここでは付けている装備と、それで変わるステータスだけを持つ。
    public sealed class PartyMember
    {
        private readonly Content _content;

        internal PartyMember(Content content, MemberSpec spec, long experience)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Stats = new StatSheet(content.Stats);
            Progress = new LevelProgress(content.LevelCurve, experience);
            Gear = new GearSlots(content.GearSpec, Stats);
            ApplyBaseStats();
            Hp = MaxHp;
            Mp = MaxMp;

            Progress.LevelChanged += (_, __) => ApplyBaseStats();
            Gear.Changed += ClampPoints;
        }

        public event Action Changed;

        public string Id => Spec.Id;

        public MemberSpec Spec { get; }

        public StatSheet Stats { get; }

        public LevelProgress Progress { get; }

        public GearSlots Gear { get; }

        public int Level => Progress.Level;

        public long Experience => Progress.Experience;

        public int Hp { get; private set; }

        public int Mp { get; private set; }

        // HP の上限が 0 の仲間は加えた時点で倒れてしまうので、敵の Battler と同じく 1 を下限にする。
        public int MaxHp => Math.Max(1, Points(_content.Rules.HpStatId));

        public int MaxMp => Points(_content.Rules.MpStatId);

        public bool IsDown => Hp == 0;

        public static PartyMember Join(Content content, MemberSpec spec)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            var member = new PartyMember(content, spec, content.LevelCurve.TotalExperienceFor(spec.Level));
            var refused = member.Gear.Restore(spec.Equipment);
            if (refused.Count > 0)
            {
                throw new ArgumentException("the member '" + spec.Id + "' cannot wear " + refused[0], nameof(spec));
            }

            member.Hp = member.MaxHp;
            member.Mp = member.MaxMp;
            return member;
        }

        // 版が変わって上限が下がった内容で古い保存を読んでも止めないよう、断らずに上限へ詰める。
        internal void RestorePoints(int hp, int mp)
        {
            Hp = Math.Max(0, Math.Min(MaxHp, hp));
            Mp = Math.Max(0, Math.Min(MaxMp, mp));
        }

        public int AddExperience(long amount)
        {
            var gained = Progress.AddExperience(amount);
            Changed?.Invoke();
            return gained;
        }

        public void SetHp(int value)
        {
            var next = Math.Max(0, Math.Min(MaxHp, value));
            if (next == Hp)
            {
                return;
            }

            Hp = next;
            Changed?.Invoke();
        }

        public void SetMp(int value)
        {
            var next = Math.Max(0, Math.Min(MaxMp, value));
            if (next == Mp)
            {
                return;
            }

            Mp = next;
            Changed?.Invoke();
        }

        // 基礎の値は Lv 1 の値にレベル曲線の伸びを足したもの。レベルが上がるたびに作り直し、伸びを重ねて足さないようにする。
        private void ApplyBaseStats()
        {
            foreach (var stat in Stats.Spec.Stats)
            {
                var start = Spec.FindStat(stat.Id)?.Value ?? stat.BaseValue;
                Stats.SetBaseValue(stat.Id, start + Progress.Curve.GrowthBetween(stat.Id, 1, Progress.Level));
            }

            ClampPoints();
        }

        // 上限が下がったときだけ詰め、上がったときに回復はしない。回復するかはゲームが決めるため。
        private void ClampPoints()
        {
            Hp = Math.Min(Hp, MaxHp);
            Mp = Math.Min(Mp, MaxMp);
            Changed?.Invoke();
        }

        private int Points(string statId)
        {
            var value = Stats.Value(statId);
            return value <= 0f ? 0 : value >= int.MaxValue ? int.MaxValue : (int)Math.Floor(value);
        }
    }
}
