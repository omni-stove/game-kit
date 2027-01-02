namespace GameKit.Core
{
    public readonly struct SoundPlay
    {
        public const int NoVoice = 0;

        public SoundPlay(SoundOutcome outcome, string key, string clipId, float volume, float pitch, int voice, int stoppedVoice)
        {
            Outcome = outcome;
            Key = key;
            ClipId = clipId;
            Volume = volume;
            Pitch = pitch;
            Voice = voice;
            StoppedVoice = stoppedVoice;
        }

        public SoundOutcome Outcome { get; }

        public string Key { get; }

        public string ClipId { get; }

        public float Volume { get; }

        public float Pitch { get; }

        public int Voice { get; }

        public int StoppedVoice { get; }

        public bool Played => Outcome == SoundOutcome.Played;

        public bool StoppedAnother => StoppedVoice != NoVoice;

        public static SoundPlay Refused(SoundOutcome outcome, string key)
        {
            return new SoundPlay(outcome, key, null, 0f, 1f, NoVoice, NoVoice);
        }
    }
}
