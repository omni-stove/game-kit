using System;
using System.Collections.Generic;
using Arena.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Arena.Runtime
{
    public static class ArenaSignals
    {
        // ResetAll で一覧ごと空にしないのは、作った側が静的な欄に持ち続け、ドメインの再読み込みを切った Play では作り直されないため。
        private static readonly List<Action> _createdResets = new List<Action>();

        // 手元の機体の組んだ能力。機体を組んだら出し、試合を抜けたら空に戻す。
        public static GameSignal<RobotStats> LocalRobot { get; } = new GameSignal<RobotStats>(nameof(LocalRobot));

        // キットが型を知らない signal (ゲームが足す画面の値など) も、ここの signal と一緒に ResetAll で空へ戻すため。
        public static GameSignal<T> Create<T>(string name)
        {
            var signal = new GameSignal<T>(name);
            _createdResets.Add(signal.Reset);
            return signal;
        }

        // ドメインの再読み込みを切った Play でも、前の Play の値や消えた UI の購読が残らないよう、シーンを読む前にすべて空に戻す。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetAll()
        {
            LocalRobot.Reset();
            foreach (var reset in _createdResets)
            {
                reset();
            }
        }
    }
}
