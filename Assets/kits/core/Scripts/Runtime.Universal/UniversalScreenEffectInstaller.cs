using UnityEngine;

namespace GameKit.Runtime.Universal
{
    public static class UniversalScreenEffectInstaller
    {
        private static UniversalScreenEffectSink _sink;

        // シーンの ScreenEffects が動く前に入れる。ゲームが自分の入れ先を先に入れていたら、それを残す。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install()
        {
            _sink ??= new UniversalScreenEffectSink();
            if (ScreenEffects.Sink == null)
            {
                ScreenEffects.Sink = _sink;
            }

            // エディターでは Play を止めたときにも quitting が来る。ドメインを読み直さないと作った Volume と profile が残るので、ここで壊す。
            Application.quitting -= DisposeOnQuit;
            Application.quitting += DisposeOnQuit;
        }

        private static void DisposeOnQuit()
        {
            _sink?.Dispose();
        }
    }
}
