using System;
using System.Collections.Generic;

namespace Brawler.Core
{
    // 状態は Brawl だけが進めるので、書き換えは internal に閉じる。
    public sealed class Fighter
    {
        public const int NoOne = -1;

        private readonly HashSet<int> _struck = new HashSet<int>();

        public Fighter(int team, float x, float z, int facing, int maxHealth, int health)
        {
            if (maxHealth < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxHealth), maxHealth, nameof(maxHealth) + " must be at least 1");
            }

            if (health < 1 || health > maxHealth)
            {
                throw new ArgumentOutOfRangeException(nameof(health), health, nameof(health) + " must be between 1 and maxHealth");
            }

            if (float.IsNaN(x) || float.IsInfinity(x))
            {
                throw new ArgumentOutOfRangeException(nameof(x), x, nameof(x) + " must be finite");
            }

            if (float.IsNaN(z) || float.IsInfinity(z))
            {
                throw new ArgumentOutOfRangeException(nameof(z), z, nameof(z) + " must be finite");
            }

            Team = team;
            X = x;
            Z = z;
            Facing = facing < 0 ? -1 : 1;
            MaxHealth = maxHealth;
            Health = health;
            HeldBy = NoOne;
            Holding = NoOne;
            SpeedScale = 1f;
            Grabbable = true;
        }

        public int Team { get; }

        public int MaxHealth { get; }

        public int Health { get; internal set; }

        public float X { get; internal set; }

        public float Y { get; internal set; }

        public float Z { get; internal set; }

        public float VelocityX { get; internal set; }

        public float VelocityY { get; internal set; }

        public int Facing { get; internal set; }

        public FighterState State { get; internal set; }

        public int StateFrames { get; internal set; }

        public MoveSpec Move { get; internal set; }

        public int MoveFrame { get; internal set; }

        public bool MoveHit { get; internal set; }

        internal bool ChainBuffered { get; set; }

        internal bool UsedAirAttack { get; set; }

        public int HeldBy { get; internal set; }

        public int Holding { get; internal set; }

        public int HitStopFrames { get; internal set; }

        // 技の一覧の弱攻撃だけでは敵の種類ごとに技を変えられないので、者ごとに持つ (null なら弱攻撃)。
        public MoveSpec Attack { get; internal set; }

        public float SpeedScale { get; internal set; }

        public bool Grabbable { get; internal set; }

        public bool IsAirborne => Y > 0f || VelocityY > 0f;

        public bool IsDefeated => State == FighterState.Defeated;

        // 倒れている間に当て続けられると起き上がれないので、ダウンの間も当てない。体力が尽きて飛んでいる間も、倒した後に当て直さないよう当てない。
        public bool IsInvincible
        {
            get
            {
                if (Health <= 0)
                {
                    return true;
                }

                switch (State)
                {
                    case FighterState.Down:
                    case FighterState.GettingUp:
                    case FighterState.Defeated:
                        return true;
                    case FighterState.Attacking:
                        return Move.Invincible > 0 && MoveFrame <= Move.Invincible;
                    default:
                        return false;
                }
            }
        }

        internal bool HasStruck(int index)
        {
            return _struck.Contains(index);
        }

        internal void MarkStruck(int index)
        {
            _struck.Add(index);
            MoveHit = true;
        }

        internal void StartMove(MoveSpec move)
        {
            Move = move;
            MoveFrame = 0;
            MoveHit = false;
            ChainBuffered = false;
            _struck.Clear();
            State = FighterState.Attacking;
        }

        internal void EndMove()
        {
            Move = null;
            MoveFrame = 0;
            MoveHit = false;
            ChainBuffered = false;
            _struck.Clear();
        }
    }
}
