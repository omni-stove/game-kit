using System;
using GameKit.Core;

namespace Adv.Core
{
    // ノベルの段階で、背景の場所と立ち絵に出ている人物・表情を決める。画面を持たないので、表示は Runtime がこの値を見て替える。
    // 立ち絵は 1 人分だけ持つ。
    public sealed class NovelCast
    {
        public NovelCast(CaseCatalog catalog)
        {
            Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        }

        public CaseCatalog Catalog { get; }

        // 空なら背景を出さない。
        public string PlaceId { get; private set; } = string.Empty;

        // 空なら立ち絵を出していない。
        public string CharacterId { get; private set; } = string.Empty;

        public string ExpressionId { get; private set; } = string.Empty;

        public bool HasPortrait => CharacterId.Length > 0;

        // 段階に入るたびに呼ぶ。前の段階の立ち絵は残さない。ノベルでない段階は場所を持たないので背景を消す。
        public NovelCastChange Enter(StageSpec stage)
        {
            if (stage == null)
            {
                throw new ArgumentNullException(nameof(stage));
            }

            PlaceId = stage.Data is NovelStage novel ? novel.PlaceId : string.Empty;
            return Clear();
        }

        // 台詞の話者が立ち絵を持つ人物なら、その人物を出す。地の文と、立ち絵を持たない話者の台詞では今の立ち絵を残す。
        // 話者は StoryLine に人物の Id が無いので、スクリプトに書く speakerKey と同じ nameKey を持つ人物で引く。
        public NovelCastChange Show(StoryLine line)
        {
            if (line == null)
            {
                throw new ArgumentNullException(nameof(line));
            }

            var speaker = FindSpeaker(line.SpeakerKey);
            if (speaker == null || speaker.ExpressionIds.Count == 0)
            {
                return NovelCastChange.None;
            }

            var same = string.Equals(speaker.Id, CharacterId, StringComparison.Ordinal);
            var expression = ExpressionOf(speaker, line.ExpressionId, same ? ExpressionId : null);
            if (same && string.Equals(expression, ExpressionId, StringComparison.Ordinal))
            {
                return NovelCastChange.None;
            }

            var change = same ? NovelCastChange.Expression : HasPortrait ? NovelCastChange.Replaced : NovelCastChange.Entered;
            CharacterId = speaker.Id;
            ExpressionId = expression;
            return change;
        }

        // 段階を終えたときに呼ぶ。
        public NovelCastChange Clear()
        {
            if (!HasPortrait)
            {
                return NovelCastChange.None;
            }

            CharacterId = string.Empty;
            ExpressionId = string.Empty;
            return NovelCastChange.Exited;
        }

        // 地の文 (空のキー) と人物でない話者は null
        public CharacterSpec FindSpeaker(string speakerKey)
        {
            if (string.IsNullOrEmpty(speakerKey))
            {
                return null;
            }

            foreach (var character in Catalog.Characters)
            {
                if (string.Equals(character.NameKey, speakerKey, StringComparison.Ordinal))
                {
                    return character;
                }
            }

            return null;
        }

        // 台詞が表情を書かないか、人物の持たない表情を書いたときは、出ている表情を残し、初めて出るなら最初の表情にする。
        private static string ExpressionOf(CharacterSpec speaker, string written, string current)
        {
            if (speaker.HasExpression(written))
            {
                return written;
            }

            return string.IsNullOrEmpty(current) ? speaker.ExpressionIds[0] : current;
        }
    }
}
