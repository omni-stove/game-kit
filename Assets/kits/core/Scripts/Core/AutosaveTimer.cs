using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class AutosaveTimer
    {
        // 方針に無い理由も覚えておくのは、途中で方針を差し替えたとき、すでに始まっている戦闘などをすぐ止める理由にできるようにするため。
        private readonly HashSet<string> _activeReasons = new HashSet<string>(StringComparer.Ordinal);
        private AutosaveSpec _spec;
        private bool _hasDecided;
        private AutosaveVerdict _lastVerdict;
        private string _lastHeldBy = string.Empty;

        public AutosaveTimer(AutosaveSpec spec)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public AutosaveSpec Spec
        {
            get => _spec;
            set => _spec = value ?? throw new ArgumentNullException(nameof(value));
        }

        // 始めた時点や読み込んだ時点は保存した直後と同じなので、0 から数える。
        public float SinceSaveSeconds { get; private set; }

        public bool IsRequested { get; private set; }

        public bool IsHeld => HeldBy().Length > 0;

        public IReadOnlyCollection<string> ActiveReasons => _activeReasons;

        public void Hold(string reasonId)
        {
            _activeReasons.Add(RequireId(reasonId));
        }

        public void Release(string reasonId)
        {
            _activeReasons.Remove(RequireId(reasonId));
        }

        public void SetHeld(string reasonId, bool held)
        {
            if (held)
            {
                Hold(reasonId);
            }
            else
            {
                Release(reasonId);
            }
        }

        public void ReleaseAll()
        {
            _activeReasons.Clear();
        }

        public void Request()
        {
            IsRequested = true;
        }

        // 手動の保存も前の保存に数えないと、手で保存した直後にオートセーブがもう一度走る。
        public void NoteSaved()
        {
            SinceSaveSeconds = 0f;
            IsRequested = false;
        }

        // Save と判断した時点で保存したものとして数え直すのは、保存が非同期で終わるまでの間、毎フレーム Save を返し続けないようにするため。
        // 保存に失敗したら、呼び出し側が Request() で頼み直す。
        public AutosaveDecision Tick(float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            SinceSaveSeconds += deltaSeconds;

            var since = SinceSaveSeconds;
            var requested = IsRequested;
            var heldBy = string.Empty;
            AutosaveVerdict verdict;
            if (!IsDue())
            {
                verdict = AutosaveVerdict.NotDue;
            }
            else if ((heldBy = HeldBy()).Length > 0)
            {
                verdict = AutosaveVerdict.Held;
            }
            else if (since < _spec.MinGapSeconds)
            {
                verdict = AutosaveVerdict.TooSoon;
            }
            else
            {
                verdict = AutosaveVerdict.Save;
                NoteSaved();
            }

            var changed = !_hasDecided || verdict != _lastVerdict || !string.Equals(heldBy, _lastHeldBy, StringComparison.Ordinal);
            _hasDecided = true;
            _lastVerdict = verdict;
            _lastHeldBy = heldBy;
            return new AutosaveDecision(verdict, heldBy, since, requested, changed);
        }

        private bool IsDue()
        {
            return IsRequested || (_spec.SavesOnInterval && SinceSaveSeconds >= _spec.IntervalSeconds);
        }

        // HashSet の並びは決まらないので、方針の一覧の順で探し、ログに出る理由を毎回同じにする。
        private string HeldBy()
        {
            if (_activeReasons.Count == 0)
            {
                return string.Empty;
            }

            foreach (var reason in _spec.BlockingReasons)
            {
                if (_activeReasons.Contains(reason))
                {
                    return reason;
                }
            }

            return string.Empty;
        }

        private static string RequireId(string reasonId)
        {
            if (string.IsNullOrWhiteSpace(reasonId))
            {
                throw new ArgumentException("reasonId must not be empty", nameof(reasonId));
            }

            return reasonId.Trim();
        }
    }
}
