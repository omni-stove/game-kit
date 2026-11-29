using GameKit.Runtime;
using UnityEngine;

namespace Shooter.Runtime
{
    // core の GroupHoldInteractable はタグも KeySharing も知らないので、shooter のプレイヤーをタグで見分けることと、
    // 範囲にいる間に押す入力のキーを名乗ること (近接やリロードに同じキーの押下を譲らせる) をここでまとめて受け持つ。
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GroupHoldInteractable))]
    public sealed class PlayerGroupHoldPresser : MonoBehaviour, IGroupHoldPresserResolver
    {
        public const string DefaultPlayerTag = GameBootstrap.PlayerTag;

        [SerializeField, Tooltip("この端末の入力で押すプレイヤーとみなす Collider のタグ")]
        private string _playerTag = DefaultPlayerTag;

        private GroupHoldInteractable _interactable;
        // 押す入力のパスはアセットで替えられるので、名乗りを外すときに名乗った時のパスで外す。
        private string _claimedPath;

        public string PlayerTag
        {
            get => _playerTag;
            set => _playerTag = value;
        }

        public GroupHoldInteractable Interactable => _interactable != null ? _interactable : _interactable = GetComponent<GroupHoldInteractable>();

        public bool ClaimsInteract => _claimedPath != null;

        private void Update()
        {
            UpdateClaim();
        }

        private void OnDisable()
        {
            ReleaseClaim();
        }

        public bool TryResolvePresser(Collider other, out GameObject presser)
        {
            if (other == null || string.IsNullOrEmpty(_playerTag) || !other.CompareTag(_playerTag))
            {
                presser = null;
                return false;
            }

            // 1 人が複数の Collider を持っていても 1 人と数えるため、Rigidbody があればその持ち主でまとめる。
            presser = other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
            return true;
        }

        public void UpdateClaim()
        {
            var interactable = Interactable;
            var path = interactable != null ? interactable.InteractActionPath : null;
            if (interactable == null || !interactable.enabled || !interactable.OffersInteract || string.IsNullOrEmpty(path))
            {
                ReleaseClaim();
                return;
            }

            if (_claimedPath != null && _claimedPath != path)
            {
                ReleaseClaim();
            }

            KeySharing.Claim(path, this);
            _claimedPath = path;
        }

        private void ReleaseClaim()
        {
            if (_claimedPath == null)
            {
                return;
            }

            KeySharing.Release(_claimedPath, this);
            _claimedPath = null;
        }
    }
}
