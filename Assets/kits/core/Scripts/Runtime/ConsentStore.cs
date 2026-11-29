using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 答えを ISaveStorage に置くのは、プロフィールやキャンペーンと同じ保存先 (手元のファイル、後でクラウド同期を挟むもの) をそのまま使えるようにするため。
    public sealed class ConsentStore
    {
        public const string DefaultSlot = "consent";

        private readonly ISaveStorage _storage;
        private readonly Func<long> _clock;
        private readonly Action<string> _warn;

        // 時刻と警告の出し先を渡せるのは、テストで答えた時刻を決め、壊れた保存の警告を拾うため。
        public ConsentStore(ConsentSpec spec, ISaveStorage storage, string slot = DefaultSlot, Func<long> clock = null, Action<string> warn = null)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            if (string.IsNullOrWhiteSpace(slot))
            {
                throw new ArgumentException("slot must not be empty", nameof(slot));
            }

            Slot = slot;
            _clock = clock ?? (() => DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            _warn = warn ?? (message => Debug.LogWarning(message));
            Record = Load();
        }

        // 同意が変わったことを、同意を待つ側 (テレメトリの送信、クラウドセーブの同期) が知るために鳴らす。
        public event Action<ConsentStore> Changed;

        public ConsentSpec Spec { get; }

        public string Slot { get; }

        public ConsentRecord Record { get; private set; }

        public IReadOnlyList<ConsentDocument> Pending => Record.Pending(Spec);

        public bool NeedsAnswer => Pending.Count > 0;

        public bool AllRequiredGranted => Record.AllRequiredGranted(Spec);

        public ConsentStatus StatusOf(string documentId)
        {
            return Record.StatusOf(Spec.Require(documentId));
        }

        // Spec に無い文書は同意していないと読む。テレメトリなどを、文書を書き忘れたゲームで黙って動かさないため。
        public bool IsGranted(string documentId)
        {
            var document = Spec.Find(documentId);
            return document != null && Record.IsGranted(document);
        }

        public void Accept(string documentId)
        {
            Answer(Spec.Require(documentId), true);
        }

        public void Decline(string documentId)
        {
            Answer(Spec.Require(documentId), false);
        }

        // 消さずに「今の版を断った」と残すのは、必須でない文書を取り消した直後に、また尋ねてしまわないようにするため。
        public bool Revoke(string documentId)
        {
            var document = Spec.Require(documentId);
            if (!Record.IsGranted(document))
            {
                return false;
            }

            Commit(Record.With(new ConsentAnswer(document.Id, document.Version, false, Now())));
            Debug.Log(ConsentLog.Revoked(document));
            Changed?.Invoke(this);
            return true;
        }

        public void Clear()
        {
            _storage.Delete(Slot);
            Record = ConsentRecord.Empty;
            Debug.Log(ConsentLog.Cleared(Slot));
            Changed?.Invoke(this);
        }

        // 読めない保存は答え無しと読む。同意したか分からないまま同意したものとして扱わないため。次に答えたときに上書きする。
        private ConsentRecord Load()
        {
            if (!_storage.TryRead(Slot, out var text))
            {
                return ConsentRecord.Empty;
            }

            try
            {
                return ConsentRecord.FromJson(text);
            }
            catch (FormatException e)
            {
                _warn(ConsentLog.Unreadable(Slot, e.Message));
                return ConsentRecord.Empty;
            }
        }

        private void Answer(ConsentDocument document, bool granted)
        {
            Commit(Record.With(new ConsentAnswer(document.Id, document.Version, granted, Now())));
            Debug.Log(ConsentLog.Answered(document, granted));
            Changed?.Invoke(this);
        }

        // 書き込みが投げたら手元の答えを変えない。保存されていない同意で送信を始めないため。
        private void Commit(ConsentRecord record)
        {
            _storage.Write(Slot, record.ToJson());
            Record = record;
        }

        private long Now()
        {
            var now = _clock();
            return now < 0 ? 0 : now;
        }
    }
}
