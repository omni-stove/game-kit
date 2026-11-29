using System;
using GameKit.Core;

namespace GameKit.Samples.Minimal
{
    // 課題の数は PlayerProfile にだけ持つ (ChallengeTracker の決まり) ので、サンプルの出来事をプロフィールの数に写す。
    // 的を壊すと Kills、1 回を遊び終えると MatchesPlayed、勝つと MatchesWon が増える。どの数をどの課題が見るかは challenges.json が決める。
    public sealed class MinimalChallenges
    {
        public const string ProfileSlot = "minimal-profile";
        public const string ChallengesSlot = "minimal-challenges";

        private readonly ISaveStorage _storage;
        private readonly Action<string> _warn;

        public MinimalChallenges(ChallengeSpec spec, ProgressionSpec progression, ISaveStorage storage, Action<string> warn = null)
        {
            Tracker = new ChallengeTracker(
                spec ?? throw new ArgumentNullException(nameof(spec)),
                new ProgressionLedger(progression ?? throw new ArgumentNullException(nameof(progression))));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _warn = warn;
        }

        public ChallengeTracker Tracker { get; }

        public PlayerProfile Profile { get; private set; } = PlayerProfile.Empty;

        public ChallengeState State { get; private set; } = ChallengeState.Empty;

        // 壊れた保存で遊べなくならないよう、読めなければ警告して空から数える。次に保存したときに上書きする。
        public void Load()
        {
            Profile = Read(ProfileSlot, PlayerProfile.FromJson, PlayerProfile.Empty);
            State = Read(ChallengesSlot, ChallengeState.FromJson, ChallengeState.Empty);
        }

        public ChallengeUpdate RecordBreak(DateTime utcNow)
        {
            return Record(utcNow, profile => Tracker.Ledger.RecordKill(profile, false).Profile);
        }

        public ChallengeUpdate RecordRound(MinimalOutcome outcome, DateTime utcNow)
        {
            if (outcome == MinimalOutcome.None)
            {
                throw new ArgumentException("a round that has not ended has no result", nameof(outcome));
            }

            var result = new MatchResult(outcome == MinimalOutcome.Won ? MatchOutcome.Won : MatchOutcome.Lost, 0, 0, 0);
            return Record(utcNow, profile => Tracker.Ledger.RecordMatch(profile, result).Profile);
        }

        // HUD に出す今日の課題。日ごとの課題が無ければ null。
        public ChallengeProgress Today(DateTime utcNow)
        {
            foreach (var progress in Tracker.Progress(State, Profile, utcNow))
            {
                if (progress.Definition.Cadence == ChallengeCadence.Daily)
                {
                    return progress;
                }
            }

            return null;
        }

        public void Save()
        {
            _storage.Write(ProfileSlot, Profile.ToJson());
            _storage.Write(ChallengesSlot, State.ToJson());
        }

        // 数を足す前に期間を改めるのは、その日最初の出来事を、数え始め (前の数) に含めてしまわないようにするため。
        private ChallengeUpdate Record(DateTime utcNow, Func<PlayerProfile, PlayerProfile> change)
        {
            var refreshed = Tracker.Refresh(State, Profile, utcNow);
            var update = Tracker.Record(refreshed, change(Profile), utcNow);
            Profile = update.Profile;
            State = update.State;
            return update;
        }

        private T Read<T>(string slot, Func<string, T> parse, T empty)
        {
            if (!_storage.TryRead(slot, out var text) || text == null)
            {
                return empty;
            }

            try
            {
                return parse(text);
            }
            catch (FormatException e)
            {
                _warn?.Invoke("save slot '" + slot + "' could not be read; starting from nothing: " + e.Message);
                return empty;
            }
        }
    }
}
