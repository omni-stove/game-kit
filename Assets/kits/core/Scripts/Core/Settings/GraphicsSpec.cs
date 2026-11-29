using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace GameKit.Core
{
    // グラフィック設定の、ゲームが決める部分 (初期値・選べる fps 上限・画面の無いクライアントの fps)。プレイヤーが選んだ値は GraphicsSettings が持つ。
    public sealed class GraphicsSpec
    {
        // シューターのキットが画面の無いクライアントに入れていた値。
        public const int DefaultHeadlessFrameRate = 60;

        // Default より前に置くのは、静的な初期化が書いた順に走り、後ろに置くと Default が null の一覧で作られるため。
        private static readonly int[] _defaultFrameRateChoices = { 30, 60, 120, 144, 240 };

        private static readonly int[] _defaultRenderScaleChoices = { 50, 67, 75, 85, 100 };

        // Low の段の RP アセットが拡大に FSR を使っているので、プレイヤーが倍率を下げたときもそれに揃える。
        public const GraphicsUpscaler DefaultUpscaler = GraphicsUpscaler.Fsr;

        public GraphicsSpec(
            GraphicsSettings defaults = null,
            IReadOnlyList<int> frameRateChoices = null,
            int headlessFrameRate = DefaultHeadlessFrameRate,
            IReadOnlyList<int> renderScaleChoices = null,
            GraphicsUpscaler upscaler = DefaultUpscaler)
        {
            if (defaults != null && !defaults.Resolution.IsNative)
            {
                throw new ArgumentException(
                    "the default resolution must be the display's own (0x0); a fixed size does not fit every display", nameof(defaults));
            }

            var choices = frameRateChoices ?? _defaultFrameRateChoices;
            var copied = new int[choices.Count];
            for (var i = 0; i < copied.Length; i++)
            {
                var choice = choices[i];
                if (choice == GraphicsSettings.NoFrameRateLimit || !GraphicsSettings.IsValidFrameRateLimit(choice))
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(frameRateChoices),
                        choice,
                        $"every frame rate choice must be within {Format(GraphicsSettings.MinFrameRateLimit)} to {Format(GraphicsSettings.MaxFrameRateLimit)} (no limit is always offered)");
                }

                // 設定画面が小さい順に巡るので、並びが崩れていると同じ値へ戻れない選び方になる。
                if (i > 0 && choice <= copied[i - 1])
                {
                    throw new ArgumentException(
                        $"frame rate choices must be in increasing order without repeats, but {Format(choice)} follows {Format(copied[i - 1])}",
                        nameof(frameRateChoices));
                }

                copied[i] = choice;
            }

            if (headlessFrameRate < GraphicsSettings.MinFrameRateLimit || headlessFrameRate > GraphicsSettings.MaxFrameRateLimit)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(headlessFrameRate),
                    headlessFrameRate,
                    $"the headless frame rate must be within {Format(GraphicsSettings.MinFrameRateLimit)} to {Format(GraphicsSettings.MaxFrameRateLimit)}");
            }

            if (!Enum.IsDefined(typeof(GraphicsUpscaler), upscaler))
            {
                throw new ArgumentOutOfRangeException(nameof(upscaler), upscaler, "the upscaler must be one of " + string.Join(", ", Enum.GetNames(typeof(GraphicsUpscaler))));
            }

            Defaults = defaults ?? GraphicsSettings.Default;
            FrameRateChoices = new ReadOnlyCollection<int>(copied);
            HeadlessFrameRate = headlessFrameRate;
            RenderScaleChoices = new ReadOnlyCollection<int>(CheckedRenderScaleChoices(renderScaleChoices ?? _defaultRenderScaleChoices));
            Upscaler = upscaler;
        }

        public static GraphicsSpec Default { get; } = new GraphicsSpec();

        public static IReadOnlyList<int> DefaultFrameRateChoices { get; } = new ReadOnlyCollection<int>(_defaultFrameRateChoices);

        public static IReadOnlyList<int> DefaultRenderScaleChoices { get; } = new ReadOnlyCollection<int>(_defaultRenderScaleChoices);

        public GraphicsSettings Defaults { get; }

        // 設定画面で「無制限」の次に巡る上限。小さい順。
        public IReadOnlyList<int> FrameRateChoices { get; }

        // 画面の無いクライアント (並べて動かすボット) の fps。プレイヤーの上限がこれより低ければそちらに従う。
        public int HeadlessFrameRate { get; }

        // 設定画面で「段階のまま」の次に巡る描画倍率 (百分率)。小さい順。
        public IReadOnlyList<int> RenderScaleChoices { get; }

        // プレイヤーが描画倍率を選んだときの拡大のやり方。Tier なら段階の RP アセットのまま。
        public GraphicsUpscaler Upscaler { get; }

        private static int[] CheckedRenderScaleChoices(IReadOnlyList<int> renderScaleChoices)
        {
            var copied = new int[renderScaleChoices.Count];
            for (var i = 0; i < copied.Length; i++)
            {
                var choice = renderScaleChoices[i];
                if (choice == GraphicsSettings.TierRenderScale || !GraphicsSettings.IsValidRenderScale(choice))
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(renderScaleChoices),
                        choice,
                        $"every render scale choice must be within {Format(GraphicsSettings.MinRenderScale)} to {Format(GraphicsSettings.MaxRenderScale)} percent (the quality level's own is always offered)");
                }

                // 設定画面が小さい順に巡るので、並びが崩れていると同じ値へ戻れない選び方になる。
                if (i > 0 && choice <= copied[i - 1])
                {
                    throw new ArgumentException(
                        $"render scale choices must be in increasing order without repeats, but {Format(choice)} follows {Format(copied[i - 1])}",
                        nameof(renderScaleChoices));
                }

                copied[i] = choice;
            }

            return copied;
        }

        private static string Format(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
