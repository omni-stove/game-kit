using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace GameKit.Cloth
{
    // GPU のバッファにそのまま積むので、並びを宣言の順に固定する。
    [Serializable, StructLayout(LayoutKind.Sequential)]
    public struct ClothStretchConstraint
    {
        public int ParticleA;
        public int ParticleB;
        public float RestLength;

        public ClothStretchConstraint(int particleA, int particleB, float restLength)
        {
            ParticleA = particleA;
            ParticleB = particleB;
            RestLength = restLength;
        }
    }

    [Serializable, StructLayout(LayoutKind.Sequential)]
    public struct ClothBendConstraint
    {
        public int ParticleA;
        public int ParticleB;
        public int ParticleC;
        public int ParticleD;
        public float RestAngle;

        public ClothBendConstraint(int particleA, int particleB, int particleC, int particleD, float restAngle)
        {
            ParticleA = particleA;
            ParticleB = particleB;
            ParticleC = particleC;
            ParticleD = particleD;
            RestAngle = restAngle;
        }
    }

    [Serializable, StructLayout(LayoutKind.Sequential)]
    public struct ClothVertexBinding
    {
        public int ParticleA;
        public int ParticleB;
        public int ParticleC;
        public Vector3 Barycentric;
        public float NormalOffset;

        public ClothVertexBinding(int particleA, int particleB, int particleC, Vector3 barycentric, float normalOffset)
        {
            ParticleA = particleA;
            ParticleB = particleB;
            ParticleC = particleC;
            Barycentric = barycentric;
            NormalOffset = normalOffset;
        }
    }
}
