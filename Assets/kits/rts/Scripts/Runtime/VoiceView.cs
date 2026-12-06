using GameKit.Runtime;
using UnityEngine;

namespace Rts.Runtime
{
    // 声の欄の見た目 (uGUI・UI Toolkit・TextMeshPro) はゲームごとに違うので、Prefab に付けたこの部品だけを VoiceControl から呼ぶ。
    // 受け取るのは文言キーで引いた後の文で、何をいつ見せるかは VoiceControl が決める。
    public abstract class VoiceView : MonoBehaviour
    {
        // 押して話すキーの案内。声が使えないときは空。
        public abstract void ShowHint(string hint);

        public abstract void ShowListening(VoiceListening listening);

        // heard は認識した文字列、line は決まった命令か断った訳。
        public abstract void ShowResult(string heard, string line, bool refused);

        // ユニットの返事の字幕。speaker が空なら話し手を出さない。
        public abstract void ShowReply(string speaker, string line);
    }
}
