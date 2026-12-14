using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // カットの moves が動かす役者。CutscenePlayer はこれの Id だけを見て、GameObject の名前は見ない。
    // CharacterController や Rigidbody の載った物は Transform を書いても物理の側に戻されることがあるので、カットの間はゲームの側で止めておく。
    [DisallowMultipleComponent]
    public sealed class CutsceneActor : MonoBehaviour
    {
        [SerializeField, Tooltip("カットの JSON の moves と motions が actorId で書く役者の Id")]
        private string _actorId;

        // カットが時間を止める (timeScaleReason が空でない) ときは、Animator の Update Mode を Unscaled Time にしないとモーションも止まる。
        [SerializeField, Tooltip("motions のステートへ移す Animator。空なら子から探す")]
        private Animator _animator;

        public string ActorId
        {
            get => _actorId;
            set => _actorId = value;
        }

        public Animator Animator
        {
            get
            {
                if (_animator == null)
                {
                    _animator = GetComponentInChildren<Animator>();
                }

                return _animator;
            }

            set => _animator = value;
        }

        // 向きは Transform の forward (+Z) を前、up (+Y) を上として渡す。
        public CutsceneAnchorPose Pose
        {
            get
            {
                var t = transform;
                var position = t.position;
                var rotation = t.rotation;
                return new CutsceneAnchorPose(
                    new System.Numerics.Vector3(position.x, position.y, position.z),
                    new System.Numerics.Quaternion(rotation.x, rotation.y, rotation.z, rotation.w));
            }
        }

        public static CutsceneActor Mark(GameObject target, string actorId)
        {
            var actor = target.GetComponent<CutsceneActor>();
            if (actor == null)
            {
                actor = target.AddComponent<CutsceneActor>();
            }

            actor.ActorId = actorId;
            return actor;
        }

        // Edit Mode では OnEnable が走らず登録の表を持てないので、引くたびにシーンから集める。
        // 同じ Id が 2 つあると、どちらを動かすかがシーンから集めた順で変わってしまうので、残さなかった方を duplicates に返して書き間違いを示させる。
        public static Dictionary<string, CutsceneActor> CollectById(List<CutsceneActor> duplicates = null)
        {
            var byId = new Dictionary<string, CutsceneActor>(System.StringComparer.Ordinal);
            foreach (var actor in FindObjectsByType<CutsceneActor>(FindObjectsInactive.Exclude))
            {
                if (string.IsNullOrEmpty(actor.ActorId))
                {
                    continue;
                }

                if (byId.ContainsKey(actor.ActorId))
                {
                    duplicates?.Add(actor);
                    continue;
                }

                byId.Add(actor.ActorId, actor);
            }

            return byId;
        }

        // Animator が無いか、そのレイヤーにステートが無ければ何もせず false を返す。
        public bool Animate(string state, int layer, float offsetSeconds, float fadeSeconds)
        {
            var animator = Animator;
            if (animator == null || animator.runtimeAnimatorController == null || layer >= animator.layerCount)
            {
                return false;
            }

            var hash = Animator.StringToHash(state);
            if (!animator.HasState(layer, hash))
            {
                return false;
            }

            if (fadeSeconds > 0f)
            {
                animator.CrossFadeInFixedTime(hash, fadeSeconds, layer, offsetSeconds);
            }
            else
            {
                animator.PlayInFixedTime(hash, layer, offsetSeconds);
            }

            return true;
        }

        public void Place(CutsceneAnchorPose pose)
        {
            var p = pose.Position;
            var r = pose.Rotation;
            transform.SetPositionAndRotation(new Vector3(p.X, p.Y, p.Z), new Quaternion(r.X, r.Y, r.Z, r.W));
        }
    }
}
