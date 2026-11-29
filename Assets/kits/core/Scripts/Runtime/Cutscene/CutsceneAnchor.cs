using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // ショットが撮る位置と見る先の目印。CutscenePlayer はこれの Id だけを見て、GameObject の名前は見ない。
    [DisallowMultipleComponent]
    public sealed class CutsceneAnchor : MonoBehaviour
    {
        [SerializeField, Tooltip("カットの JSON のショットが from / lookAt で書く目印の Id")]
        private string _anchorId;

        public string AnchorId
        {
            get => _anchorId;
            set => _anchorId = value;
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

        public static CutsceneAnchor Mark(GameObject target, string anchorId)
        {
            var anchor = target.GetComponent<CutsceneAnchor>();
            if (anchor == null)
            {
                anchor = target.AddComponent<CutsceneAnchor>();
            }

            anchor.AnchorId = anchorId;
            return anchor;
        }

        // Edit Mode では OnEnable が走らず登録の表を持てないので、引くたびにシーンから集める。
        // 同じ Id が 2 つあると、どちらを撮るかがシーンから集めた順で変わってしまうので、残さなかった方を duplicates に返して書き間違いを示させる。
        public static Dictionary<string, CutsceneAnchor> CollectById(List<CutsceneAnchor> duplicates = null)
        {
            var byId = new Dictionary<string, CutsceneAnchor>(System.StringComparer.Ordinal);
            foreach (var anchor in FindObjectsByType<CutsceneAnchor>(FindObjectsInactive.Exclude))
            {
                if (string.IsNullOrEmpty(anchor.AnchorId))
                {
                    continue;
                }

                if (byId.ContainsKey(anchor.AnchorId))
                {
                    duplicates?.Add(anchor);
                    continue;
                }

                byId.Add(anchor.AnchorId, anchor);
            }

            return byId;
        }

        public static CutsceneAnchor Find(string anchorId)
        {
            if (string.IsNullOrEmpty(anchorId))
            {
                return null;
            }

            return CollectById().TryGetValue(anchorId, out var anchor) ? anchor : null;
        }
    }
}
