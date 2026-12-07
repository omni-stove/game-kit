using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothDeformerTests
    {
        private const float Frame = 1f / 60f;
        private const float Tolerance = 1e-4f;
        private const int Segments = ClothTestMeshes.DefaultSkirtSegments;
        private const int Rings = ClothTestMeshes.DefaultSkirtRings;
        private const string PartId = "skirt";
        private const string LegId = "leg";

        private readonly List<Object> _created = new List<Object>();
        private readonly List<string> _warnings = new List<string>();
        private readonly List<ClothDeformer> _deformers = new List<ClothDeformer>();
        private ClothTestRig _rig;

        [SetUp]
        public void SetUp()
        {
            Application.logMessageReceived += Collect;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= Collect;

            // 編集中は OnDestroy が呼ばれないので、ソルバーの NativeArray をここで手放す。
            foreach (var deformer in _deformers)
            {
                if (deformer != null)
                {
                    deformer.Deactivate();
                }
            }

            _deformers.Clear();
            _rig?.Dispose();
            _rig = null;
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
            _warnings.Clear();
        }

        [Test]
        public void TheHemTrailsTheBoneWhileTheWaistStaysOnIt()
        {
            const float stepPerFrame = 0.06f;
            const int movingFrames = 5;
            const float shift = stepPerFrame * movingFrames;
            // 形へ戻す力を既定より弱め、裾の遅れを数フレームで確かめられる大きさにする。
            var deformer = Deformer(CookedSkirt(shapeCompliance: 0.01f));
            Assert.That(deformer.Activate(), Is.True);
            Run(deformer, 30);
            var rest = deformer.DeformedMesh.vertices;
            var restHem = AverageHemX(rest);

            for (var frame = 0; frame < movingFrames; frame++)
            {
                _rig.Bones[0].position += new Vector3(stepPerFrame, 0f, 0f);
                deformer.Advance(Frame);
            }

            var moved = deformer.DeformedMesh.vertices;
            var hemShift = AverageHemX(moved) - restHem;
            Assert.That(hemShift, Is.GreaterThan(shift - ClothMotionSpec.DefaultMaxDistance - 0.01f), "the hem follows the bone");
            Assert.That(hemShift, Is.LessThan(shift - 0.01f), "the hem lags behind the bone");

            var source = _rig.Mesh.vertices;
            for (var column = 0; column <= Segments; column++)
            {
                var vertex = ClothTestMeshes.VertexIndex(0, column, Segments);
                var expected = source[vertex] + new Vector3(shift, 0f, 0f);
                Assert.That(Vector3.Distance(moved[vertex], expected), Is.LessThan(Tolerance), $"waist vertex {vertex}");
            }
        }

        [Test]
        public void ASettingWithoutCookedDataDrawsTheSkinnedMeshAsItIs()
        {
            var setting = SkirtSetting();
            var deformer = Deformer(setting);

            Assert.That(deformer.Activate(), Is.False);
            Assert.That(deformer.Activate(), Is.False);
            deformer.Advance(Frame);

            Assert.That(deformer.IsSimulating, Is.False);
            Assert.That(deformer.DeformedMesh, Is.Null);
            Assert.That(deformer.ClothRenderer, Is.Null);
            Assert.That(_rig.Renderer.forceRenderingOff, Is.False);
            Assert.That(_rig.Root.GetComponentsInChildren<MeshRenderer>(true), Is.Empty);
            Assert.That(_warnings, Has.Count.EqualTo(1));
            Assert.That(_warnings[0], Does.StartWith(ClothDeformer.LogTag));
        }

        [Test]
        public void ASettingCookedForAnotherMeshDrawsTheSkinnedMeshAsItIs()
        {
            _rig = ClothTestMeshes.CreateRig(ClothTestMeshes.CreatePlane());
            var deformer = Deformer(CookedSkirt());

            Assert.That(deformer.Activate(), Is.False);

            Assert.That(_rig.Renderer.forceRenderingOff, Is.False);
            Assert.That(_warnings, Has.Count.EqualTo(1));
            Assert.That(_warnings[0], Does.StartWith(ClothDeformer.LogTag));
        }

        [Test]
        public void TheClothDrawsInPlaceOfTheSkinnedMeshWithItsMaterials()
        {
            var material = Track(new Material(Shader.Find("Hidden/InternalErrorShader")) { name = "Skirt" });
            var deformer = Deformer(CookedSkirt());
            _rig.Renderer.sharedMaterial = material;
            _rig.Renderer.localBounds = _rig.Mesh.bounds;

            Assert.That(deformer.Activate(), Is.True);
            deformer.Advance(Frame);

            Assert.That(deformer.IsSimulating, Is.True);
            Assert.That(_rig.Renderer.forceRenderingOff, Is.True);
            Assert.That(deformer.ClothRenderer.sharedMaterials, Is.EqualTo(new[] { material }));
            Assert.That(deformer.ClothRenderer.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(deformer.DeformedMesh));
            Assert.That(deformer.DeformedMesh, Is.Not.SameAs(_rig.Mesh));
            Assert.That(deformer.ClothRenderer.bounds.Contains(_rig.Mesh.vertices[ClothTestMeshes.VertexIndex(Rings, 0, Segments)]), Is.True);
            Assert.That(_warnings, Is.Empty);
        }

        [Test]
        public void DeactivatingGoesBackToTheSkinnedMesh()
        {
            var deformer = Deformer(CookedSkirt());
            Assert.That(deformer.Activate(), Is.True);
            deformer.Advance(Frame);

            deformer.Deactivate();

            Assert.That(deformer.IsSimulating, Is.False);
            Assert.That(deformer.DeformedMesh, Is.Null);
            Assert.That(_rig.Renderer.forceRenderingOff, Is.False);
            Assert.That(_rig.Root.GetComponentsInChildren<MeshRenderer>(true), Is.Empty);
            Assert.DoesNotThrow(() => deformer.Advance(Frame));
        }

        [Test]
        public void TheClothStaysOutOfTheColliderNamedByItsId()
        {
            var deformer = Deformer(CookedSkirt(LegId));
            var leg = Leg(LegId);

            Assert.That(deformer.Activate(), Is.True);
            Run(deformer, 20);

            var center = leg.GetWorldShape().Start;
            var reach = leg.Radius + ClothCollisionSpec.DefaultThickness;
            foreach (var vertex in deformer.DeformedMesh.vertices)
            {
                Assert.That(Vector3.Distance(vertex, center), Is.GreaterThanOrEqualTo(reach - Tolerance));
            }
        }

        [Test]
        public void AColliderWithAnotherIdIsIgnored()
        {
            var deformer = Deformer(CookedSkirt(LegId));
            var arm = Leg("arm");

            Assert.That(deformer.Activate(), Is.True);
            Run(deformer, 20);

            var center = arm.GetWorldShape().Start;
            var inside = 0;
            foreach (var vertex in deformer.DeformedMesh.vertices)
            {
                if (Vector3.Distance(vertex, center) < arm.Radius)
                {
                    inside++;
                }
            }

            Assert.That(inside, Is.GreaterThan(0));
        }

        [Test]
        public void AColliderWithTheSameIdOnAnotherCharacterIsIgnored()
        {
            var deformer = Deformer(CookedSkirt(LegId));
            var other = OtherCharacter();
            var otherLeg = Leg(LegId, other);

            Assert.That(deformer.Activate(), Is.True);
            Run(deformer, 20);

            Assert.That(CountInside(deformer, otherLeg), Is.GreaterThan(0));
            Assert.That(_warnings, Has.Count.EqualTo(1));
            Assert.That(_warnings[0], Does.Contain(LegId));
        }

        [Test]
        public void TheCharacterRootSetByHandIsWhereTheCollidersAreFound()
        {
            var deformer = Deformer(CookedSkirt(LegId));
            var other = OtherCharacter();
            var otherLeg = Leg(LegId, other);
            deformer.CharacterRoot = other.Root.transform;

            Assert.That(deformer.Activate(), Is.True);
            Run(deformer, 20);

            Assert.That(CountInside(deformer, otherLeg), Is.EqualTo(0));
            Assert.That(_warnings, Is.Empty);
        }

        [Test]
        public void TheParentAnimatorIsTheCharacterRootWhenNoneIsSet()
        {
            var group = Track(new GameObject("Characters"));
            var character = new GameObject("Character");
            character.transform.SetParent(group.transform, false);
            character.AddComponent<Animator>();
            var child = new GameObject("Child");
            child.transform.SetParent(character.transform, false);

            Assert.That(ClothCollider.CharacterRootOf(child.transform), Is.SameAs(character.transform));
            Assert.That(ClothCollider.CharacterRootOf(group.transform), Is.SameAs(group.transform));
        }

        [Test]
        public void TheBlendShapeWeightsOfTheSkinnedMeshMoveTheVerticesOutsideTheCloth()
        {
            var mesh = ClothTestMeshes.CreateSkirt();
            var lift = new Vector3[mesh.vertexCount];
            var higherLift = new Vector3[mesh.vertexCount];
            for (var vertex = 0; vertex < lift.Length; vertex++)
            {
                lift[vertex] = new Vector3(0f, 0.1f, 0f);
                higherLift[vertex] = new Vector3(0f, 0.3f, 0f);
            }

            mesh.AddBlendShapeFrame("lift", 50f, lift, null, null);
            mesh.AddBlendShapeFrame("lift", 100f, higherLift, null, null);
            _rig = ClothTestMeshes.CreateRig(mesh);
            var setting = Track(ScriptableObject.CreateInstance<ClothSetting>());
            setting.Mesh = mesh;
            var front = HalfSkirt("front", mesh, true);
            front.Collision.SelfCollision = false;
            setting.SetParts(new[] { front });
            ClothCooker.Cook(setting);
            var deformer = Deformer(setting);
            Assert.That(deformer.Activate(), Is.True);
            // 後ろ半分の裾の頂点は揺らす三角形に入らず、骨とブレンドシェイプだけで動く。
            var back = ClothTestMeshes.VertexIndex(Rings, Segments * 3 / 4, Segments);
            var rest = mesh.vertices[back];

            deformer.Advance(Frame);
            Assert.That(Vector3.Distance(deformer.DeformedMesh.vertices[back], rest), Is.LessThan(Tolerance));

            // 最初のフレームまでは 0 から伸ばし、その先は 2 つのフレームの間を取る。
            var expected = new[] { (25f, 0.05f), (50f, 0.1f), (75f, 0.2f), (100f, 0.3f), (0f, 0f) };
            foreach (var (weight, height) in expected)
            {
                _rig.Renderer.SetBlendShapeWeight(0, weight);
                deformer.Advance(Frame);
                var moved = deformer.DeformedMesh.vertices[back];
                Assert.That(Vector3.Distance(moved, rest + new Vector3(0f, height, 0f)), Is.LessThan(Tolerance), $"weight {weight}");
            }
        }

        [Test]
        public void HidingTheClothWhileItMovesIsKeptAfterDeactivating()
        {
            var deformer = Deformer(CookedSkirt());
            Assert.That(deformer.Activate(), Is.True);
            deformer.Advance(Frame);
            Assert.That(deformer.ForceRenderingOff, Is.False);
            Assert.That(deformer.ClothRenderer.forceRenderingOff, Is.False);

            deformer.ForceRenderingOff = true;

            Assert.That(deformer.ForceRenderingOff, Is.True);
            Assert.That(deformer.ClothRenderer.forceRenderingOff, Is.True);
            Assert.That(_rig.Renderer.forceRenderingOff, Is.True);
            deformer.Advance(Frame);
            Assert.That(deformer.ClothRenderer.forceRenderingOff, Is.True);

            deformer.Deactivate();

            Assert.That(_rig.Renderer.forceRenderingOff, Is.True);
            Assert.That(deformer.ForceRenderingOff, Is.True);
            deformer.ForceRenderingOff = false;
            Assert.That(_rig.Renderer.forceRenderingOff, Is.False);
        }

        [Test]
        public void ShowingTheSkinnedMeshWhileTheClothMovesShowsTheCloth()
        {
            var deformer = Deformer(CookedSkirt());
            _rig.Renderer.forceRenderingOff = true;
            Assert.That(deformer.Activate(), Is.True);
            deformer.Advance(Frame);
            Assert.That(deformer.ClothRenderer.forceRenderingOff, Is.True);

            _rig.Renderer.forceRenderingOff = false;
            deformer.Advance(Frame);

            Assert.That(deformer.ClothRenderer.forceRenderingOff, Is.False);
            Assert.That(deformer.ForceRenderingOff, Is.False);
            Assert.That(_rig.Renderer.forceRenderingOff, Is.True);

            deformer.Deactivate();

            Assert.That(_rig.Renderer.forceRenderingOff, Is.False);
        }

        [Test]
        public void StoppingRightAfterShowingTheSkinnedMeshLeavesItShown()
        {
            var deformer = Deformer(CookedSkirt());
            _rig.Renderer.forceRenderingOff = true;
            Assert.That(deformer.Activate(), Is.True);

            _rig.Renderer.forceRenderingOff = false;
            deformer.Deactivate();

            Assert.That(_rig.Renderer.forceRenderingOff, Is.False);
        }

        [Test]
        public void TheDefaultIsTheAsyncGpuSolver()
        {
            Assert.That(ClothDeformer.DefaultSolverKind, Is.EqualTo(ClothSolverKind.GpuAsync));
        }

        [TestCase(ClothSolverKind.Gpu)]
        [TestCase(ClothSolverKind.GpuAsync)]
        public void AGpuChoiceWithoutUsableShadersFallsBackToTheCpuSolverWithAWarning(ClothSolverKind kind)
        {
            var deformer = Deformer(CookedSkirt());
            deformer.SolverKind = kind;

            // 粒子の目標を出す kernel を持たない Compute Shader に差し替え、Compute Shader が使えない端末と同じく GPU を使えなくする。
            deformer.GpuShaders = new ClothGpuShaders { Skinning = new ClothGpuShaders().ResolveFollow() };

            Assert.That(deformer.Activate(), Is.True);
            Assert.That(deformer.ActiveSolverKind, Is.EqualTo(ClothSolverKind.Cpu));
            Assert.That(_warnings, Has.Count.EqualTo(1));
            Assert.That(_warnings[0], Does.StartWith(ClothDeformer.LogTag));

            Run(deformer, 2);
            Assert.That(deformer.IsSimulating, Is.True);
        }

        [Test]
        public void TheCpuChoiceReportsItsSolverAndParticleCount()
        {
            var setting = CookedSkirt();
            var deformer = Deformer(setting);

            Assert.That(deformer.ParticleCount, Is.EqualTo(0));
            Assert.That(deformer.Activate(), Is.True);

            Assert.That(deformer.ActiveSolverKind, Is.EqualTo(ClothSolverKind.Cpu));
            Assert.That(deformer.ParticleCount, Is.EqualTo(setting.FindCooked(PartId).ParticleCount));
            Assert.That(deformer.ParticleCount, Is.EqualTo(Segments * (Rings + 1)));

            deformer.Deactivate();
            Assert.That(deformer.ParticleCount, Is.EqualTo(0));
        }

        [TestCase(ClothSolverKind.Gpu)]
        [TestCase(ClothSolverKind.GpuAsync)]
        public void AGpuChoiceWritesALaggingHemIntoTheVertexBuffer(ClothSolverKind kind)
        {
            const float stepPerFrame = 0.06f;
            const int movingFrames = 5;
            const float shift = stepPerFrame * movingFrames;
            var setting = CookedSkirt(shapeCompliance: 0.01f);
            var deformer = Deformer(setting);
            deformer.SolverKind = kind;
            Assert.That(deformer.Activate(), Is.True);
            IgnoreUnlessOn(deformer, kind);

            Assert.That(deformer.ParticleCount, Is.EqualTo(setting.FindCooked(PartId).ParticleCount));
            Run(deformer, 30);
            var restHem = AverageHemX(ClothDeformedVertices.Read(deformer));

            for (var frame = 0; frame < movingFrames; frame++)
            {
                _rig.Bones[0].position += new Vector3(stepPerFrame, 0f, 0f);
                deformer.Advance(Frame);
            }

            var moved = ClothDeformedVertices.Read(deformer);
            var hemShift = AverageHemX(moved) - restHem;
            Assert.That(hemShift, Is.GreaterThan(shift - ClothMotionSpec.DefaultMaxDistance - 0.01f), "the hem follows the bone");
            Assert.That(hemShift, Is.LessThan(shift - 0.01f), "the hem lags behind the bone");

            var source = _rig.Mesh.vertices;
            for (var column = 0; column <= Segments; column++)
            {
                var vertex = ClothTestMeshes.VertexIndex(0, column, Segments);
                var expected = source[vertex] + new Vector3(shift, 0f, 0f);
                Assert.That(Vector3.Distance(moved[vertex], expected), Is.LessThan(ClothDeformedVertices.GpuTolerance), $"waist vertex {vertex}");
            }

            Assert.That(_warnings, Is.Empty);
        }

        [TestCase(ClothSolverKind.Gpu)]
        [TestCase(ClothSolverKind.GpuAsync)]
        public void AGpuClothKeepsItsShapeWhileTimeStands(ClothSolverKind kind)
        {
            var deformer = Deformer(CookedSkirt(shapeCompliance: 0.01f));
            deformer.SolverKind = kind;
            Assert.That(deformer.Activate(), Is.True);
            IgnoreUnlessOn(deformer, kind);
            Run(deformer, 10);
            _rig.Bones[0].position += new Vector3(0.1f, 0f, 0f);
            deformer.Advance(Frame);
            var before = ClothDeformedVertices.Read(deformer);

            _rig.Bones[0].position += new Vector3(0.1f, 0f, 0f);
            deformer.Advance(0f);
            var after = ClothDeformedVertices.Read(deformer);

            for (var vertex = 0; vertex < before.Length; vertex++)
            {
                Assert.That(after[vertex], Is.EqualTo(before[vertex]), $"vertex {vertex}");
            }
        }

        [Test]
        public void ASelfCollidingPartCookedWithTrianglesMovesWithoutWarnings()
        {
            var setting = SkirtSetting();
            setting.Parts[0].Collision.SelfCollision = true;
            ClothCooker.Cook(setting);
            var deformer = Deformer(setting);

            Assert.That(deformer.Activate(), Is.True);
            Run(deformer, 20);

            Assert.That(deformer.IsSimulating, Is.True);
            Assert.That(_warnings, Is.Empty);
            foreach (var vertex in deformer.DeformedMesh.vertices)
            {
                Assert.That(float.IsNaN(vertex.x) || float.IsNaN(vertex.y) || float.IsNaN(vertex.z), Is.False);
            }
        }

        [TestCase(ClothSolverKind.Cpu)]
        [TestCase(ClothSolverKind.Gpu)]
        [TestCase(ClothSolverKind.GpuAsync)]
        public void TwoSelfCollidingPartsSharingASeamDoNotPushEachOtherApart(ClothSolverKind kind)
        {
            var mesh = ClothTestMeshes.CreateSkirt();
            _rig = ClothTestMeshes.CreateRig(mesh);
            var setting = Track(ScriptableObject.CreateInstance<ClothSetting>());
            setting.Mesh = mesh;
            setting.SetParts(new[] { HalfSkirt("front", mesh, true), HalfSkirt("back", mesh, false) });
            ClothCooker.Cook(setting);
            var deformer = Deformer(setting);
            deformer.SolverKind = kind;

            Assert.That(deformer.Activate(), Is.True);
            IgnoreUnlessOn(deformer, kind);
            Assert.That(deformer.SolvesSelfCollision("front"), Is.True);
            Assert.That(deformer.SolvesSelfCollision("back"), Is.True);
            Run(deformer, 30);

            Assert.That(_warnings, Is.Empty);
            var source = mesh.vertices;
            var moved = ClothDeformedVertices.Read(deformer);
            for (var vertex = 0; vertex < moved.Length; vertex++)
            {
                // NaN は NUnit の比較でどの数よりも小さいとされ、下の距離の検査を通ってしまう。
                var v = moved[vertex];
                Assert.That(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z), Is.False, $"vertex {vertex}");
                // 縫い目の粒子は両方の部位にあり、焼いた形で重なっている。押し合えば揺れ幅を超えて離れる。
                Assert.That(Vector3.Distance(moved[vertex], source[vertex]), Is.LessThan(ClothMotionSpec.DefaultMaxDistance + 0.05f), $"vertex {vertex}");
            }
        }

        [TestCase(ClothSolverKind.Cpu)]
        [TestCase(ClothSolverKind.Gpu)]
        [TestCase(ClothSolverKind.GpuAsync)]
        public void ASelfCollidingPartSolvesSelfCollisionOnlyOutsideLightweightMode(ClothSolverKind kind)
        {
            var mesh = ClothTestMeshes.CreateSkirt();
            _rig = ClothTestMeshes.CreateRig(mesh);
            var setting = Track(ScriptableObject.CreateInstance<ClothSetting>());
            setting.Mesh = mesh;
            var front = HalfSkirt("front", mesh, true);
            var back = HalfSkirt("back", mesh, false);
            back.Lightweight = true;
            setting.SetParts(new[] { front, back });
            ClothCooker.Cook(setting);
            var deformer = Deformer(setting);
            deformer.SolverKind = kind;

            Assert.That(deformer.Activate(), Is.True);
            IgnoreUnlessOn(deformer, kind);
            Run(deformer, 10);

            Assert.That(deformer.SolvesSelfCollision("front"), Is.True);
            Assert.That(deformer.SolvesSelfCollision("back"), Is.False);
            Assert.That(deformer.SolvesSelfCollision("missing"), Is.False);
            Assert.That(_warnings, Is.Empty);
        }

        [TestCase(ClothSolverKind.Cpu)]
        [TestCase(ClothSolverKind.Gpu)]
        [TestCase(ClothSolverKind.GpuAsync)]
        public void TurningLightweightModeBackOnStopsTheSelfCollisionAfterActivatingAgain(ClothSolverKind kind)
        {
            var setting = SkirtSetting();
            setting.Parts[0].Collision.SelfCollision = true;
            ClothCooker.Cook(setting);
            var deformer = Deformer(setting);
            deformer.SolverKind = kind;
            Assert.That(deformer.Activate(), Is.True);
            IgnoreUnlessOn(deformer, kind);
            Run(deformer, 2);
            Assert.That(deformer.SolvesSelfCollision(PartId), Is.True);

            setting.Parts[0].Lightweight = true;
            Assert.That(deformer.Activate(), Is.True);
            Run(deformer, 2);

            Assert.That(deformer.ActiveSolverKind, Is.EqualTo(kind));
            Assert.That(deformer.SolvesSelfCollision(PartId), Is.False);
        }

        [Test]
        public void NoPartSolvesSelfCollisionWhileTheClothIsInactive()
        {
            var setting = SkirtSetting();
            setting.Parts[0].Collision.SelfCollision = true;
            ClothCooker.Cook(setting);
            var deformer = Deformer(setting);

            Assert.That(deformer.SolvesSelfCollision(PartId), Is.False);
            Assert.That(deformer.Activate(), Is.True);
            deformer.Deactivate();

            Assert.That(deformer.SolvesSelfCollision(PartId), Is.False);
            Assert.Throws<System.ArgumentNullException>(() => deformer.SolvesSelfCollision(null));
        }

        [Test]
        public void ASelfCollidingPartCookedWithoutTrianglesWarnsOnceAndStillMoves()
        {
            var setting = SkirtSetting();
            setting.Parts[0].Collision.SelfCollision = true;
            ClothCooker.Cook(setting);
            var cooked = setting.FindCooked(PartId);
            setting.SetCooked(new ClothCookedData(
                cooked.PartId,
                cooked.SourceVertexCount,
                new List<Vector3>(cooked.ParticlePositions).ToArray(),
                new List<BoneWeight>(cooked.ParticleSkinWeights).ToArray(),
                new List<float>(cooked.ParticlePinWeights).ToArray(),
                new List<ClothStretchConstraint>(cooked.StretchConstraints).ToArray(),
                new List<ClothBendConstraint>(cooked.BendConstraints).ToArray(),
                new List<int>(cooked.BoundVertices).ToArray(),
                new List<ClothVertexBinding>(cooked.VertexBindings).ToArray()));
            var deformer = Deformer(setting);

            Assert.That(deformer.Activate(), Is.True);
            Run(deformer, 2);

            Assert.That(deformer.IsSimulating, Is.True);
            Assert.That(_warnings, Has.Count.EqualTo(1));
            Assert.That(_warnings[0], Does.StartWith(ClothDeformer.LogTag));
        }

        // 揺れの確かめは CPU で行い、GPU で解く場合は GPU の試験で方式を選び直す。
        private ClothDeformer Deformer(ClothSetting setting)
        {
            var deformer = _rig.Root.AddComponent<ClothDeformer>();
            _deformers.Add(deformer);
            Assert.That(deformer.SolverKind, Is.EqualTo(ClothDeformer.DefaultSolverKind));
            deformer.SolverKind = ClothSolverKind.Cpu;
            deformer.Setting = setting;
            return deformer;
        }

        private static void IgnoreUnlessOn(ClothDeformer deformer, ClothSolverKind kind)
        {
            if (deformer.ActiveSolverKind != kind)
            {
                Assert.Ignore($"the {kind} cloth solver is unavailable here: {ClothGpuSolver.CheckAvailability()}");
            }
        }

        private ClothCollider Leg(string id)
        {
            return Leg(id, _rig);
        }

        // 同じプレハブを 2 体並べた場合と同じく、同じ骨と同じ Id を持つキャラクターを同じ位置に置く。
        private ClothTestRig OtherCharacter()
        {
            var other = ClothTestMeshes.CreateRig(ClothTestMeshes.CreateSkirt());
            Track(other.Root);
            Track(other.Mesh);
            return other;
        }

        private static int CountInside(ClothDeformer deformer, ClothCollider collider)
        {
            var center = collider.GetWorldShape().Start;
            var inside = 0;
            foreach (var vertex in deformer.DeformedMesh.vertices)
            {
                if (Vector3.Distance(vertex, center) < collider.Radius)
                {
                    inside++;
                }
            }

            return inside;
        }

        private static ClothCollider Leg(string id, ClothTestRig rig)
        {
            var collider = rig.Bones[1].gameObject.AddComponent<ClothCollider>();
            collider.Id = id;
            collider.Radius = 0.1f;
            collider.Center = new Vector3(0f, 0f, 0.32f);
            return collider;
        }

        private ClothSetting CookedSkirt(string colliderId = null, float shapeCompliance = ClothMotionSpec.DefaultShapeCompliance)
        {
            var setting = SkirtSetting(colliderId, shapeCompliance);
            ClothCooker.Cook(setting);
            return setting;
        }

        private ClothSetting SkirtSetting(string colliderId = null, float shapeCompliance = ClothMotionSpec.DefaultShapeCompliance)
        {
            var mesh = ClothTestMeshes.CreateSkirt();
            var pins = new float[mesh.vertexCount];
            for (var vertex = 0; vertex < pins.Length; vertex++)
            {
                pins[vertex] = vertex / (Segments + 1) == 0 ? ClothPart.FixedWeight : ClothPart.FreeWeight;
            }

            var part = new ClothPart(PartId);
            part.SetPinWeights(pins);
            part.Motion.ShapeCompliance = shapeCompliance;
            part.Collision.SetColliderIds(colliderId == null ? new string[0] : new[] { colliderId });
            var setting = Track(ScriptableObject.CreateInstance<ClothSetting>());
            setting.Mesh = mesh;
            setting.SetParts(new[] { part });
            if (_rig == null)
            {
                _rig = ClothTestMeshes.CreateRig(mesh);
            }
            else
            {
                Track(mesh);
            }

            return setting;
        }

        private static ClothPart HalfSkirt(string id, Mesh mesh, bool front)
        {
            var pins = new float[mesh.vertexCount];
            var simulated = new float[mesh.vertexCount];
            for (var vertex = 0; vertex < pins.Length; vertex++)
            {
                var column = vertex % (Segments + 1);
                pins[vertex] = vertex / (Segments + 1) == 0 ? ClothPart.FixedWeight : ClothPart.FreeWeight;
                var inFront = column <= Segments / 2;
                var inBack = column >= Segments / 2;
                simulated[vertex] = (front ? inFront : inBack) ? ClothPart.FreeWeight : ClothPart.FixedWeight;
            }

            var part = new ClothPart(id);
            part.SetPinWeights(pins);
            part.SetSimulationWeights(simulated);
            part.Collision.SelfCollision = true;
            return part;
        }

        private static float AverageHemX(Vector3[] vertices)
        {
            var sum = 0f;
            for (var column = 0; column <= Segments; column++)
            {
                sum += vertices[ClothTestMeshes.VertexIndex(Rings, column, Segments)].x;
            }

            return sum / (Segments + 1);
        }

        private static void Run(ClothDeformer deformer, int frames)
        {
            for (var frame = 0; frame < frames; frame++)
            {
                deformer.Advance(Frame);
            }
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }

        private void Collect(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Warning)
            {
                _warnings.Add(message);
            }
        }
    }
}
