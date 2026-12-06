using System.Globalization;

namespace Adv.Core
{
    // ログの行だけを組み立てる。画面に出す文はキットに持たせず、ゲームが進行のイベントと状態から作る。
    public static class Log
    {
        public const string Tag = "[Adv]";

        public static string ContentRejected(string message)
        {
            return Tag + " the case could not be read (" + message + "); the case cannot be played";
        }

        public static string InputMissing(string path)
        {
            return Tag + " no input actions at Resources/" + path + ".json; the case cannot be played";
        }

        public static string InputRejected(string name, string message)
        {
            return Tag + " the input actions '" + name + "' could not be used: " + message;
        }

        public static string StageStarted(string chapterId, string stageId, string type)
        {
            return Tag + " chapter '" + chapterId + "' stage '" + stageId + "' (" + type + ") started";
        }

        public static string StageFinished(string stageId)
        {
            return Tag + " stage '" + stageId + "' finished";
        }

        public static string ChapterFinished(string chapterId)
        {
            return Tag + " chapter '" + chapterId + "' finished";
        }

        public static string CaseFinished()
        {
            return Tag + " the case is finished";
        }

        // index は見せた選択肢の中の番号 (0 から)
        public static string Chose(string stageId, int index, string lineKey)
        {
            return Tag + " stage '" + stageId + "' chose option " + index.ToString(CultureInfo.InvariantCulture) + " '" + lineKey + "'";
        }

        public static string EvidenceAdded(string evidenceId)
        {
            return Tag + " evidence '" + evidenceId + "' obtained";
        }

        public static string StageNotShown(string stageId, string type)
        {
            return Tag + " stage '" + stageId + "' is of the type '" + type + "', which the novel view does not play; the game must complete it";
        }

        public static string UnknownExpression(string characterId, string expressionId)
        {
            return Tag + " character '" + characterId + "' has no expression '" + expressionId + "'; keeping the current one";
        }

        public static string Auto(bool on)
        {
            return Tag + " auto " + (on ? "on" : "off");
        }

        public static string Skip(bool on)
        {
            return Tag + " skipping read lines " + (on ? "on" : "off");
        }
    }
}
