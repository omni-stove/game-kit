using GameKit.Runtime;
using UnityEngine;

namespace Shooter.Runtime
{
    // 倒した敵をセーブに残し、続きから始めたときに倒れたままにする。Id は同じ GameObject の PersistentObject が持つ。
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PersistentObject))]
    public sealed class PersistentDamageable : MonoBehaviour
    {
        public const string DefeatedState = "defeated";

        [SerializeField, Tooltip("記録する標的。空なら同じ GameObject のものを使う")]
        private Damageable _target;

        private PersistentObject _persistent;
        private Damageable _bound;

        public Damageable Target
        {
            get => _target;
            set => _target = value;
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
            var target = _target != null ? _target : GetComponent<Damageable>();
            if (target == null || _persistent == null)
            {
                Debug.LogError($"{PersistentObject.LogTag} '{name}' に記録する {nameof(Damageable)} がありません。Target を配線してください。", this);
                return false;
            }

            _bound = target;
            _bound.Died += OnDied;
            _persistent.Restored += OnRestored;

            // 非アクティブで置かれ、戻した後で出てくる敵 (ObjectiveReveal が出す敵) は、戻した時にまだ結ばれていないので、出てきたここで当てる。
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
                _bound.Died -= OnDied;
            }

            if (_persistent != null)
            {
                _persistent.Restored -= OnRestored;
            }

            _bound = null;
        }

        private void OnDied(Damageable target)
        {
            _persistent.SetState(DefeatedState);
        }

        // 倒し直さず (Died を出さず) に消すのは、倒した数を目標にもう一度数えさせないため。目標の進み具合はセーブの本体から戻る。
        // 非アクティブにするだけでなく壊すのは、目標が Active になると敵を出す ObjectiveReveal に、もう一度出されないようにするため。
        private void OnRestored(PersistentObject persistent, string state)
        {
            if (state != DefeatedState)
            {
                Debug.LogWarning($"{PersistentObject.LogTag} 標的 '{name}' に知らない状態 '{state}' が記録されているため、置いたままにします。", this);
                return;
            }

            var target = _bound.gameObject;
            target.SetActive(false);
            if (Application.isPlaying)
            {
                Destroy(target);
            }
        }
    }
}
