using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameKit.Runtime;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Editor
{
    // キットのリグ (CharacterRigBuilder) のクリップを人型のモデルで流すための道具。モデルやクリップの置き場所は呼ぶ側が決める。
    public static class HumanoidRigTools
    {
        public const string LogTag = "[HumanoidRigTools]";

        // キットのリグの身長。カバーの姿勢と当たり判定はこの高さに合わせてある。
        public const float KitHeightMeters = 1.83f;

        public const float DefaultRetargetFrameRate = 30f;

        // 脛がこの角度より立っていれば、足で立っているとみなす。
        public const float DefaultStandingShinDegrees = 60f;

        public const int DefaultStepSamples = 60;

        // 腕のあとのマッスルは指を動かすが、キットのリグに指は無い。
        private const int BodyMuscleCount = 55;

        private static readonly string[] RootCurveNames = { "RootT.x", "RootT.y", "RootT.z", "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };

        // キットの前腕と脛は、人型のアバターが手と足の骨を求める所で終わる。
        private static readonly Vector3 HandOffset = new Vector3(0f, -0.28f, 0f);
        private static readonly Vector3 FootOffset = new Vector3(0f, -0.46f, 0f);

        private const string LeftHandBone = "LeftHand";
        private const string RightHandBone = "RightHand";

        private static readonly (string Human, string Bone)[] KitBones =
        {
            ("Hips", CharacterRigBuilder.HipsBone),
            ("Spine", CharacterRigBuilder.TorsoBone),
            ("Head", CharacterRigBuilder.HeadBone),
            ("LeftUpperArm", CharacterRigBuilder.LeftUpperArmBone),
            ("LeftLowerArm", CharacterRigBuilder.LeftForearmBone),
            ("LeftHand", LeftHandBone),
            ("RightUpperArm", CharacterRigBuilder.RightUpperArmBone),
            ("RightLowerArm", CharacterRigBuilder.RightForearmBone),
            ("RightHand", RightHandBone),
            ("LeftUpperLeg", CharacterRigBuilder.LeftThighBone),
            ("LeftLowerLeg", CharacterRigBuilder.LeftShinBone),
            ("LeftFoot", CharacterRigBuilder.LeftFootBone),
            ("RightUpperLeg", CharacterRigBuilder.RightThighBone),
            ("RightLowerLeg", CharacterRigBuilder.RightShinBone),
            ("RightFoot", CharacterRigBuilder.RightFootBone),
        };

        // キットのクリップをキットのリグで流し、その姿勢を人型のクリップとして clipPath に書く。
        // 立っている足はキットのリグに足首が無いので水平にし、脚と頭の比率が違うモデルでも毎フレーム床に着くよう高さをずらす。
        public static AnimationClip Retarget(
            AnimationClip source,
            GameObject model,
            string clipPath,
            GameObject kitRig = null,
            float frameRate = DefaultRetargetFrameRate,
            float standingShinDegrees = DefaultStandingShinDegrees)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            if (!(frameRate > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(frameRate), frameRate, "frameRate must be positive");
            }

            clipPath = SceneBuildHelpers.ValidateAssetPath(clipPath, ".anim");
            kitRig = kitRig != null ? kitRig : Load<GameObject>(CharacterRigBuilder.PrefabPath);
            var rig = Object.Instantiate(kitRig);
            var fitted = Object.Instantiate(model);
            Avatar avatar = null;
            HumanPoseHandler handler = null;
            HumanPoseHandler fittedHandler = null;
            try
            {
                rig.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var bones = AddEndBones(rig);
                avatar = BuildKitAvatar(rig, bones);
                handler = new HumanPoseHandler(avatar, rig.transform);
                fitted.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var animator = RequireHuman(fitted, model.name);
                fittedHandler = new HumanPoseHandler(animator.avatar, fitted.transform);
                Foot[] feet = { new Foot(animator, true, standingShinDegrees), new Foot(animator, false, standingShinDegrees) };

                var frames = Mathf.Max(1, Mathf.RoundToInt(source.length * frameRate));
                var muscles = new Keyframe[BodyMuscleCount][];
                for (var m = 0; m < BodyMuscleCount; m++)
                {
                    muscles[m] = new Keyframe[frames + 1];
                }

                var root = new Keyframe[RootCurveNames.Length][];
                for (var r = 0; r < root.Length; r++)
                {
                    root[r] = new Keyframe[frames + 1];
                }

                var pose = new HumanPose();
                var last = Quaternion.identity;
                for (var f = 0; f <= frames; f++)
                {
                    var time = source.length * f / frames;
                    source.SampleAnimation(rig, time);
                    handler.GetHumanPose(ref pose);
                    fittedHandler.SetHumanPose(ref pose);
                    foreach (var foot in feet)
                    {
                        foot.Level();
                    }

                    fittedHandler.GetHumanPose(ref pose);

                    // 曲げた脚は比率が違うと歩みごとに浮き沈みするので、フレームごとに合わせる。
                    pose.bodyPosition.y -= HeightRange(fitted).x / animator.humanScale;
                    for (var m = 0; m < BodyMuscleCount; m++)
                    {
                        muscles[m][f] = new Keyframe(time, pose.muscles[m]);
                    }

                    // q と -q は同じ回転だが、曲線は 0 を通って補間するので、前のキーに近い符号へそろえる。
                    var turn = pose.bodyRotation;
                    if (Quaternion.Dot(last, turn) < 0f)
                    {
                        turn = new Quaternion(-turn.x, -turn.y, -turn.z, -turn.w);
                    }

                    last = turn;
                    float[] values = { pose.bodyPosition.x, pose.bodyPosition.y, pose.bodyPosition.z, turn.x, turn.y, turn.z, turn.w };
                    for (var r = 0; r < root.Length; r++)
                    {
                        root[r][f] = new Keyframe(time, values[r]);
                    }
                }

                return SaveClip(source, clipPath, frameRate, muscles, root);
            }
            finally
            {
                handler?.Dispose();
                fittedHandler?.Dispose();
                Object.DestroyImmediate(avatar);
                Object.DestroyImmediate(fitted);
                Object.DestroyImmediate(rig);
            }
        }

        // 左足が右足より最も前に出る時点の、クリップの長さに対する割合。
        public static float StepPhase(AnimationClip clip, GameObject model, int samples = DefaultStepSamples)
        {
            if (clip == null)
            {
                throw new ArgumentNullException(nameof(clip));
            }

            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            if (samples < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(samples), samples, "samples must be at least 1");
            }

            var posed = Object.Instantiate(model);
            try
            {
                var animator = RequireHuman(posed, model.name);
                var best = float.NegativeInfinity;
                var phase = 0f;
                for (var i = 0; i < samples; i++)
                {
                    clip.SampleAnimation(posed, clip.length * i / samples);
                    var apart = animator.GetBoneTransform(HumanBodyBones.LeftFoot).position
                        - animator.GetBoneTransform(HumanBodyBones.RightFoot).position;
                    var ahead = Vector3.Dot(apart, posed.transform.forward);
                    if (ahead > best)
                    {
                        best = ahead;
                        phase = (float)i / samples;
                    }
                }

                return phase;
            }
            finally
            {
                Object.DestroyImmediate(posed);
            }
        }

        // 混ぜる歩きと走りの足の運びがずれると脚が絡んで見えるので、待機より後の子の cycleOffset を最初の動く子にそろえる。
        // clipFor は子のクリップを、実際に流すクリップ (Override Controller で差し替えたもの) に変える。
        public static void AlignSteps(AnimatorController controller, string stateName, GameObject model, Func<AnimationClip, AnimationClip> clipFor = null)
        {
            if (controller == null)
            {
                throw new ArgumentNullException(nameof(controller));
            }

            var state = controller.layers[0].stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == stateName);
            if (!(state?.motion is BlendTree tree))
            {
                throw new InvalidOperationException($"{LogTag} '{controller.name}' has no blend tree state '{stateName}'");
            }

            var children = tree.children;
            if (children.Length < 2)
            {
                return;
            }

            AnimationClip Played(int i)
            {
                var clip = (AnimationClip)children[i].motion;
                return clipFor != null ? clipFor(clip) ?? clip : clip;
            }

            var first = StepPhase(Played(1), model);
            for (var i = 1; i < children.Length; i++)
            {
                children[i].cycleOffset = Mathf.Repeat(StepPhase(Played(i), model) - first, 1f);
            }

            tree.children = children;
            EditorUtility.SetDirty(tree);
        }

        // 写しの .meta を残して上書きするので、写しへの参照は作り直しても切れない。
        public static AnimatorController CopyController(string sourcePath, string copyPath)
        {
            sourcePath = SceneBuildHelpers.ValidateAssetPath(sourcePath, ".controller");
            copyPath = SceneBuildHelpers.ValidateAssetPath(copyPath, ".controller");
            SceneBuildHelpers.EnsureFolder(Path.GetDirectoryName(copyPath)?.Replace('\\', '/'));
            File.Copy(Path.GetFullPath(sourcePath), Path.GetFullPath(copyPath), true);
            AssetDatabase.ImportAsset(copyPath, ImportAssetOptions.ForceUpdate);
            return Load<AnimatorController>(copyPath);
        }

        // Renderer.bounds は骨で回したバインドポーズの箱で、メッシュより大きいので、焼いた頂点で測る。
        public static Vector2 HeightRange(GameObject model)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            var range = new Vector2(float.PositiveInfinity, float.NegativeInfinity);
            var baked = new Mesh();
            try
            {
                foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    renderer.BakeMesh(baked, true);
                    foreach (var vertex in baked.vertices)
                    {
                        var y = renderer.transform.TransformPoint(vertex).y;
                        range = new Vector2(Mathf.Min(range.x, y), Mathf.Max(range.y, y));
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(baked);
            }

            if (float.IsInfinity(range.x))
            {
                throw new InvalidOperationException($"{LogTag} '{model.name}' has no skinned mesh to measure");
            }

            return range;
        }

        public static void ScaleToHeight(GameObject model, float heightMeters = KitHeightMeters)
        {
            if (!(heightMeters > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(heightMeters), heightMeters, "heightMeters must be positive");
            }

            var range = HeightRange(model);
            model.transform.localScale *= heightMeters / (range.y - range.x);
        }

        // 骨のパスと足首の高さだけを入れ、残りの調整値は呼ぶ側が決めたままにする。
        public static void FillFootPlacement(FootPlacementSettings settings, GameObject rig)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            if (rig == null)
            {
                throw new ArgumentNullException(nameof(rig));
            }

            // プレハブのアセットの Animator は、シーンに出すまで骨を引けない。
            var posed = Object.Instantiate(rig);
            try
            {
                var animator = RequireHuman(posed, rig.name);
                string PathOf(HumanBodyBones bone) => AnimationUtility.CalculateTransformPath(animator.GetBoneTransform(bone), posed.transform);
                var footHeight = animator.GetBoneTransform(HumanBodyBones.LeftFoot).position.y - HeightRange(posed).x;
                // FootPlacementSettings は負の足首の高さを実行時に拒むので、壊れた設定を保存する前に止める。
                if (footHeight < 0f)
                {
                    throw new InvalidOperationException($"{LogTag} '{rig.name}' skin ends above the left ankle (foot height {footHeight}); the skin must reach the feet");
                }

                settings.FootHeight = footHeight;
                settings.PelvisPath = PathOf(HumanBodyBones.Hips);
                settings.LeftUpperLegPath = PathOf(HumanBodyBones.LeftUpperLeg);
                settings.LeftLowerLegPath = PathOf(HumanBodyBones.LeftLowerLeg);
                settings.LeftFootPath = PathOf(HumanBodyBones.LeftFoot);
                settings.RightUpperLegPath = PathOf(HumanBodyBones.RightUpperLeg);
                settings.RightLowerLegPath = PathOf(HumanBodyBones.RightLowerLeg);
                settings.RightFootPath = PathOf(HumanBodyBones.RightFoot);
                EditorUtility.SetDirty(settings);
            }
            finally
            {
                Object.DestroyImmediate(posed);
            }
        }

        // キットのリグのプレハブに足りない、アバターが求める先端の骨を足し、名前ごとの Transform を返す。
        public static Dictionary<string, Transform> AddEndBones(GameObject rig)
        {
            AddEndBone(rig, CharacterRigBuilder.LeftForearmBone, LeftHandBone, HandOffset);
            AddEndBone(rig, CharacterRigBuilder.RightForearmBone, RightHandBone, HandOffset);
            AddEndBone(rig, CharacterRigBuilder.LeftShinBone, CharacterRigBuilder.LeftFootBone, FootOffset);
            AddEndBone(rig, CharacterRigBuilder.RightShinBone, CharacterRigBuilder.RightFootBone, FootOffset);
            var bones = new Dictionary<string, Transform>(StringComparer.Ordinal);
            foreach (var bone in rig.GetComponentsInChildren<Transform>(true))
            {
                bones[bone.name] = bone;
            }

            return bones;
        }

        // 呼んだ側が持ち主になり、要らなくなったら破棄する。骨は T ポーズに置き直す。
        public static Avatar BuildKitAvatar(GameObject rig, Dictionary<string, Transform> bones)
        {
            foreach (var pair in KitBones)
            {
                bones[pair.Bone].localRotation = Quaternion.identity;
            }

            // 人型のアバターは T ポーズから作るが、キットの腕は下へ垂れて休む。
            bones[CharacterRigBuilder.LeftUpperArmBone].localRotation = Quaternion.Euler(0f, 0f, -90f);
            bones[CharacterRigBuilder.RightUpperArmBone].localRotation = Quaternion.Euler(0f, 0f, 90f);

            var skeleton = new List<SkeletonBone> { Skeleton(rig.transform) };
            skeleton.AddRange(KitBones.Select(pair => Skeleton(bones[pair.Bone])));
            var description = new HumanDescription
            {
                human = KitBones.Select(pair => new HumanBone
                {
                    humanName = pair.Human,
                    boneName = pair.Bone,
                    limit = new HumanLimit { useDefaultValues = true },
                }).ToArray(),
                skeleton = skeleton.ToArray(),
                upperArmTwist = 0.5f,
                lowerArmTwist = 0.5f,
                upperLegTwist = 0.5f,
                lowerLegTwist = 0.5f,
                armStretch = 0.05f,
                legStretch = 0.05f,
            };
            var avatar = AvatarBuilder.BuildHumanAvatar(rig, description);
            if (avatar.isValid && avatar.isHuman)
            {
                return avatar;
            }

            Object.DestroyImmediate(avatar);
            throw new InvalidOperationException($"{LogTag} the kit's rig does not make a humanoid avatar");
        }

        private static void AddEndBone(GameObject rig, string parent, string name, Vector3 offset)
        {
            var parentBone = rig.transform.Find(CharacterRigBuilder.BonePath(parent));
            if (parentBone == null)
            {
                throw new InvalidOperationException($"{LogTag} '{rig.name}' has no bone '{CharacterRigBuilder.BonePath(parent)}'");
            }

            if (parentBone.Find(name) != null)
            {
                return;
            }

            var bone = new GameObject(name).transform;
            bone.SetParent(parentBone, false);
            bone.localPosition = offset;
        }

        private static AnimationClip SaveClip(AnimationClip source, string path, float frameRate, Keyframe[][] muscles, Keyframe[][] root)
        {
            SceneBuildHelpers.EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip { name = source.name };
                AssetDatabase.CreateAsset(clip, path);
            }

            clip.ClearCurves();
            clip.frameRate = frameRate;
            for (var m = 0; m < muscles.Length; m++)
            {
                SetCurve(clip, HumanTrait.MuscleName[m], muscles[m]);
            }

            for (var r = 0; r < root.Length; r++)
            {
                SetCurve(clip, RootCurveNames[r], root[r]);
            }

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = AnimationUtility.GetAnimationClipSettings(source).loopTime;

            // キャラクターコントローラーが体を動かすので、クリップ自身のルートの動きは姿勢に残す。
            settings.loopBlendOrientation = true;
            settings.loopBlendPositionY = true;
            settings.loopBlendPositionXZ = true;
            settings.keepOriginalOrientation = true;
            settings.keepOriginalPositionY = true;
            settings.keepOriginalPositionXZ = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static void SetCurve(AnimationClip clip, string property, Keyframe[] keys)
        {
            var curve = new AnimationCurve(keys);
            for (var k = 0; k < keys.Length; k++)
            {
                curve.SmoothTangents(k, 0f);
            }

            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), property), curve);
        }

        private static SkeletonBone Skeleton(Transform t) => new SkeletonBone
        {
            name = t.name,
            position = t.localPosition,
            rotation = t.localRotation,
            scale = t.localScale,
        };

        private static Animator RequireHuman(GameObject model, string name)
        {
            var animator = model.GetComponent<Animator>();
            return animator != null && animator.isHuman
                ? animator
                : throw new InvalidOperationException($"{LogTag} '{name}' has no humanoid Animator at its root");
        }

        private static T Load<T>(string path)
            where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new InvalidOperationException($"{LogTag} no {typeof(T).Name} at {path}");
        }

        private sealed class Foot
        {
            private readonly Transform _shin;
            private readonly Transform _foot;
            private readonly Quaternion _rest;
            private readonly float _standingShinDegrees;

            public Foot(Animator animator, bool left, float standingShinDegrees)
            {
                _shin = animator.GetBoneTransform(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                _foot = animator.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                _rest = _foot.rotation;
                _standingShinDegrees = standingShinDegrees;
            }

            // 上げた脚や横たわった脚は、クリップのままにする。
            public void Level()
            {
                if (Vector3.Angle(_shin.position - _foot.position, Vector3.up) > _standingShinDegrees)
                {
                    return;
                }

                var heading = Vector3.ProjectOnPlane(_foot.rotation * Quaternion.Inverse(_rest) * Vector3.forward, Vector3.up);
                if (heading.sqrMagnitude > 1e-4f)
                {
                    _foot.rotation = Quaternion.LookRotation(heading) * _rest;
                }
            }
        }
    }
}
