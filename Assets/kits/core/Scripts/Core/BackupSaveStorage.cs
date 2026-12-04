using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    // 世代は包んだ ISaveStorage の別スロットに置く。保存先ごとに世代の置き方を書き分けずに済ませるため。
    public sealed class BackupSaveStorage : ISaveStorage
    {
        // 区切りに '.' を使わないのは、'.' で終わるスロット名に足すと ".." になり FileSaveStorage.ValidateSlot に断られるため。
        public const string GenerationSeparator = "-backup";

        private readonly ISaveStorage _inner;
        private readonly Func<string, bool> _isValid;
        private readonly Action<string> _log;

        public BackupSaveStorage(ISaveStorage inner, BackupSaveSpec spec, Func<string, bool> isValid, Action<string> log)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _isValid = isValid ?? throw new ArgumentNullException(nameof(isValid));
            _log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public BackupSaveSpec Spec { get; }

        public static string GenerationSlot(string slot, int generation)
        {
            RequireSlot(slot);
            if (generation < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(generation), generation, "generation must be 1 or greater");
            }

            return slot + GenerationSeparator + generation.ToString(CultureInfo.InvariantCulture);
        }

        public bool TryRead(string slot, out string text)
        {
            RequireSlot(slot);
            if (TryReadValid(slot, out text))
            {
                return true;
            }

            var anyFound = text != null;
            for (var generation = 1; generation <= Spec.Generations; generation++)
            {
                var generationSlot = GenerationSlot(slot, generation);
                if (TryReadValid(generationSlot, out text))
                {
                    _log(BackupSaveLog.Restored(slot, generation, generationSlot));
                    return true;
                }

                anyFound |= text != null;
            }

            // 一度もセーブしていないスロットは普通の状態なので、何か残っていたのに読めなかったときだけ知らせる。
            if (anyFound)
            {
                _log(BackupSaveLog.NothingRestorable(slot, Spec.Generations));
            }

            text = null;
            return false;
        }

        // 世代を先に回してから本体を書く。途中で落ちても、隣の世代が同じ内容になるだけで、どの内容も失われない。
        public void Write(string slot, string text)
        {
            RequireSlot(slot);
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            // 壊れた本体を世代に回すと正しい世代を押し出すので回さない。同じ内容の書き直し (自動セーブなど) で世代を埋めないよう、変わらないときも回さない。
            if (TryReadValid(slot, out var current) && !string.Equals(current, text, StringComparison.Ordinal))
            {
                Rotate(slot, current);
            }

            _inner.Write(slot, text);
        }

        public void Delete(string slot)
        {
            RequireSlot(slot);
            _inner.Delete(slot);

            // 設定の世代数までで止めないのは、世代数を減らす前に作られた世代も残さないため。
            DeleteFrom(slot, 1);
        }

        private void Rotate(string slot, string current)
        {
            // TryRead が false でも、ファイルが読めないだけで先の世代は読めることがある。止めずに読めた世代を順を保って詰め、読める世代を消さないようにする。
            var kept = new List<string>();
            var sources = new List<int>();
            for (var generation = 1; generation <= Spec.Generations && kept.Count < Spec.Generations - 1; generation++)
            {
                if (TryReadValid(GenerationSlot(slot, generation), out var older))
                {
                    kept.Add(older);
                    sources.Add(generation);
                }
            }

            // まだ移していない正しい世代を上書きしないよう、前へ詰める分を先に昇順で書き、そのあと 1 つ後ろへずらす分を降順で書く。
            // 前へ詰める分は常に後ろ側に並ぶので、昇順に書いても、書き込み先に残る内容は先に移し終えている。
            for (var index = 0; index < kept.Count; index++)
            {
                if (sources[index] > index + 2)
                {
                    _inner.Write(GenerationSlot(slot, index + 2), kept[index]);
                }
            }

            for (var index = kept.Count - 1; index >= 0; index--)
            {
                if (sources[index] <= index + 2)
                {
                    _inner.Write(GenerationSlot(slot, index + 2), kept[index]);
                }
            }

            _inner.Write(GenerationSlot(slot, 1), current);

            // 詰めたあとに余る世代と、世代数を減らす前に作られた世代を残すと、使われないまま場所を取るので、ここで片付ける。
            DeleteFrom(slot, kept.Count + 2);
        }

        private void DeleteFrom(string slot, int first)
        {
            for (var generation = first; generation <= BackupSaveSpec.MaxGenerations; generation++)
            {
                _inner.Delete(GenerationSlot(slot, generation));
            }
        }

        // 中身はあるが判定に通らないとき text に中身を残して false を返し、呼び出し側が「何か残っていた」と分かるようにする。
        private bool TryReadValid(string slot, out string text)
        {
            if (!_inner.TryRead(slot, out text))
            {
                text = null;
                return false;
            }

            if (text == null)
            {
                return false;
            }

            return _isValid(text);
        }

        // 名前の中身の検査は包んだ保存先に任せる。Core はファイルの決まりを知らないため。
        private static void RequireSlot(string slot)
        {
            if (slot == null)
            {
                throw new ArgumentNullException(nameof(slot));
            }

            if (string.IsNullOrWhiteSpace(slot))
            {
                throw new ArgumentException("slot must not be empty", nameof(slot));
            }
        }
    }
}
