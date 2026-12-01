using GameKit.Cloth;
using UnityEngine;

namespace Shooter.Runtime
{
    // ほかの人の縄も見えるよう、GrappleAimPublisher と違って手元のプレイヤーに限らず Bot にも描く。
    // Rope の LateUpdate より後に端を渡すと縄が 1 フレーム遅れて付いてくるので、先に走らせる。
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AbilityHost))]
    [DefaultExecutionOrder(ExecutionOrder)]
    public sealed class GrappleRopePresenter : MonoBehaviour
    {
        public const int ExecutionOrder = -100;

        [SerializeField, Tooltip("縄を描く Rope。空なら最初に縄を出すときに子に作る")]
        private Rope _rope;

        private AbilityHost _host;
        private bool _showing;

        public AbilityHost Host
        {
            get
            {
                if (_host == null)
                {
                    _host = GetComponent<AbilityHost>();
                }

                return _host;
            }
        }

        public Rope Rope
        {
            get => _rope;
            set
            {
                if (_rope == value)
                {
                    return;
                }

                HideRope();
                _rope = value;
            }
        }

        public bool IsShowing => _showing;

        // 能力の Tick (AbilityHost.Update) で離した後の状態を描くよう、LateUpdate で読む。
        private void LateUpdate()
        {
            Step();
        }

        private void OnDisable()
        {
            HideRope();
        }

        // Edit Mode のテストや smoke からも進められるよう、縄を出したかを返す。
        public bool Step()
        {
            if (!TryFindAttached(out var grapple, out var definition) || definition.RopeSetting == null)
            {
                HideRope();
                return false;
            }

            var rope = EnsureRope();
            if (rope.Setting != definition.RopeSetting)
            {
                rope.Setting = definition.RopeSetting;
            }

            rope.Show(HandPosition(definition), grapple.Anchor);
            _showing = true;
            return true;
        }

        public Vector3 HandPosition(GrappleAbilityDefinition definition)
        {
            var offset = definition != null ? definition.HandOffset : GrappleAbilityDefinition.DefaultHandOffset;
            return transform.TransformPoint(offset);
        }

        private bool TryFindAttached(out GrappleAbility grapple, out GrappleAbilityDefinition definition)
        {
            grapple = null;
            definition = null;
            var host = Host;
            if (host == null)
            {
                return false;
            }

            for (var i = 0; i < AbilityHost.SlotCount; i++)
            {
                if (host.Ability(i) is GrappleAbility candidate && candidate.IsAttached && host.Definition(i) is GrappleAbilityDefinition source)
                {
                    grapple = candidate;
                    definition = source;
                    return true;
                }
            }

            return false;
        }

        private Rope EnsureRope()
        {
            if (_rope != null)
            {
                return _rope;
            }

            var holder = new GameObject(nameof(GrappleRopePresenter) + ".Rope");
            holder.transform.SetParent(transform, false);
            _rope = holder.AddComponent<Rope>();

            // 作ったばかりの LineRenderer は既定の 2 点を持つので、縄を一度進めるまでは描かせない。
            _rope.Line.enabled = false;
            return _rope;
        }

        private void HideRope()
        {
            if (!_showing)
            {
                return;
            }

            _showing = false;
            if (_rope != null)
            {
                _rope.Hide();
            }
        }
    }
}
