using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 認識した文字列を、文法の言い回しと枠の候補に照らして命令にする。
    // 句読点や空白はそろえるときに消えるので、枠の境目は言い回しの文字で決まらず、分け方を全部試して候補に一番近い分け方を選ぶ。
    public sealed class VoiceMatcher
    {
        // 枠が並ぶ言い回しでは分け方が文の長さの累乗で増えるので、1 回の照合で試す数を抑え、照合が止まらないようにする。
        public const int MaxSplits = 200000;

        private readonly Dictionary<VoicePattern, int[]> _minRest = new Dictionary<VoicePattern, int[]>();

        public VoiceMatcher(VoiceGrammar grammar)
        {
            Grammar = grammar ?? throw new ArgumentNullException(nameof(grammar));
            foreach (var intent in grammar.Intents)
            {
                foreach (var pattern in intent.Patterns)
                {
                    _minRest.Add(pattern, MinRestOf(pattern));
                }
            }
        }

        public VoiceGrammar Grammar { get; }

        public VoiceMatch Match(string text, VoiceCandidates candidates)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (candidates == null)
            {
                throw new ArgumentNullException(nameof(candidates));
            }

            var normalized = VoiceText.Normalize(text);
            if (normalized.Length == 0)
            {
                return VoiceMatch.Refused(VoiceMatchSource.Grammar, VoiceRefusal.UnknownPhrase, normalized);
            }

            if (normalized.Length > Grammar.MaxTextLength)
            {
                return VoiceMatch.Refused(VoiceMatchSource.Grammar, VoiceRefusal.TooLong, normalized);
            }

            var run = new Run(this, normalized, candidates);
            foreach (var intent in Grammar.Intents)
            {
                foreach (var pattern in intent.Patterns)
                {
                    var starts = new int[pattern.SlotIds.Count];
                    var ends = new int[pattern.SlotIds.Count];
                    run.Walk(intent, pattern, 0, 0, 0, starts, ends);
                }
            }

            return run.Finish();
        }

        // 候補の 1 つと照らした近さ。読みと別名のうち一番近いものを使う。
        public float Score(VoiceCandidate candidate, string normalizedText)
        {
            if (candidate == null)
            {
                throw new ArgumentNullException(nameof(candidate));
            }

            if (normalizedText == null)
            {
                throw new ArgumentNullException(nameof(normalizedText));
            }

            var best = 0f;
            foreach (var form in candidate.Forms)
            {
                if (string.Equals(form, normalizedText, StringComparison.Ordinal))
                {
                    return 1f;
                }

                // 長さの差だけで閾値に届かないものは、近さを数えずに外す。
                var longest = Math.Max(form.Length, normalizedText.Length);
                var gap = Math.Abs(form.Length - normalizedText.Length);
                if (1f - (gap * Grammar.NearSoundCost / longest) < Grammar.Threshold)
                {
                    continue;
                }

                best = Math.Max(best, VoiceText.Similarity(form, normalizedText, Grammar.NearSoundCost));
            }

            return best;
        }

        private int[] MinRestOf(VoicePattern pattern)
        {
            var rest = new int[pattern.Parts.Count + 1];
            for (var i = pattern.Parts.Count - 1; i >= 0; i--)
            {
                var part = pattern.Parts[i];
                int length;
                switch (part.Kind)
                {
                    case VoicePatternPartKind.Text:
                        length = part.Value.Length;
                        break;
                    case VoicePatternPartKind.Word:
                        length = int.MaxValue;
                        foreach (var form in Grammar.FindWord(part.Value).NormalizedForms)
                        {
                            length = Math.Min(length, form.Length);
                        }

                        break;
                    default:
                        length = 1;
                        break;
                }

                rest[i] = rest[i + 1] + length;
            }

            return rest;
        }

        private enum ResolutionKind
        {
            Resolved,
            Ambiguous,
            Unknown,
        }

        private sealed class Resolution
        {
            public ResolutionKind Kind;
            public VoiceCandidate Candidate;
            public float Score;
            public List<string> Choices;
        }

        private sealed class Success
        {
            public int Order;
            public VoiceIntentSpec Intent;
            public List<VoiceSlotValue> Values;
            public float Confidence;
        }

        private sealed class Failure
        {
            public VoiceRefusal Reason;
            public int Matched;
            public VoiceIntentSpec Intent;
            public List<VoiceSlotValue> Values;
            public string SlotId;
            public List<string> Choices;
        }

        private sealed class Run
        {
            private readonly VoiceMatcher _matcher;
            private readonly string _text;
            private readonly VoiceCandidates _candidates;
            private readonly Dictionary<(string, int, int), Resolution> _resolved = new Dictionary<(string, int, int), Resolution>();
            private readonly Dictionary<string, Success> _successes = new Dictionary<string, Success>(StringComparer.Ordinal);
            private Failure _failure;
            private int _splits;

            public Run(VoiceMatcher matcher, string text, VoiceCandidates candidates)
            {
                _matcher = matcher;
                _text = text;
                _candidates = candidates;
            }

            private VoiceGrammar Grammar => _matcher.Grammar;

            public void Walk(VoiceIntentSpec intent, VoicePattern pattern, int part, int pos, int slot, int[] starts, int[] ends)
            {
                if (part == pattern.Parts.Count)
                {
                    if (pos == _text.Length)
                    {
                        Evaluate(intent, pattern, starts, ends);
                    }

                    return;
                }

                var current = pattern.Parts[part];
                switch (current.Kind)
                {
                    case VoicePatternPartKind.Text:
                        if (StartsAt(current.Value, pos))
                        {
                            Walk(intent, pattern, part + 1, pos + current.Value.Length, slot, starts, ends);
                        }

                        return;
                    case VoicePatternPartKind.Word:
                        foreach (var form in Grammar.FindWord(current.Value).NormalizedForms)
                        {
                            if (StartsAt(form, pos))
                            {
                                Walk(intent, pattern, part + 1, pos + form.Length, slot, starts, ends);
                            }
                        }

                        return;
                    default:
                        var last = _text.Length - _matcher._minRest[pattern][part + 1];
                        for (var end = pos + 1; end <= last; end++)
                        {
                            if (_splits >= MaxSplits)
                            {
                                return;
                            }

                            _splits++;
                            starts[slot] = pos;
                            ends[slot] = end;
                            Walk(intent, pattern, part + 1, end, slot + 1, starts, ends);
                        }

                        return;
                }
            }

            public VoiceMatch Finish()
            {
                if (_successes.Count > 0)
                {
                    return Choose();
                }

                if (_failure == null)
                {
                    return VoiceMatch.Refused(VoiceMatchSource.Grammar, VoiceRefusal.UnknownPhrase, _text);
                }

                return VoiceMatch.Refused(
                    VoiceMatchSource.Grammar, _failure.Reason, _text, _failure.Intent.Id, _failure.Values, _failure.SlotId, _failure.Choices);
            }

            private bool StartsAt(string value, int pos)
            {
                return pos + value.Length <= _text.Length && string.CompareOrdinal(_text, pos, value, 0, value.Length) == 0;
            }

            private void Evaluate(VoiceIntentSpec intent, VoicePattern pattern, int[] starts, int[] ends)
            {
                var values = new List<VoiceSlotValue>();
                var confidence = 1f;
                var matched = 0;
                string ambiguousSlot = null;
                List<string> choices = null;
                string unknownSlot = null;
                string missingSlot = null;
                foreach (var slot in intent.Slots)
                {
                    var index = IndexOf(pattern.SlotIds, slot.Id);
                    if (index < 0)
                    {
                        if (slot.Required && missingSlot == null)
                        {
                            missingSlot = slot.Id;
                        }

                        continue;
                    }

                    var resolution = Resolve(slot.ValuesId, starts[index], ends[index]);
                    switch (resolution.Kind)
                    {
                        case ResolutionKind.Resolved:
                            matched++;
                            values.Add(new VoiceSlotValue(slot.Id, resolution.Candidate.Id, resolution.Score));
                            confidence = Math.Min(confidence, resolution.Score);
                            break;
                        case ResolutionKind.Ambiguous:
                            matched++;
                            if (ambiguousSlot == null)
                            {
                                ambiguousSlot = slot.Id;
                                choices = resolution.Choices;
                            }

                            break;
                        default:
                            unknownSlot = unknownSlot ?? slot.Id;
                            break;
                    }
                }

                if (ambiguousSlot == null && unknownSlot == null && missingSlot == null)
                {
                    AddSuccess(intent, values, confidence);
                    return;
                }

                var failure = new Failure { Matched = matched, Intent = intent, Values = values };
                if (ambiguousSlot != null)
                {
                    failure.Reason = VoiceRefusal.Ambiguous;
                    failure.SlotId = ambiguousSlot;
                    failure.Choices = choices;
                }
                else if (unknownSlot != null)
                {
                    failure.Reason = VoiceRefusal.UnknownValue;
                    failure.SlotId = unknownSlot;
                }
                else
                {
                    failure.Reason = VoiceRefusal.MissingSlot;
                    failure.SlotId = missingSlot;
                }

                // 枠が多く決まった分け方ほど言った人の意図に近いとみなし、その理由で断る。
                if (_failure == null
                    || failure.Matched > _failure.Matched
                    || (failure.Matched == _failure.Matched && Rank(failure.Reason) > Rank(_failure.Reason)))
                {
                    _failure = failure;
                }
            }

            private static int Rank(VoiceRefusal reason)
            {
                switch (reason)
                {
                    case VoiceRefusal.Ambiguous:
                        return 3;
                    case VoiceRefusal.MissingSlot:
                        return 2;
                    default:
                        return 1;
                }
            }

            private static int IndexOf(IReadOnlyList<string> ids, string id)
            {
                for (var i = 0; i < ids.Count; i++)
                {
                    if (string.Equals(ids[i], id, StringComparison.Ordinal))
                    {
                        return i;
                    }
                }

                return -1;
            }

            private void AddSuccess(VoiceIntentSpec intent, List<VoiceSlotValue> values, float confidence)
            {
                var key = intent.Id;
                foreach (var value in values)
                {
                    key += "\n" + value.SlotId + "\n" + value.CandidateId;
                }

                if (_successes.TryGetValue(key, out var known))
                {
                    if (confidence > known.Confidence)
                    {
                        known.Values = values;
                        known.Confidence = confidence;
                    }

                    return;
                }

                _successes.Add(key, new Success { Order = _successes.Count, Intent = intent, Values = values, Confidence = confidence });
            }

            private VoiceMatch Choose()
            {
                var list = new List<Success>(_successes.Values);
                list.Sort((a, b) =>
                {
                    var byConfidence = b.Confidence.CompareTo(a.Confidence);
                    return byConfidence != 0 ? byConfidence : a.Order.CompareTo(b.Order);
                });

                var best = list[0];
                var rivals = new List<Success>();
                for (var i = 1; i < list.Count; i++)
                {
                    if (list[i].Confidence >= best.Confidence - Grammar.AmbiguityMargin)
                    {
                        rivals.Add(list[i]);
                    }
                }

                if (rivals.Count == 0)
                {
                    return VoiceMatch.Accepted(VoiceMatchSource.Grammar, _text, best.Intent.Id, best.Values, best.Confidence);
                }

                var sameIntent = true;
                foreach (var rival in rivals)
                {
                    sameIntent &= ReferenceEquals(rival.Intent, best.Intent);
                }

                if (!sameIntent)
                {
                    var intents = new List<string> { best.Intent.Id };
                    foreach (var rival in rivals)
                    {
                        if (!intents.Contains(rival.Intent.Id))
                        {
                            intents.Add(rival.Intent.Id);
                        }
                    }

                    return VoiceMatch.Refused(VoiceMatchSource.Grammar, VoiceRefusal.Ambiguous, _text, choices: intents);
                }

                // 同じ命令で値だけが違うなら、最初に違う枠で断り、決まっている枠は残す。
                foreach (var slot in best.Intent.Slots)
                {
                    var choices = new List<string>();
                    var bestValue = ValueOf(best.Values, slot.Id);
                    if (bestValue != null)
                    {
                        choices.Add(bestValue);
                    }

                    foreach (var rival in rivals)
                    {
                        var value = ValueOf(rival.Values, slot.Id);
                        if (value != null && !choices.Contains(value))
                        {
                            choices.Add(value);
                        }
                    }

                    if (choices.Count > 1)
                    {
                        var settled = new List<VoiceSlotValue>();
                        foreach (var value in best.Values)
                        {
                            if (AllAgree(rivals, value))
                            {
                                settled.Add(value);
                            }
                        }

                        return VoiceMatch.Refused(VoiceMatchSource.Grammar, VoiceRefusal.Ambiguous, _text, best.Intent.Id, settled, slot.Id, choices);
                    }
                }

                // 値が同じで、書かなかった任意の枠だけが違うときは、枠の多い方を選ぶ。
                var fullest = best;
                foreach (var rival in rivals)
                {
                    if (rival.Values.Count > fullest.Values.Count)
                    {
                        fullest = rival;
                    }
                }

                return VoiceMatch.Accepted(VoiceMatchSource.Grammar, _text, fullest.Intent.Id, fullest.Values, fullest.Confidence);
            }

            private static bool AllAgree(List<Success> rivals, VoiceSlotValue value)
            {
                foreach (var rival in rivals)
                {
                    if (!string.Equals(ValueOf(rival.Values, value.SlotId), value.CandidateId, StringComparison.Ordinal))
                    {
                        return false;
                    }
                }

                return true;
            }

            private static string ValueOf(List<VoiceSlotValue> values, string slotId)
            {
                foreach (var value in values)
                {
                    if (string.Equals(value.SlotId, slotId, StringComparison.Ordinal))
                    {
                        return value.CandidateId;
                    }
                }

                return null;
            }

            private Resolution Resolve(string valuesId, int start, int end)
            {
                var key = (valuesId, start, end);
                if (_resolved.TryGetValue(key, out var cached))
                {
                    return cached;
                }

                var span = _text.Substring(start, end - start);
                var scored = new List<KeyValuePair<VoiceCandidate, float>>();
                var exact = new List<string>();
                VoiceCandidate exactCandidate = null;
                foreach (var candidate in _candidates.Get(valuesId))
                {
                    var score = _matcher.Score(candidate, span);
                    if (score >= 1f)
                    {
                        exact.Add(candidate.Id);
                        exactCandidate = candidate;
                    }

                    if (score >= Grammar.Threshold)
                    {
                        scored.Add(new KeyValuePair<VoiceCandidate, float>(candidate, score));
                    }
                }

                Resolution resolution;
                if (exact.Count == 1)
                {
                    resolution = new Resolution { Kind = ResolutionKind.Resolved, Candidate = exactCandidate, Score = 1f };
                }
                else if (exact.Count > 1)
                {
                    resolution = new Resolution { Kind = ResolutionKind.Ambiguous, Choices = exact };
                }
                else if (scored.Count == 0)
                {
                    resolution = new Resolution { Kind = ResolutionKind.Unknown };
                }
                else
                {
                    var best = 0;
                    for (var i = 1; i < scored.Count; i++)
                    {
                        if (scored[i].Value > scored[best].Value)
                        {
                            best = i;
                        }
                    }

                    var choices = new List<string> { scored[best].Key.Id };
                    for (var i = 0; i < scored.Count; i++)
                    {
                        if (i != best && scored[i].Value >= scored[best].Value - Grammar.AmbiguityMargin)
                        {
                            choices.Add(scored[i].Key.Id);
                        }
                    }

                    resolution = choices.Count == 1
                        ? new Resolution { Kind = ResolutionKind.Resolved, Candidate = scored[best].Key, Score = scored[best].Value }
                        : new Resolution { Kind = ResolutionKind.Ambiguous, Choices = choices };
                }

                _resolved.Add(key, resolution);
                return resolution;
            }
        }
    }
}
