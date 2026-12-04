using System;
using System.Globalization;

namespace GameKit.Core
{
    // 本体・配置物の状態・一覧情報を、本体のスロット名から決まる別々のスロットに置く。
    // 1 つの JSON にまとめないのは、本体の形式を変えずに済ませ、一覧を出す側が大きな本体を読まずに済むようにするため。
    public sealed class SaveBundle
    {
        // 本体の名前には '.' を許さないので、本体や一覧情報 (SaveSlotInfoSlots.Suffix) のスロットと取り違えない。
        public const string WorldStateSuffix = ".world";

        // 配置物の状態に、どの本体と一緒に書いたかの印を入れる。本体だけが前の世代から戻ったときや、
        // クラウドから片方だけ届いたときに、本体と食い違った配置物の状態を戻さないため。
        public const string PairSceneId = "#save";

        public const string PairObjectId = "body";

        private readonly BackupSaveStorage _worldStates;
        private readonly Func<string, bool> _isValidBody;
        private readonly Action<string> _log;

        public SaveBundle(ISaveStorage inner, BackupSaveSpec spec, Func<string, bool> isValidBody, Action<string> log)
        {
            Inner = inner ?? throw new ArgumentNullException(nameof(inner));
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (isValidBody == null)
            {
                throw new ArgumentNullException(nameof(isValidBody));
            }

            _isValidBody = isValidBody;
            _log = log ?? throw new ArgumentNullException(nameof(log));
            Bodies = new BackupSaveStorage(inner, spec, isValidBody, log);
            _worldStates = new BackupSaveStorage(inner, spec, IsReadableWorldState, log);
        }

        public ISaveStorage Inner { get; }

        // 本体だけを読む側 (続きから遊べるかを調べるメニューなど) にも、壊れたときに世代から戻す読み方をさせるために出す。
        public BackupSaveStorage Bodies { get; }

        public BackupSaveSpec Spec => Bodies.Spec;

        public static string WorldStateSlot(string bodySlot)
        {
            RequireBodySlot(bodySlot);
            return bodySlot + WorldStateSuffix;
        }

        public static bool TryGetBodySlotOfWorldState(string slot, out string bodySlot)
        {
            bodySlot = null;
            if (slot == null || !slot.EndsWith(WorldStateSuffix, StringComparison.Ordinal))
            {
                return false;
            }

            var body = slot.Substring(0, slot.Length - WorldStateSuffix.Length);
            if (!SaveSlotInfoSlots.IsValidBodySlot(body))
            {
                return false;
            }

            bodySlot = body;
            return true;
        }

        // 本体の文字列から決まる短い印。暗号の強さは要らず、同じ本体なら端末や実行をまたいで同じ値になればよいので FNV-1a を使う。
        public static string PairStamp(string bodyText)
        {
            if (bodyText == null)
            {
                throw new ArgumentNullException(nameof(bodyText));
            }

            const ulong offset = 14695981039346656037UL;
            const ulong prime = 1099511628211UL;
            var hash = offset;
            foreach (var c in bodyText)
            {
                hash ^= c;
                hash *= prime;
            }

            return hash.ToString("x16", CultureInfo.InvariantCulture);
        }

        public static bool IsReadableWorldState(string text)
        {
            if (text == null)
            {
                return false;
            }

            try
            {
                WorldStateLedger.FromJson(text);
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        // 配置物の状態を本体より先に書く。本体の書き込みで落ちても、前の本体と組の状態が 1 つ前の世代に残り、印で見つけられる。
        public void Write(string bodySlot, string bodyText, WorldStateLedger worldState)
        {
            RequireBodySlot(bodySlot);
            if (bodyText == null)
            {
                throw new ArgumentNullException(nameof(bodyText));
            }

            if (worldState == null)
            {
                throw new ArgumentNullException(nameof(worldState));
            }

            var worldSlot = WorldStateSlot(bodySlot);
            var worldText = Paired(worldState, bodyText).ToJson();

            // 本体の世代は、今の本体が読めて新しい本体と違うときだけ回る (BackupSaveStorage.Write)。配置物の状態だけ回すと組の状態が世代から押し出されるので、本体が回らないときは同じ位置へ上書きする。
            var bodyRotates = Inner.TryRead(bodySlot, out var currentBody)
                && currentBody != null
                && _isValidBody(currentBody)
                && !string.Equals(currentBody, bodyText, StringComparison.Ordinal);
            if (bodyRotates)
            {
                _worldStates.Write(worldSlot, worldText);
            }
            else
            {
                Inner.Write(worldSlot, worldText);
            }

            Bodies.Write(bodySlot, bodyText);
        }

        // worldState は本体と組の記録が無ければ空の台帳。古い版のセーブ (配置物の状態を書く前のもの) も、配置したままの状態として続けられるようにするため。
        public bool TryRead(string bodySlot, out string bodyText, out WorldStateLedger worldState)
        {
            RequireBodySlot(bodySlot);
            if (!Bodies.TryRead(bodySlot, out bodyText) || bodyText == null)
            {
                bodyText = null;
                worldState = new WorldStateLedger();
                return false;
            }

            worldState = FindPairedWorldState(bodySlot, bodyText);
            return true;
        }

        public void WriteInfo(string bodySlot, SaveSlotInfo info)
        {
            SaveSlotInfoStore.Write(Inner, bodySlot, info);
        }

        public SaveSlotInfoRead ReadInfo(string bodySlot)
        {
            return SaveSlotInfoStore.Read(Inner, bodySlot);
        }

        // 一覧情報を先に消す。途中で落ちても、本体の無いスロットがロード画面に並ばないようにするため。
        public void Delete(string bodySlot)
        {
            RequireBodySlot(bodySlot);
            SaveSlotInfoStore.Delete(Inner, bodySlot);
            Bodies.Delete(bodySlot);
            _worldStates.Delete(WorldStateSlot(bodySlot));
        }

        private WorldStateLedger FindPairedWorldState(string bodySlot, string bodyText)
        {
            var stamp = PairStamp(bodyText);
            var slot = WorldStateSlot(bodySlot);
            var anyFound = false;
            for (var generation = 0; generation <= Spec.Generations; generation++)
            {
                var candidate = generation == 0 ? slot : BackupSaveStorage.GenerationSlot(slot, generation);
                if (!Inner.TryRead(candidate, out var text) || text == null)
                {
                    continue;
                }

                anyFound = true;
                WorldStateLedger ledger;
                try
                {
                    ledger = WorldStateLedger.FromJson(text);
                }
                catch (FormatException)
                {
                    continue;
                }

                if (!ledger.TryGet(PairSceneId, PairObjectId, out var paired) || !string.Equals(paired, stamp, StringComparison.Ordinal))
                {
                    continue;
                }

                ledger.ClearScene(PairSceneId);
                if (generation > 0)
                {
                    _log(SaveBundleLog.WorldStateFromGeneration(bodySlot, generation, candidate));
                }

                return ledger;
            }

            // 配置物の状態を書く前の版のセーブは記録が無いのが普通なので、何か残っていたのに合わなかったときだけ知らせる。
            if (anyFound)
            {
                _log(SaveBundleLog.NoMatchingWorldState(bodySlot, Spec.Generations));
            }

            return new WorldStateLedger();
        }

        // 渡された台帳に印を書き込まないのは、配置物が握っている台帳に保存のための記録を混ぜないため。
        private static WorldStateLedger Paired(WorldStateLedger worldState, string bodyText)
        {
            var copy = new WorldStateLedger();
            foreach (var entry in worldState.Entries)
            {
                copy.Set(entry.SceneId, entry.ObjectId, entry.State);
            }

            copy.Set(PairSceneId, PairObjectId, PairStamp(bodyText));
            return copy;
        }

        private static void RequireBodySlot(string bodySlot)
        {
            if (bodySlot == null)
            {
                throw new ArgumentNullException(nameof(bodySlot));
            }

            if (!SaveSlotInfoSlots.IsValidBodySlot(bodySlot))
            {
                throw new ArgumentException(
                    $"slot '{bodySlot}' must be 1-{SaveSlotInfoSlots.MaxBodySlotLength} characters of letters, digits, '_' or '-'",
                    nameof(bodySlot));
            }
        }
    }
}
