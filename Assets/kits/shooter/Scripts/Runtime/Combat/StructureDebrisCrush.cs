using System;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Shooter.Runtime
{
    // 撃った側の記録を DebrisSpawned を受けたその場で取るのは、CombatEvents.CurrentAttribution が壊した処理の途中にしか入っていないため。
    // 同期で出た破片に DebrisCrusher を付けないのは、ダメージを権威側だけが計算するため。
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DestructibleStructure))]
    public sealed class StructureDebrisCrush : MonoBehaviour
    {
        [SerializeField, Tooltip("弾や爆発で壊したときの破片が、キャラクターに当たるとダメージを与えるか")]
        private bool _crushEnabled;

        [SerializeField, Min(0f), Tooltip("破片がこれ以下の速さ (m/s) で当たってもダメージを与えない")]
        private float _crushMinSpeed = DebrisCrushDamage.DefaultMinSpeed;

        [SerializeField, Min(0f), Tooltip("破片の運動量 1 kg·m/s あたりのダメージ")]
        private float _crushDamagePerMomentum = DebrisCrushDamage.DefaultDamagePerMomentum;

        [SerializeField, Min(0), Tooltip("破片 1 つが 1 回に与えるダメージの上限")]
        private int _crushMaxDamage = DebrisCrushDamage.DefaultMaxDamage;

        private DestructibleStructure _structure;
        private DestructibleStructure _subscribed;

        // 1 回壊すと破片がいくつも出るので、不正な設定のエラーは設定が変わるまで 1 度だけ出す。
        private bool _reportedInvalid;

        public DestructibleStructure Structure
        {
            get
            {
                if (_structure == null)
                {
                    _structure = GetComponent<DestructibleStructure>();
                }

                return _structure;
            }
        }

        public bool CrushEnabled
        {
            get => _crushEnabled;
            set => _crushEnabled = value;
        }

        public DebrisCrushDamage CrushDamage
        {
            get => new DebrisCrushDamage(_crushMinSpeed, _crushDamagePerMomentum, _crushMaxDamage);
            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(value));
                }

                _crushMinSpeed = value.MinSpeed;
                _crushDamagePerMomentum = value.DamagePerMomentum;
                _crushMaxDamage = value.MaxDamage;
                _reportedInvalid = false;
            }
        }

        private void OnEnable()
        {
            var structure = Structure;
            if (_subscribed == structure)
            {
                return;
            }

            Unsubscribe();
            if (structure != null)
            {
                structure.DebrisSpawned += OnDebrisSpawned;
                _subscribed = structure;
            }
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnValidate()
        {
            _reportedInvalid = false;
        }

        private void Unsubscribe()
        {
            if (_subscribed != null)
            {
                _subscribed.DebrisSpawned -= OnDebrisSpawned;
            }

            _subscribed = null;
        }

        private void OnDebrisSpawned(GameObject debris, DebrisSpawnKind kind)
        {
            if (debris == null)
            {
                return;
            }

            debris.TryGetComponent<DebrisCrusher>(out var crusher);
            if (kind == DebrisSpawnKind.Synced || !_crushEnabled || !TryGetDamage(out var damage))
            {
                if (crusher != null)
                {
                    crusher.Clear();
                }

                return;
            }

            if (crusher == null)
            {
                crusher = debris.AddComponent<DebrisCrusher>();
            }

            crusher.Initialize(damage, CombatEvents.CurrentAttribution, name);
        }

        private bool TryGetDamage(out DebrisCrushDamage damage)
        {
            try
            {
                damage = CrushDamage;
                return true;
            }
            catch (ArgumentOutOfRangeException e)
            {
                // 撃った側を止めないよう、破片を見た目だけにして続ける。
                if (!_reportedInvalid)
                {
                    _reportedInvalid = true;
                    Debug.LogError($"{DestructibleStructure.LogTag} StructureDebrisCrush '{name}' の破片のダメージの設定が不正です: {e.Message}", this);
                }

                damage = null;
                return false;
            }
        }
    }
}
