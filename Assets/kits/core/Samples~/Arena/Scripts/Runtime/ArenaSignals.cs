using System;
using System.Collections.Generic;
using GameKit.Samples.Arena.Core;
using GameKit.Runtime;
using UnityEngine;

namespace GameKit.Samples.Arena.Runtime
{
    public static class ArenaSignals
    {
        // ResetAll で一覧ごと空にしないのは、作った側が静的な欄に持ち続け、ドメインの再読み込みを切った Play では作り直されないため。
        private static readonly List<Action> _createdResets = new List<Action>();

        // 手元の機体の組。組み替えで組を決めたら出し、試合を抜けたら空に戻す。
        public static GameSignal<RobotBuild> LocalRobot { get; } = new GameSignal<RobotBuild>(nameof(LocalRobot));

        // 組み替える所持を持つ Career。組み替えの間だけ出し、試合を始めたら空に戻す。決めた所持は Career.Equip で入れ、LocalRobot に組を出す。
        public static GameSignal<Career> Loadout { get; } = new GameSignal<Career>(nameof(Loadout));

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
            Loadout.Reset();
            foreach (var reset in _createdResets)
            {
                reset();
            }
        }
    }
}
