using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class FacePartsSpec
    {
        public const float DefaultCellHysteresis = 4f;

        public const string EyesId = "eyes";
        public const string NoseId = "nose";
        public const string MouthId = "mouth";

        // 横を向くほど鼻と口を頬の側へ寄せ、真横で横顔のコマに替える、アニメの顔によくある崩しを既定にする。
        public static IReadOnlyList<FacePartSpec> DefaultParts { get; } = new[]
        {
            new FacePartSpec(
                EyesId,
                mirror: true,
                pitch: new[] { new FaceCurveKey(-60f, y: -0.01f), new FaceCurveKey(60f, y: 0.01f) }),
            new FacePartSpec(
                NoseId,
                mirror: true,
                yaw: new[] { new FaceCurveKey(0f), new FaceCurveKey(90f, x: 0.04f) },
                cells: new[] { new FacePartCell(0f, 0), new FacePartCell(45f, 1) }),
            new FacePartSpec(
                MouthId,
                mirror: true,
                yaw: new[] { new FaceCurveKey(0f), new FaceCurveKey(90f, x: 0.06f) },
                pitch: new[] { new FaceCurveKey(-60f, y: -0.02f), new FaceCurveKey(60f, y: 0.02f) },
                cells: new[] { new FacePartCell(0f, 0), new FacePartCell(70f, 1) }),
        };

        public static FacePartsSpec Default { get; } = new FacePartsSpec();

        public FacePartsSpec(float cellHysteresis = DefaultCellHysteresis, IReadOnlyList<FacePartSpec> parts = null)
        {
            CellHysteresis = SpecGuard.NonNegativeFinite(cellHysteresis, nameof(cellHysteresis));
            Parts = SpecLists.UniqueById(parts ?? DefaultParts, p => p.Id, nameof(parts));
        }

        // コマの境目で、替える前のコマに留まる角度の幅 (度)。
        public float CellHysteresis { get; }

        public IReadOnlyList<FacePartSpec> Parts { get; }

        public FacePartSpec Find(string id)
        {
            return SpecLists.FindById(Parts, p => p.Id, id);
        }
    }
}
