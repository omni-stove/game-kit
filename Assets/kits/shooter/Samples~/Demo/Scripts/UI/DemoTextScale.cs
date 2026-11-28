using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;
using UnityEngine.UIElements;

namespace Shooter.Runtime
{
    // 文字の拡大 (AccessibilitySettings.TextScale) と字幕の大きさ (SubtitleScale) を、Demo の画面の文字に掛ける。
    // PanelSettings.scale (ControlValue.UiScale) に掛けないのは、そちらは枠ごと大きくする設定で、こちらは文字だけを大きくする設定だから。
    // USS の font-size を書き換えず、文字ごとに元の大きさを覚えて掛けるのは、145 か所ある USS の大きさの比を崩さず、倍率を 100% に戻したときに USS の大きさへ戻すため。
    public static class DemoTextScale
    {
        // 行を足す画面 (キルフィード・字幕など) の新しい文字にも、次の更新を待たずに近いうちに効くよう、この間隔で木を見直す。
        public const long RefreshMilliseconds = 250;

        private static readonly ConditionalWeakTable<TextElement, Original> _originals = new ConditionalWeakTable<TextElement, Original>();

        // ドメインの再読み込みを切っているので、Play の開始時に ResetOnPlay で空にする。
        private static readonly List<VisualElement> _roots = new List<VisualElement>();

        public static IReadOnlyList<VisualElement> FollowedRoots => _roots;

        // 字幕の行は、文字の拡大でなく字幕の大きさだけで決める。字幕の大きさが字幕のためにある設定で、両方を掛けると 200% × 200% で画面の幅を越えるため。
        public static float ScaleOf(VisualElement element, AccessibilitySettings accessibility)
        {
            if (element == null)
            {
                throw new ArgumentNullException(nameof(element));
            }

            if (accessibility == null)
            {
                throw new ArgumentNullException(nameof(accessibility));
            }

            return element.ClassListContains(SubtitleView.LineClass) ? accessibility.SubtitleScale : accessibility.TextScale;
        }

        public static void Apply(VisualElement root, AccessibilitySettings accessibility)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            if (accessibility == null)
            {
                throw new ArgumentNullException(nameof(accessibility));
            }

            root.Query<TextElement>().ForEach(element => ApplyTo(element, ScaleOf(element, accessibility)));
        }

        // 元の大きさがまだ決まっていない (木に付いたばかりで USS が解かれていない) 文字は、次の見直しまで触らない。
        public static bool ApplyTo(TextElement element, float scale)
        {
            if (element == null)
            {
                throw new ArgumentNullException(nameof(element));
            }

            if (!(scale > 0f) || float.IsInfinity(scale))
            {
                throw new ArgumentOutOfRangeException(nameof(scale), scale, "the text scale must be a positive number");
            }

            if (!_originals.TryGetValue(element, out var original))
            {
                if (Mathf.Approximately(scale, 1f))
                {
                    return true;
                }

                if (!TryReadOriginal(element, out original))
                {
                    return false;
                }

                _originals.Add(element, original);
            }

            if (Mathf.Approximately(scale, 1f))
            {
                element.style.fontSize = original.Inline ? new StyleLength(original.Size) : new StyleLength(StyleKeyword.Null);
                _originals.Remove(element);
                return true;
            }

            element.style.fontSize = new StyleLength(original.Size * scale);
            return true;
        }

        // 見直しの間隔を待つと、足したばかりの行が USS の大きさで出てから跳ねるので、行を足す画面は最初の配置のときに掛けさせる。
        public static void ApplyWhenLaidOut(TextElement element)
        {
            if (element == null)
            {
                throw new ArgumentNullException(nameof(element));
            }

            element.RegisterCallback<GeometryChangedEvent>(_ =>
                ApplyTo(element, ScaleOf(element, AppliedControlSettings.Current.Accessibility)));
        }

        public static bool TryGetOriginalSize(TextElement element, out float size)
        {
            if (element != null && _originals.TryGetValue(element, out var original))
            {
                size = original.Size;
                return true;
            }

            size = 0f;
            return false;
        }

        // 画面ごとに購読させると、作って捨てるたびに外し忘れが出るので、DemoPanelSettings と同じくここでまとめて追う。
        public static void Follow(VisualElement root)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            _roots.RemoveAll(followed => followed == null || followed.panel == null);
            if (!_roots.Contains(root))
            {
                _roots.Add(root);

                // 木がパネルから外れるとスケジューラーも止まるので、捨てた画面のために止める手間は要らない。
                root.schedule.Execute(() => Apply(root, AppliedControlSettings.Current.Accessibility)).Every(RefreshMilliseconds);
            }

            Apply(root, AppliedControlSettings.Current.Accessibility);

            // 購読の有無を覚えておくと、AppliedControlSettings が Play の開始時に購読を消したのと食い違うので、毎回付け直して 1 つにする。
            AppliedControlSettings.Changed -= HandleSettingsChanged;
            AppliedControlSettings.Changed += HandleSettingsChanged;
        }

        private static bool TryReadOriginal(TextElement element, out Original original)
        {
            // コードが入れた大きさ (GameRulesDebugPanel など) は USS より先に効いているので、それを元の大きさにする。
            var inline = element.style.fontSize;
            if (inline.keyword == StyleKeyword.Undefined && inline.value.unit == LengthUnit.Pixel && inline.value.value > 0f)
            {
                original = new Original(inline.value.value, true);
                return true;
            }

            // 一度も配置されていない文字の resolvedStyle は USS が解かれる前の値のことがあるので、配置の済んだ文字だけから読む。
            if (element.panel == null || float.IsNaN(element.layout.width))
            {
                original = null;
                return false;
            }

            var resolved = element.resolvedStyle.fontSize;
            if (resolved > 0f && !float.IsNaN(resolved) && !float.IsInfinity(resolved))
            {
                original = new Original(resolved, false);
                return true;
            }

            original = null;
            return false;
        }

        private static void HandleSettingsChanged(ControlSettings controls)
        {
            for (var i = _roots.Count - 1; i >= 0; i--)
            {
                var root = _roots[i];
                if (root == null || root.panel == null)
                {
                    _roots.RemoveAt(i);
                    continue;
                }

                Apply(root, controls.Accessibility);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            _roots.Clear();
            AppliedControlSettings.Changed -= HandleSettingsChanged;
        }

        private sealed class Original
        {
            public Original(float size, bool inline)
            {
                Size = size;
                Inline = inline;
            }

            public float Size { get; }

            public bool Inline { get; }
        }
    }
}
