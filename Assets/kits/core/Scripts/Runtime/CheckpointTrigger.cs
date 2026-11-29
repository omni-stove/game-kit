using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace GameKit.Runtime
{
    [DisallowMultipleComponent]
    public sealed class CheckpointTrigger : MonoBehaviour
    {
        public const string DefaultLogTag = "[Checkpoint]";

        public const string DefaultPlayerTag = "Player";

        public static readonly Vector3 DefaultRespawnOffset = new Vector3(0f, 1f, 0f);

        // Unity は interface の欄を直列化できないので MonoBehaviour で持ち、ICheckpointSaver かどうかは使うときに確かめる。
        // shooter の版の欄 (_runner) に配線した CampaignRunner を引き継ぐため、前の名前を残す。
        [SerializeField, FormerlySerializedAs("_runner"), Tooltip("セーブさせる ICheckpointSaver を満たすコンポーネント。空ならシーンから探す")]
        private MonoBehaviour _saver;

        [SerializeField, Tooltip("シーン内で一意なチェックポイントの Id。セーブデータに残る")]
        private string _checkpointId = string.Empty;

        [SerializeField, Tooltip("プレイヤーとみなす Collider のタグ")]
        private string _playerTag = DefaultPlayerTag;

        [SerializeField, Tooltip("再開するときのプレイヤーの位置。この GameObject の位置からのずれ (ワールド座標)")]
        private Vector3 _respawnOffset = DefaultRespawnOffset;

        private bool _reached;

        public string CheckpointId
        {
            get => _checkpointId;
            set => _checkpointId = value;
        }

        public ICheckpointSaver Saver
        {
            get => _saver as ICheckpointSaver;
            set
            {
                if (value == null)
                {
                    _saver = null;
                    return;
                }

                if (!(value is MonoBehaviour behaviour))
                {
                    throw new ArgumentException("the saver must be a MonoBehaviour so that the scene can keep the reference", nameof(value));
                }

                _saver = behaviour;
            }
        }

        public string PlayerTag
        {
            get => _playerTag;
            set => _playerTag = value;
        }

        public Vector3 RespawnOffset
        {
            get => _respawnOffset;
            set => _respawnOffset = value;
        }

        public Vector3 RespawnPosition => transform.position + _respawnOffset;

        public bool IsReached => _reached;

        public string LogTag
        {
            get
            {
                var saver = FindSaver();
                return saver != null && !string.IsNullOrEmpty(saver.LogTag) ? saver.LogTag : DefaultLogTag;
            }
        }

        private void Start()
        {
            if (string.IsNullOrWhiteSpace(_checkpointId))
            {
                Debug.LogError($"{LogTag} CheckpointTrigger '{name}' に CheckpointId が設定されていません。", this);
                enabled = false;
                return;
            }

            if (!HasTriggerCollider())
            {
                Debug.LogError($"{LogTag} CheckpointTrigger '{name}' に isTrigger の Collider がありません。", this);
                enabled = false;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            // 無効なコンポーネントにもトリガーの通知は届くので、ここで止める。
            if (enabled)
            {
                HandleEnter(other);
            }
        }

        public bool HandleEnter(Collider other)
        {
            if (_reached || !IsPlayer(other))
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(_checkpointId))
            {
                Debug.LogError($"{LogTag} CheckpointTrigger '{name}' に CheckpointId が設定されていません。", this);
                return false;
            }

            if (_saver != null && !(_saver is ICheckpointSaver))
            {
                Debug.LogError(
                    $"{DefaultLogTag} CheckpointTrigger '{name}' のセーブ先 '{_saver.name}' ({_saver.GetType().Name}) が ICheckpointSaver を満たさないため、チェックポイント '{_checkpointId}' でセーブできません。",
                    this);
                return false;
            }

            var saver = FindSaver();
            if (saver == null)
            {
                Debug.LogError($"{DefaultLogTag} シーンに ICheckpointSaver がないため、チェックポイント '{_checkpointId}' でセーブできません。", this);
                return false;
            }

            if (!saver.SaveAt(_checkpointId))
            {
                return false;
            }

            _reached = true;
            return true;
        }

        public void MarkReached()
        {
            _reached = true;
        }

        public static CheckpointTrigger Find(string checkpointId)
        {
            if (string.IsNullOrEmpty(checkpointId))
            {
                return null;
            }

            CheckpointTrigger found = null;
            foreach (var candidate in FindObjectsByType<CheckpointTrigger>(FindObjectsInactive.Exclude))
            {
                if (!string.Equals(candidate._checkpointId, checkpointId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (found != null)
                {
                    Debug.LogWarning(
                        $"{found.LogTag} チェックポイント '{checkpointId}' が複数あります ('{found.name}', '{candidate.name}')。'{found.name}' を使います。",
                        candidate);
                    continue;
                }

                found = candidate;
            }

            return found;
        }

        // 配線した欄が ICheckpointSaver を満たさないときはシーンから探さない。別の入口へ黙ってセーブしないため。
        private ICheckpointSaver FindSaver()
        {
            if (_saver != null)
            {
                return _saver as ICheckpointSaver;
            }

            // FindAnyObjectByType は interface を受けないので、有効な MonoBehaviour から探す。
            foreach (var candidate in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude))
            {
                if (candidate is ICheckpointSaver saver)
                {
                    return saver;
                }
            }

            return null;
        }

        private bool IsPlayer(Collider other)
        {
            return other != null && !string.IsNullOrEmpty(_playerTag) && other.CompareTag(_playerTag);
        }

        private bool HasTriggerCollider()
        {
            foreach (var collider in GetComponents<Collider>())
            {
                if (collider.isTrigger)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
