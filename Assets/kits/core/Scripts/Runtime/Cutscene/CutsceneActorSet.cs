using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // シーンの CutsceneActor を Id で集めて CutscenePlayback に渡し、同じ Id の重なりを知らせる。
    public sealed class CutsceneActorSet : ICutsceneActors
    {
        private readonly List<CutsceneActor> _duplicates = new List<CutsceneActor>();
        private readonly HashSet<string> _reportedDuplicates = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _reportedMotions = new HashSet<string>(StringComparer.Ordinal);
        private Dictionary<string, CutsceneActor> _actors;

        public bool IsCollected => _actors != null;

        public int Count => _actors != null ? _actors.Count : 0;

        public void Collect()
        {
            _duplicates.Clear();
            var actors = CutsceneActor.CollectById(_duplicates);
            foreach (var duplicate in _duplicates)
            {
                if (_reportedDuplicates.Add(duplicate.ActorId))
                {
                    Debug.LogWarning(CutsceneLog.DuplicateActor(duplicate.ActorId, actors[duplicate.ActorId].name, duplicate.name), duplicate);
                }
            }

            _duplicates.Clear();
            _actors = actors;
        }

        public void Clear()
        {
            _actors = null;
        }

        public void ForgetReported()
        {
            _reportedDuplicates.Clear();
            _reportedMotions.Clear();
        }

        public bool TryGetPose(string actorId, out CutsceneAnchorPose pose)
        {
            var actor = Find(actorId);
            if (actor != null)
            {
                pose = actor.Pose;
                return true;
            }

            pose = default;
            return false;
        }

        // 再生中に壊されたり隠されたりした役者は、置かずに飛ばす。
        public void Place(string actorId, CutsceneAnchorPose pose)
        {
            var actor = Find(actorId);
            if (actor != null)
            {
                actor.Place(pose);
            }
        }

        // 見つからない役者は、CutscenePlayback が MissingActorIds で知らせるので、ここでは黙って飛ばす。
        public void Animate(string actorId, CutsceneActorMotion motion, float offsetSeconds, bool blend)
        {
            if (motion == null)
            {
                throw new ArgumentNullException(nameof(motion));
            }

            var actor = Find(actorId);
            if (actor == null)
            {
                return;
            }

            if (!actor.Animate(motion.State, motion.Layer, offsetSeconds, blend ? motion.FadeSeconds : 0f)
                && _reportedMotions.Add(actorId + "/" + motion.Layer + "/" + motion.State))
            {
                Debug.LogWarning(CutsceneLog.MotionRefused(actorId, motion.State, motion.Layer, actor.Animator != null), actor);
            }
        }

        private CutsceneActor Find(string actorId)
        {
            if (_actors != null
                && actorId != null
                && _actors.TryGetValue(actorId, out var actor)
                && actor != null
                && actor.gameObject.activeInHierarchy)
            {
                return actor;
            }

            return null;
        }
    }
}
