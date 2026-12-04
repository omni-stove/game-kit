using GameKit.Runtime;
using UnityEngine;

namespace Shooter.Runtime
{
    // 一度きりの拾う物を拾ったことをセーブに残し、続きから始めたときに消えたままにする。Id は同じ GameObject の PersistentObject が持つ。
    // また出てくる拾う物は記録しない。読み直すと出たところから数え直すので、拾ったと残すと二度と出なくなるため。
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PersistentObject))]
    public sealed class PersistentPickupSpawnPoint : MonoBehaviour
    {
        public const string TakenState = "taken";

        [SerializeField, Tooltip("記録する拾う物の出る場所。空なら同じ GameObject のものを使う")]
        private PickupSpawnPoint _spawnPoint;

        private PersistentObject _persistent;
        private PickupSpawnPoint _bound;

        public PickupSpawnPoint SpawnPoint
        {
            get => _spawnPoint;
            set => _spawnPoint = value;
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
            var point = _spawnPoint != null ? _spawnPoint : GetComponent<PickupSpawnPoint>();
            if (point == null || _persistent == null)
            {
                Debug.LogError($"{PersistentObject.LogTag} '{name}' に記録する {nameof(PickupSpawnPoint)} がありません。SpawnPoint を配線してください。", this);
                return false;
            }

            _bound = point;
            _bound.Collected += OnCollected;
            _persistent.Restored += OnRestored;

            // 非アクティブで置かれ、戻した後で出てくる物は、戻した時にまだ結ばれていないので、出てきたここで当てる。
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
                _bound.Collected -= OnCollected;
            }

            if (_persistent != null)
            {
                _persistent.Restored -= OnRestored;
            }

            _bound = null;
        }

        private void OnCollected(PickupSpawnPoint point, PickupCollection collection)
        {
            if (point.Respawns)
            {
                return;
            }

            _persistent.SetState(TakenState);
        }

        // 出る場所ごと止めるのは、まだ出していなければ出さず、出していれば見た目 (子の Pickup) ごと隠すため。
        private void OnRestored(PersistentObject persistent, string state)
        {
            if (state != TakenState)
            {
                Debug.LogWarning($"{PersistentObject.LogTag} 拾う物 '{name}' に知らない状態 '{state}' が記録されているため、置いたままにします。", this);
                return;
            }

            _bound.gameObject.SetActive(false);
        }
    }
}
