using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 字幕の文そのものでなくテキスト表のキーを返すのは、言語の切り替えと文の並べ方を表示の側に任せるため。
    public sealed class SoundCueSubtitleSpec
    {
        public const float DefaultFarDistance = 40f;
        public const string DefaultFarTextKey = "subtitle.far";
        public const string DefaultDirectionTextKeyPrefix = "subtitle.direction.";

        // どんな音を字幕にするかはゲームが決めるので、既定では種類を持たない。
        public static IReadOnlyList<SoundCueSubtitleKind> DefaultKinds { get; } = Array.Empty<SoundCueSubtitleKind>();

        public static SoundCueSubtitleSpec Default { get; } = new SoundCueSubtitleSpec();

        public SoundCueSubtitleSpec(
            IReadOnlyList<SoundCueSubtitleKind> kinds = null,
            float farDistance = DefaultFarDistance,
            string farTextKey = DefaultFarTextKey,
            string directionTextKeyPrefix = DefaultDirectionTextKeyPrefix)
        {
            Kinds = SpecLists.UniqueById(kinds ?? DefaultKinds, k => k.Id, nameof(kinds));
            FarDistance = SpecGuard.PositiveFinite(farDistance, nameof(farDistance));
            FarTextKey = SpecLists.Id(farTextKey, nameof(farTextKey));
            DirectionTextKeyPrefix = SpecLists.Id(directionTextKeyPrefix, nameof(directionTextKeyPrefix));
        }

        public IReadOnlyList<SoundCueSubtitleKind> Kinds { get; }

        public float FarDistance { get; }

        public string FarTextKey { get; }

        // 向きのキーは、この前置きに SoundCueDirection の名前 (Front など) を続けたもの。
        public string DirectionTextKeyPrefix { get; }

        public SoundCueSubtitleKind FindKind(string id)
        {
            return SpecLists.FindById(Kinds, k => k.Id, id);
        }

        public string DirectionTextKey(SoundCueDirection direction)
        {
            SpecGuard.Defined(direction, nameof(direction));
            return direction == SoundCueDirection.None ? null : DirectionTextKeyPrefix + direction;
        }

        // 種類・向き・遠さの順に並べる。data に無い種類は字幕にしないので false を返す。
        public bool TryTextKeys(SoundCue cue, out IReadOnlyList<string> keys)
        {
            var kind = FindKind(cue.KindId);
            if (kind == null)
            {
                keys = Array.Empty<string>();
                return false;
            }

            var list = new List<string>(3) { kind.TextKey };
            var directionKey = DirectionTextKey(cue.Direction);
            if (directionKey != null)
            {
                list.Add(directionKey);
            }

            if (cue.IsFarAt(FarDistance))
            {
                list.Add(FarTextKey);
            }

            keys = list.AsReadOnly();
            return true;
        }

        // TextKeyCheck.Compare に渡し、テキスト表に足りないキーを読み込みの時に見つけられるようにする。
        public IEnumerable<string> UsedTextKeys()
        {
            foreach (var kind in Kinds)
            {
                yield return kind.TextKey;
            }

            foreach (SoundCueDirection direction in Enum.GetValues(typeof(SoundCueDirection)))
            {
                var key = DirectionTextKey(direction);
                if (key != null)
                {
                    yield return key;
                }
            }

            yield return FarTextKey;
        }
    }
}
