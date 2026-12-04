using System;
using GameKit.Core;
using UnityEngine;
using UnityEngine.Events;

namespace GameKit.Runtime
{
    [DisallowMultipleComponent]
    public sealed class PersistentObject : MonoBehaviour
    {
        public const string LogTag = "[Save]";

        [SerializeField, Tooltip("シーン内で一意な配置物の Id。セーブデータに残るので、配置した後は変えない")]
        private string _id = string.Empty;

        [SerializeField, Tooltip("セーブから状態を戻したときに呼ぶ。引数は状態のキー (例: open, taken, defeated)")]
        private UnityEvent<string> _restored = new UnityEvent<string>();

        private WorldStateLedger _ledger;
        private string _sceneId;

        public string Id
        {
            get => _id;
            set => _id = value;
        }

        // 記録が無ければ null。配置したままの状態を表す。
        public string State { get; private set; }

        public bool HasState => State != null;

        public bool IsBound => _ledger != null;

        public string SceneId => _sceneId;

        // Inspector から見た目の処理を配線するための口。コードからは Restored を使う。
        public UnityEvent<string> RestoredEvent => _restored;

        public event Action<PersistentObject, string> Restored;

        // 台帳に結び付けた後で SetState すると、台帳にもすぐ書く。セーブを書き出すときに配置物を集め直さずに済むため。
        public void Bind(WorldStateLedger ledger, string sceneId)
        {
            if (ledger == null)
            {
                throw new ArgumentNullException(nameof(ledger));
            }

            if (!WorldStateLedger.IsValidId(sceneId))
            {
                throw new ArgumentException("sceneId must not be empty", nameof(sceneId));
            }

            _ledger = ledger;
            _sceneId = sceneId;
        }

        public void Unbind()
        {
            _ledger = null;
            _sceneId = null;
        }

        public void SetState(string state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (state.Length == 0)
            {
                throw new ArgumentException("state must not be empty; call ClearState instead", nameof(state));
            }

            State = state;
            if (_ledger == null)
            {
                Debug.LogWarning($"{LogTag} 配置物 '{name}' (Id '{_id}') は台帳に結び付いていないため、状態 '{state}' はセーブされません。", this);
                return;
            }

            if (!WorldStateLedger.IsValidId(_id))
            {
                Debug.LogWarning($"{LogTag} 配置物 '{name}' に Id が設定されていないため、状態 '{state}' はセーブされません。", this);
                return;
            }

            _ledger.Set(_sceneId, _id, state);
        }

        public void ClearState()
        {
            State = null;
            if (_ledger != null && WorldStateLedger.IsValidId(_id))
            {
                _ledger.Remove(_sceneId, _id);
            }
        }

        // 台帳へ書き戻さないのは、読んだ記録をそのまま見た目へ渡すだけで、記録を変える操作ではないため。
        public void ApplyRestored(string state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (state.Length == 0)
            {
                throw new ArgumentException("state must not be empty", nameof(state));
            }

            State = state;
            Restored?.Invoke(this, state);
            _restored?.Invoke(state);
        }
    }
}
