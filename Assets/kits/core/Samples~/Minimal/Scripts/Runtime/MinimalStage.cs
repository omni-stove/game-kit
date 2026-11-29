using System;
using System.Collections.Generic;
using GameKit.Runtime;
using UnityEngine;

namespace GameKit.Samples.Minimal
{
    // 当たり (Collider) を持たせないのは、当たりと位置の正本を MinimalGame (GameKit.World) の 1 か所にするため。
    public sealed class MinimalStage : MonoBehaviour
    {
        public const string StageName = "Stage";
        public const string FloorName = "Floor";
        public const string PlayerName = "Player";
        public const string TargetNamePrefix = "Target";
        public const string BodyName = "Body";

        // 仮の形 (StandInShapes) の色。差し替えたプレハブには付けない。
        public static readonly Color FloorColor = new Color(0.55f, 0.58f, 0.62f);
        public static readonly Color PlayerColor = new Color(0.2f, 0.55f, 0.95f);
        public static readonly Color TargetColor = new Color(0.95f, 0.45f, 0.2f);
        public static readonly Color FriendlyTargetColor = new Color(0.3f, 0.8f, 0.4f);

        [SerializeField]
        private Transform _floor;

        [SerializeField]
        private Transform _player;

        [SerializeField]
        private List<Transform> _targets = new List<Transform>();

        [SerializeField]
        private List<bool> _friendlyTargets = new List<bool>();

        public Transform Floor => _floor;

        public Transform Player => _player;

        public IReadOnlyList<Transform> Targets => _targets;

        public IReadOnlyList<bool> FriendlyTargets => _friendlyTargets;

        public static MinimalStage Create(MinimalSpec spec, MinimalLook look)
        {
            return Create(spec, look, null);
        }

        public static MinimalStage Create(MinimalSpec spec, MinimalLook look, IReadOnlyList<bool> friendly)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (friendly != null && friendly.Count != spec.TargetPositions.Count)
            {
                throw new ArgumentException("friendly must have one flag for each of the " + spec.TargetPositions.Count + " targets", nameof(friendly));
            }

            look ??= new MinimalLook();
            var material = look.Material.Asset;
            var root = new GameObject(StageName);
            var stage = root.AddComponent<MinimalStage>();

            stage._floor = Piece(FloorName, root.transform, look.Floor.Asset, parent =>
            {
                var body = StandInShapes.Box(BodyName, parent, ToUnity(spec.FloorHalfExtents * 2f), FloorColor, material);
                body.transform.localPosition = new Vector3(0f, -spec.FloorHalfExtents.Y, 0f);
            });

            stage._player = Piece(PlayerName, root.transform, look.Player.Asset, parent =>
            {
                var body = StandInShapes.Capsule(BodyName, parent, spec.PlayerRadius, spec.PlayerHeight, PlayerColor, material);
                body.transform.localPosition = new Vector3(0f, spec.PlayerHeight * 0.5f, 0f);
            });

            for (var i = 0; i < spec.TargetPositions.Count; i++)
            {
                var isFriendly = friendly != null && friendly[i];
                var prefab = isFriendly ? look.FriendlyTarget.Asset : look.Target.Asset;
                var color = isFriendly ? FriendlyTargetColor : TargetColor;
                stage._friendlyTargets.Add(isFriendly);
                stage._targets.Add(Piece(TargetNamePrefix + i, root.transform, prefab, parent =>
                {
                    var body = StandInShapes.Box(BodyName, parent, ToUnity(spec.TargetHalfExtents * 2f), color, material);
                    body.transform.localPosition = new Vector3(0f, spec.TargetHalfExtents.Y, 0f);
                }));
            }

            stage.Place(spec);
            return stage;
        }

        public static Vector3 ToUnity(System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);

        public static System.Numerics.Vector3 ToNumerics(Vector3 v) => new System.Numerics.Vector3(v.x, v.y, v.z);

        public bool Fits(MinimalSpec spec)
        {
            return Fits(spec, null);
        }

        // 陣営を変えたら敵と味方の形も替わるので、friendly を渡したときは組んだときの並びとも比べる。
        public bool Fits(MinimalSpec spec, IReadOnlyList<bool> friendly)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (_floor == null || _player == null || _targets == null || _targets.Count != spec.TargetPositions.Count)
            {
                return false;
            }

            if (friendly != null)
            {
                if (_friendlyTargets == null || _friendlyTargets.Count != friendly.Count)
                {
                    return false;
                }

                for (var i = 0; i < friendly.Count; i++)
                {
                    if (_friendlyTargets[i] != friendly[i])
                    {
                        return false;
                    }
                }
            }

            foreach (var target in _targets)
            {
                if (target == null)
                {
                    return false;
                }
            }

            return true;
        }

        // 置き場所は毎回 JSON から決め直し、シーンを組み直さなくても調整値の位置の変更が見た目に出るようにする。大きさは組むときにだけ決まる。
        public void Place(MinimalSpec spec)
        {
            if (!Fits(spec))
            {
                throw new InvalidOperationException("the stage does not have a floor, a player and " + spec.TargetPositions.Count + " targets");
            }

            // 当たりは原点を基準に作るので、見た目の根も原点から動かさない。
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            _floor.localPosition = Vector3.zero;
            _floor.localRotation = Quaternion.identity;
            for (var i = 0; i < _targets.Count; i++)
            {
                _targets[i].localPosition = ToUnity(spec.TargetPositions[i]);
                _targets[i].localRotation = Quaternion.identity;
                _targets[i].gameObject.SetActive(true);
            }

            PlacePlayer(spec.PlayerSpawn, new System.Numerics.Vector3(0f, 0f, 1f));
        }

        public void PlacePlayer(System.Numerics.Vector3 feet, System.Numerics.Vector3 facing)
        {
            _player.localPosition = ToUnity(feet);
            var forward = new Vector3(facing.X, 0f, facing.Z);
            if (forward.sqrMagnitude > 0f)
            {
                _player.localRotation = Quaternion.LookRotation(forward, Vector3.up);
            }
        }

        // 色覚のモードで陣営の色を替える。差し替えた形 (StandInTint の無いもの) の色は形の側が決めるので触らない。塗った形の数を返す。
        public int TintTargets(Color friendly, Color enemy)
        {
            var tinted = 0;
            for (var i = 0; i < _targets.Count; i++)
            {
                if (_targets[i] == null)
                {
                    continue;
                }

                var isFriendly = _friendlyTargets != null && i < _friendlyTargets.Count && _friendlyTargets[i];
                foreach (var tint in _targets[i].GetComponentsInChildren<StandInTint>(true))
                {
                    tint.Color = isFriendly ? friendly : enemy;
                    tinted++;
                }
            }

            return tinted;
        }

        public void ShowTarget(int index, bool visible)
        {
            if (index < 0 || index >= _targets.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "no target with this index");
            }

            _targets[index].gameObject.SetActive(visible);
        }

        private static Transform Piece(string name, Transform root, GameObject prefab, Action<Transform> buildFallback)
        {
            var piece = new GameObject(name).transform;
            piece.SetParent(root, false);
            if (prefab != null)
            {
                var instance = UnityEngine.Object.Instantiate(prefab, piece, false);
                instance.name = BodyName;
            }
            else
            {
                buildFallback(piece);
            }

            return piece;
        }
    }
}
