using GameKit.Runtime;
using UnityEngine;

namespace Shooter.Runtime
{
    // 開いた扉をセーブに残し、続きから始めたときに開いたままにする。Id は同じ GameObject の PersistentObject が持つ。
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PersistentObject))]
    public sealed class PersistentCoopDoor : MonoBehaviour
    {
        public const string OpenState = "open";

        [SerializeField, Tooltip("記録する扉。空なら同じ GameObject のものを使う")]
        private CoopDoor _door;

        private PersistentObject _persistent;
        private CoopDoor _bound;

        public CoopDoor Door
        {
            get => _door;
            set => _door = value;
        }

        public bool IsBound => _bound != null;

        // Awake で結ぶのは、セーブから戻す (CampaignRunner の Start) より先に、戻した状態を受け取れるようにするため。
        private void Awake()
        {
            Bind();
        }

        private void OnDestroy()
        {
            Unbind();
        }

        public bool Bind()
        {
            Unbind();
            _persistent = GetComponent<PersistentObject>();
            var door = _door != null ? _door : GetComponent<CoopDoor>();
            if (door == null || _persistent == null)
            {
                Debug.LogError($"{PersistentObject.LogTag} '{name}' に記録する {nameof(CoopDoor)} がありません。Door を配線してください。", this);
                return false;
            }

            _bound = door;
            _bound.Opening += OnOpening;
            _persistent.Restored += OnRestored;

            // 非アクティブで置かれ、戻した後で出てくる扉は、戻した時にまだ結ばれていないので、出てきたここで当てる。
            if (_persistent.HasState)
            {
                OnRestored(_persistent, _persistent.State);
            }

            return true;
        }

        public void Unbind()
        {
            if (_bound != null)
            {
                _bound.Opening -= OnOpening;
            }

            if (_persistent != null)
            {
                _persistent.Restored -= OnRestored;
            }

            _bound = null;
        }

        private void OnOpening(CoopDoor door)
        {
            _persistent.SetState(OpenState);
        }

        private void OnRestored(PersistentObject persistent, string state)
        {
            if (state != OpenState)
            {
                Debug.LogWarning($"{PersistentObject.LogTag} 扉 '{name}' に知らない状態 '{state}' が記録されているため、閉じたままにします。", this);
                return;
            }

            if (!_bound.RestoreOpen())
            {
                Debug.LogWarning($"{PersistentObject.LogTag} 扉 '{name}' を開いた状態に戻せませんでした。", this);
            }
        }
    }
}
