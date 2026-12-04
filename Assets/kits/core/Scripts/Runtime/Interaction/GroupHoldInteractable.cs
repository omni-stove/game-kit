using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    // 範囲は Collider.ClosestPoint で測るので、それが使える形 (箱・球・カプセル・凸のメッシュ) の isTrigger の Collider に限る。
    // 人数・秒数・欠けたときに戻すかを Inspector に持たないのは、同じ物を複数置いたときに値がアセットとずれないようにするため。
    [DisallowMultipleComponent]
    public sealed class GroupHoldInteractable : MonoBehaviour
    {
        public const string LogTag = GroupHoldLog.Tag;

        // 足元の位置が床に置いたトリガーの下の面にちょうど乗っても、浮動小数の誤差で外と判定しない程度の幅。
        private const float RangeToleranceMeters = 0.05f;

        [SerializeField, Tooltip("人数・秒数・欠けたときに戻すか・押す入力を読むアセット。空なら既定の値を使う")]
        private GroupHoldDefinition _definition;

        // Unity は interface の欄を直列化できないので MonoBehaviour で持ち、IGroupHoldPresserResolver かどうかは使うときに確かめる。
        [SerializeField, Tooltip("トリガーに入った Collider が、この端末の入力で押す人かを決める IGroupHoldPresserResolver を満たすコンポーネント。空ならこの GameObject から探す")]
        private MonoBehaviour _presserResolver;

        private static readonly List<Collider> _colliderBuffer = new List<Collider>();

        private readonly Dictionary<Collider, GameObject> _pressersInside = new Dictionary<Collider, GameObject>();
        private readonly HashSet<GameObject> _directHolders = new HashSet<GameObject>();
        private readonly HashSet<GameObject> _holders = new HashSet<GameObject>();
        private readonly List<Collider> _staleColliders = new List<Collider>();
        private readonly List<GameObject> _staleHolders = new List<GameObject>();

        private GroupHold _hold;
        // シーンに置いたまま再コンパイルすると、Unity が private の値も保存し直し、null の InputAction を空のアクションとして戻してしまう (再生でシーンを読み直さないので、そのまま使われる)。
        [NonSerialized]
        private InputAction _interactAction;
        private bool _enabledInteractAction;
        private bool _started;
        private int _loggedHoldingCount;

        public event Action<GroupHoldInteractable> Completed;

        public GroupHoldDefinition Definition => _definition;

        public GroupHoldSpec Spec => Hold.Spec;

        public int RequiredCount => Hold.Spec.RequiredCount;

        public float HoldSeconds => Hold.Spec.HoldSeconds;

        public int HoldingCount => Hold.HoldingCount;

        public float ElapsedSeconds => Hold.ElapsedSeconds;

        public float Progress => Hold.Progress;

        public bool IsRunning => Hold.IsRunning;

        public bool IsCompleted => Hold.IsCompleted;

        public bool OffersInteract => !Hold.IsCompleted && _pressersInside.Count > 0;

        public string InteractActionPath => _definition != null ? _definition.InteractActionPath : GroupHoldDefinition.DefaultInteractActionPath;

        public InputAction InteractAction => _interactAction;

        public IGroupHoldPresserResolver PresserResolver
        {
            get => _presserResolver as IGroupHoldPresserResolver;
            set
            {
                if (value == null)
                {
                    _presserResolver = null;
                    return;
                }

                if (!(value is MonoBehaviour behaviour))
                {
                    throw new ArgumentException("the presser resolver must be a MonoBehaviour so that the scene can keep the reference", nameof(value));
                }

                _presserResolver = behaviour;
            }
        }

        private GroupHold Hold => _hold ??= new GroupHold(CreateSpec());

        private void Start()
        {
            if (!HasTriggerCollider())
            {
                Debug.LogError($"{LogTag} '{name}' に isTrigger の Collider がありません。", this);
                enabled = false;
                return;
            }

            try
            {
                _ = Hold;
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"{LogTag} '{name}' の設定が不正です: {e.Message}", this);
                enabled = false;
                return;
            }

            if (_presserResolver != null && !(_presserResolver is IGroupHoldPresserResolver))
            {
                Debug.LogError(
                    $"{LogTag} '{name}' の押す人の判定 '{_presserResolver.name}' ({_presserResolver.GetType().Name}) が IGroupHoldPresserResolver を満たしません。入力では押せません。",
                    this);
            }
            else if (FindPresserResolver() == null)
            {
                Debug.LogWarning($"{LogTag} '{name}' に IGroupHoldPresserResolver がありません。入力では押せず、BeginHold だけで数えます。", this);
            }

            _started = true;
            // 入力が無くても BeginHold で押せるので、止めずに続ける。
            ResolveAction();
        }

        private void OnEnable()
        {
            // Start より前の最初の OnEnable ではまだ解決していないので、Start で有効にする。
            if (_interactAction != null)
            {
                EnableAction();
            }
        }

        private void OnDisable()
        {
            DisableAction();
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            HandleEnter(other);
        }

        private void OnTriggerExit(Collider other)
        {
            HandleExit(other);
        }

        public void Configure(GroupHoldDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            var spec = definition.ToSpec();
            _definition = definition;
            ApplySpec(spec);
            if (_started)
            {
                ResolveAction();
            }
        }

        // アセットを作らずに値を差し替える口。アセットの押す入力は残す。
        public void Configure(GroupHoldSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            ApplySpec(spec);
        }

        public void ResetHold()
        {
            Hold.Reset();
            _loggedHoldingCount = 0;
            Debug.Log($"{LogTag} '{name}' reset", this);
        }

        public bool HandleEnter(Collider other)
        {
            var resolver = FindPresserResolver();
            if (other == null || resolver == null || !resolver.TryResolvePresser(other, out var presser) || presser == null)
            {
                return false;
            }

            _pressersInside[other] = presser;
            return true;
        }

        public void HandleExit(Collider other)
        {
            if (other != null)
            {
                _pressersInside.Remove(other);
            }
        }

        public bool BeginHold(GameObject holder)
        {
            if (holder == null)
            {
                throw new ArgumentNullException(nameof(holder));
            }

            if (Hold.IsCompleted)
            {
                return false;
            }

            if (!IsInRange(holder.transform.position))
            {
                Debug.Log($"{LogTag} '{name}' hold refused holder={holder.name} reason=out_of_range", this);
                return false;
            }

            if (_directHolders.Add(holder))
            {
                Debug.Log($"{LogTag} '{name}' hold begin holder={holder.name}", this);
            }

            return true;
        }

        public bool EndHold(GameObject holder)
        {
            if (holder == null || !_directHolders.Remove(holder))
            {
                return false;
            }

            Debug.Log($"{LogTag} '{name}' hold end holder={holder.name}", this);
            return true;
        }

        // BeginHold の人だけを見ると、入力で押している人の見た目 (手を扉へ出すなど) を合わせられない。
        public bool IsHeldBy(GameObject holder)
        {
            if (holder == null || (_hold != null && _hold.IsCompleted))
            {
                return false;
            }

            return _directHolders.Contains(holder) || (HeldInput.IsHeld(_interactAction) && _pressersInside.ContainsValue(holder));
        }

        // 押している人を results に入れ直す。押している人ごとに見た目を合わせる部品が、押す人を自分で数えずに済むようにする。
        public void GetHolders(List<GameObject> results)
        {
            if (results == null)
            {
                throw new ArgumentNullException(nameof(results));
            }

            results.Clear();
            if (_hold != null && _hold.IsCompleted)
            {
                return;
            }

            foreach (var holder in _directHolders)
            {
                if (holder != null)
                {
                    results.Add(holder);
                }
            }

            if (!HeldInput.IsHeld(_interactAction))
            {
                return;
            }

            foreach (var presser in _pressersInside.Values)
            {
                if (presser != null && !results.Contains(presser))
                {
                    results.Add(presser);
                }
            }
        }

        public bool IsInRange(Vector3 point)
        {
            GetComponents(_colliderBuffer);
            try
            {
                foreach (var collider in _colliderBuffer)
                {
                    if (collider.isTrigger
                        && collider.enabled
                        && (collider.ClosestPoint(point) - point).sqrMagnitude <= RangeToleranceMeters * RangeToleranceMeters)
                    {
                        return true;
                    }
                }

                return false;
            }
            finally
            {
                _colliderBuffer.Clear();
            }
        }

        public void Tick(float deltaSeconds)
        {
            var hold = Hold;
            if (hold.IsCompleted)
            {
                return;
            }

            CollectHolders();
            var count = _holders.Count;
            if (count != _loggedHoldingCount)
            {
                _loggedHoldingCount = count;
                Debug.Log($"{LogTag} '{name}' holding {count}/{hold.Spec.RequiredCount}", this);
            }

            switch (hold.Tick(count, deltaSeconds))
            {
                case GroupHoldStep.Started:
                    Debug.Log($"{LogTag} '{name}' started {GroupHoldLog.Describe(hold)}", this);
                    break;
                case GroupHoldStep.Interrupted:
                    Debug.Log($"{LogTag} '{name}' interrupted {GroupHoldLog.Describe(hold)}", this);
                    break;
                case GroupHoldStep.Completed:
                    Debug.Log($"{LogTag} '{name}' completed {GroupHoldLog.Describe(hold)}", this);
                    _directHolders.Clear();
                    Completed?.Invoke(this);
                    break;
            }
        }

        private void ApplySpec(GroupHoldSpec spec)
        {
            _hold = new GroupHold(spec);
            _loggedHoldingCount = 0;
        }

        private void CollectHolders()
        {
            _holders.Clear();

            // 無効にしたり壊したりした Collider には OnTriggerExit が来ないので、ここで外す。
            foreach (var pair in _pressersInside)
            {
                var collider = pair.Key;
                if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy || pair.Value == null)
                {
                    _staleColliders.Add(collider);
                }
            }

            foreach (var collider in _staleColliders)
            {
                _pressersInside.Remove(collider);
            }

            _staleColliders.Clear();

            if (HeldInput.IsHeld(_interactAction))
            {
                foreach (var presser in _pressersInside.Values)
                {
                    _holders.Add(presser);
                }
            }

            foreach (var holder in _directHolders)
            {
                if (holder == null || !holder.activeInHierarchy || !IsInRange(holder.transform.position))
                {
                    _staleHolders.Add(holder);
                }
            }

            foreach (var holder in _staleHolders)
            {
                _directHolders.Remove(holder);
                var holderName = holder == null ? "-" : holder.name;
                Debug.Log($"{LogTag} '{name}' hold end holder={holderName} reason=left", this);
            }

            _staleHolders.Clear();
            _holders.UnionWith(_directHolders);
        }

        // 配線した欄が IGroupHoldPresserResolver を満たさないときは GameObject から探さない。別の判定で黙って数えないため。
        private IGroupHoldPresserResolver FindPresserResolver()
        {
            if (_presserResolver != null)
            {
                return _presserResolver as IGroupHoldPresserResolver;
            }

            return GetComponent<IGroupHoldPresserResolver>();
        }

        private GroupHoldSpec CreateSpec()
        {
            return _definition != null ? _definition.ToSpec() : GroupHoldSpec.Default;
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

        private void ResolveAction()
        {
            DisableAction();
            _interactAction = null;

            var path = InteractActionPath;
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            var actions = InputSystem.actions;
            if (actions == null)
            {
                Debug.LogWarning(
                    $"{LogTag} プロジェクト全体の Input Actions が設定されていません (Project Settings > Input System Package)。入力では押せません。",
                    this);
                return;
            }

            var action = actions.FindAction(path);
            if (action == null)
            {
                Debug.LogWarning($"{LogTag} Input Actions '{actions.name}' に '{path}' がありません。入力では押せません。", this);
                return;
            }

            _interactAction = action;
            if (isActiveAndEnabled)
            {
                EnableAction();
            }
        }

        private void EnableAction()
        {
            // プロジェクト全体のアクションは他の部品と共有なので、自分が有効にしたときだけ後で無効に戻す。
            if (!_interactAction.enabled)
            {
                _interactAction.Enable();
                _enabledInteractAction = true;
            }
        }

        private void DisableAction()
        {
            if (_interactAction != null && _enabledInteractAction)
            {
                _interactAction.Disable();
            }

            _enabledInteractAction = false;
        }
    }
}
