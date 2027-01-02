namespace GameKit.Core
{
    public sealed class FeedbackEntry
    {
        // 引数名は FeedbackJson の項目名にそろえ、断った値の項目を ParamName から示せるようにする。
        public FeedbackEntry(string key, string hitStop = null, RumblePulse? rumble = null, string screenEffect = null, string sound = null)
        {
            Key = SpecLists.Id(key, nameof(key));
            HitStop = hitStop == null ? null : SpecLists.Id(hitStop, nameof(hitStop));
            Rumble = rumble;
            ScreenEffect = screenEffect == null ? null : SpecLists.Id(screenEffect, nameof(screenEffect));
            Sound = sound == null ? null : SpecLists.Id(sound, nameof(sound));
        }

        public string Key { get; }

        // HitStopSpec の強さの Id。null なら止めない。
        public string HitStop { get; }

        // null なら揺らさない。
        public RumblePulse? Rumble { get; }

        // ScreenEffectSpec の pulse の Id。null なら画面効果を出さない。
        public string ScreenEffect { get; }

        // SoundSpec のキー。null なら鳴らさない。
        public string Sound { get; }

        public bool HasHitStop => HitStop != null;

        public bool HasRumble => Rumble.HasValue;

        public bool HasScreenEffect => ScreenEffect != null;

        public bool HasSound => Sound != null;
    }
}
