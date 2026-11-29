using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 選ぶのは文のキーまでで、文に引いて画面に出すのはロード画面の側に任せる。ILoadingScreen を変えずに、ヒントを出す画面と出さない画面を両方置けるようにするため。
    public sealed class LoadingHintPicker
    {
        private readonly List<LoadingHint> _candidates = new List<LoadingHint>();

        private readonly HashSet<string> _active = new HashSet<string>(StringComparer.Ordinal);

        public LoadingHintPicker(LoadingHintSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public LoadingHintSpec Spec { get; }

        // まだ何も出していなければ null。
        public string LastTextKey { get; private set; }

        public LoadingHint Next(IEnumerable<string> activeTags, Random random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            return Pick(activeTags, random.NextDouble());
        }

        // 乱数を引く所と分けるのは、どの値でどのヒントが出るかをテストで決め打ちに確かめるため。
        // 出せるヒントが無ければ null を返し、ロード画面はヒント無しで出す。
        public LoadingHint Pick(IEnumerable<string> activeTags, double fraction)
        {
            if (!(fraction >= 0.0) || fraction >= 1.0)
            {
                throw new ArgumentOutOfRangeException(nameof(fraction), fraction, "fraction must be in [0, 1)");
            }

            Collect(activeTags);
            if (_candidates.Count == 0)
            {
                return null;
            }

            var total = 0.0;
            foreach (var hint in _candidates)
            {
                total += hint.Weight;
            }

            var point = fraction * total;
            var reached = 0.0;
            var picked = _candidates[_candidates.Count - 1];
            foreach (var hint in _candidates)
            {
                reached += hint.Weight;
                if (point < reached)
                {
                    picked = hint;
                    break;
                }
            }

            LastTextKey = picked.TextKey;
            return picked;
        }

        // 今の条件で次に出しうるヒントを、Spec の順で返す。記録は変えない。
        public IReadOnlyList<LoadingHint> Candidates(IEnumerable<string> activeTags)
        {
            Collect(activeTags);
            return _candidates.ToArray();
        }

        // タイトルへ戻ったときなど、前に出したヒントを次の選びに持ち越したくないときに呼ぶ。
        public void Forget()
        {
            LastTextKey = null;
        }

        // 条件に合うのが前と同じヒントだけなら、それをもう一度出す。ヒントを出さないより、同じヒントでも出したほうが画面が空かないため。
        private void Collect(IEnumerable<string> activeTags)
        {
            if (activeTags == null)
            {
                throw new ArgumentNullException(nameof(activeTags));
            }

            _active.Clear();
            foreach (var tag in activeTags)
            {
                if (tag == null)
                {
                    throw new ArgumentException("activeTags must not contain null", nameof(activeTags));
                }

                _active.Add(tag.Trim());
            }

            _candidates.Clear();
            LoadingHint last = null;
            foreach (var hint in Spec.Hints)
            {
                if (!hint.Matches(_active))
                {
                    continue;
                }

                if (string.Equals(hint.TextKey, LastTextKey, StringComparison.Ordinal))
                {
                    last = hint;
                    continue;
                }

                _candidates.Add(hint);
            }

            if (_candidates.Count == 0 && last != null)
            {
                _candidates.Add(last);
            }
        }
    }
}
