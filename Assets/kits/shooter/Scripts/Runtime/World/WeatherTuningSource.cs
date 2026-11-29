using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Shooter.Runtime
{
    public static class WeatherTuningSource
    {
        public static WeatherSpec Load()
        {
            return KitTuning.Load(c => c.WeatherTuning, WeatherJson.ResourcePath, WeatherJson.Parse, WeatherSpec.Default);
        }

        // Edit Mode (テストやシーン生成) では Play の初期化が走らないので、エディターの読み込みでも差し込む。
#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Install()
        {
            WeatherController.TuningSource = Load;
        }
    }
}
