using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed class RecordingPresserResolver : MonoBehaviour, IGroupHoldPresserResolver
    {
        public readonly Dictionary<Collider, GameObject> Pressers = new Dictionary<Collider, GameObject>();

        public int Calls { get; private set; }

        public bool TryResolvePresser(Collider other, out GameObject presser)
        {
            Calls++;
            return Pressers.TryGetValue(other, out presser);
        }
    }
}
