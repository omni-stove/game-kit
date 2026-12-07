using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // ジャンルの戦闘の出来事に置かないのは、飛行機を持たないゲームの出来事に飛行機の型を残さないため。
    public static class AircraftEvents
    {
        public static event Action<AircraftPartBrokenInfo> PartBroken;

        // 1 つの受け手の例外で止めないのは、残りの受け手 (演出や記録) にも壊れた知らせを届けるため。
        public static void RaisePartBroken(AircraftPartBrokenInfo info)
        {
            var handlers = PartBroken;
            if (handlers == null)
            {
                return;
            }

            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<AircraftPartBrokenInfo>)handler)(info);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }

        public static void ClearSubscribers()
        {
            PartBroken = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            ClearSubscribers();
        }
    }

    public readonly struct AircraftPartBrokenInfo
    {
        private readonly string _partId;

        public AircraftPartBrokenInfo(GameObject aircraft, string partId, AircraftDamageEffect effect, Vector3 position, AircraftCondition condition)
        {
            Aircraft = aircraft;
            _partId = partId ?? string.Empty;
            Effect = effect;
            Position = position;
            Condition = condition;
        }

        public GameObject Aircraft { get; }

        public string PartId => _partId ?? string.Empty;

        public AircraftDamageEffect Effect { get; }

        // 演出 (煙・火花) を壊れた部位から出せるよう、命中した部位の位置を渡す。
        public Vector3 Position { get; }

        public AircraftCondition Condition { get; }
    }
}
