using System;
using UnityEngine;

namespace GameKit.Runtime
{
    // 名前はほかの人の画面に出るので、決まり (sanitize) を通った値だけを保存し、読むときにも同じ決まりで確かめる。
    // 決まりを外から受けるのは、使えない文字や送れる長さが通信の形によってキットごとに違うため。
    public sealed class PlayerNameStore
    {
        public const string DefaultKey = "Shooter.PlayerName";

        private readonly Func<string, string> _sanitize;

        // sanitize は受け入れる名前なら前後の空白を除いた名前を、断る名前なら空を返す。
        // キーを渡せるのは、テストで本物の名前を壊さないよう別のキーを使うため。
        public PlayerNameStore(Func<string, string> sanitize, int maxLength, string key = DefaultKey)
        {
            _sanitize = sanitize ?? throw new ArgumentNullException(nameof(sanitize));
            if (maxLength < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxLength), maxLength, nameof(maxLength) + " must be at least 1");
            }

            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            if (key.Length == 0)
            {
                throw new ArgumentException("key must not be empty", nameof(key));
            }

            Key = key;
            MaxLength = maxLength;
        }

        public static event Action<string, string> Saved;

        public string Key { get; }

        public int MaxLength { get; }

        // 保存していないときと壊れているときは空を返す。空なら呼ぶ側が P<id> などの名前に戻す
        public string Load()
        {
            if (!PlayerPrefs.HasKey(Key))
            {
                return string.Empty;
            }

            // 同じキーに整数や小数が入っていると GetString は空文字を返し、壊れた値として空に戻る
            var text = PlayerPrefs.GetString(Key, string.Empty);
            if (!IsValid(text))
            {
                Debug.LogWarning(PlayerNameLog.Rejected(Key, MaxLength));
                return string.Empty;
            }

            return text;
        }

        // 空か空白だけなら保存した名前を消して true を返す。決まりに合わない名前は保存せず false を返す
        public bool TrySave(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                Delete();
                Saved?.Invoke(Key, string.Empty);
                return true;
            }

            var sanitized = Sanitize(name);
            if (sanitized.Length == 0)
            {
                return false;
            }

            PlayerPrefs.SetString(Key, sanitized);
            PlayerPrefs.Save();
            Saved?.Invoke(Key, sanitized);
            return true;
        }

        public void Delete()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        // 保存した名前を決まりで直してから使わないのは、本人の意図しない名前で他人の画面に出さないため
        private bool IsValid(string text)
        {
            return !string.IsNullOrEmpty(text) && string.Equals(Sanitize(text), text, StringComparison.Ordinal);
        }

        // 長さの上限を決まりに任せきらないのは、決まりの誤りで上限を越えた名前が保存されないようにするため
        private string Sanitize(string name)
        {
            var sanitized = _sanitize(name) ?? string.Empty;
            return sanitized.Length > MaxLength ? string.Empty : sanitized;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Saved = null;
        }
    }
}
