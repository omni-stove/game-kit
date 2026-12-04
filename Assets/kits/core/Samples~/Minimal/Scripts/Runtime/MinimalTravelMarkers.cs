using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace GameKit.Samples.Minimal
{
    // シーンに組み込まず Play の始めに fast-travel.json から作る。移動先を書き換えてもシーンを組み直さずに目印が付いてくるようにするため。
    public sealed class MinimalTravelMarkers : MonoBehaviour
    {
        public const string RootName = "Travel Points";

        public static readonly Vector3 PadSize = new Vector3(1.2f, 0.06f, 1.2f);

        // 仮の形 (StandInShapes) の色。差し替えたプレハブには付けない。
        public static readonly Color UndiscoveredColor = new Color(0.4f, 0.42f, 0.45f);
        public static readonly Color DiscoveredColor = new Color(0.25f, 0.85f, 0.95f);

        private readonly Dictionary<string, Transform> _markers = new Dictionary<string, Transform>(StringComparer.Ordinal);

        public int Count => _markers.Count;

        public static MinimalTravelMarkers Create(FastTravelSpec spec, MinimalLook look)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            look ??= new MinimalLook();
            var root = new GameObject(RootName);
            var markers = root.AddComponent<MinimalTravelMarkers>();
            var prefab = look.TravelPoint.Asset;
            var material = look.Material.Asset;
            foreach (var point in spec.Points)
            {
                var marker = new GameObject(point.Id).transform;
                marker.SetParent(root.transform, false);
                marker.localPosition = MinimalStage.ToUnity(point.Position);
                marker.localRotation = Quaternion.Euler(0f, point.HeadingDegrees, 0f);
                if (prefab != null)
                {
                    Instantiate(prefab, marker, false).name = MinimalStage.BodyName;
                }
                else
                {
                    var body = StandInShapes.Box(MinimalStage.BodyName, marker, PadSize, UndiscoveredColor, material);
                    body.transform.localPosition = new Vector3(0f, PadSize.y * 0.5f, 0f);
                }

                markers._markers.Add(point.Id, marker);
            }

            return markers;
        }

        public Transform Find(string id)
        {
            return id != null && _markers.TryGetValue(id, out var marker) ? marker : null;
        }

        // 見つけた移動先だけ色を替える。差し替えた形 (StandInTint の無いもの) の色は形の側が決めるので触らない。
        public void Show(FastTravelPoints points)
        {
            if (points == null)
            {
                throw new ArgumentNullException(nameof(points));
            }

            foreach (var pair in _markers)
            {
                if (pair.Value == null)
                {
                    continue;
                }

                var color = points.IsDiscovered(pair.Key) ? DiscoveredColor : UndiscoveredColor;
                foreach (var tint in pair.Value.GetComponentsInChildren<StandInTint>(true))
                {
                    tint.Color = color;
                }
            }
        }
    }
}
