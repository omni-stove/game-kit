using System;
using GameKit.Navigation;
using GameKit.Runtime;
using NUnit.Framework;
using Rts.Core;
using Rts.Runtime;
using UnityEngine;

namespace Rts.Tests
{
    public sealed class VoicePartsTests
    {
        [Test]
        public void TheFlashPaintsOnlyCellsOnTheMap()
        {
            var pixels = new Color32[4 * 3];
            var color = new Color32(1, 2, 3, 255);

            VoiceFlash.Paint(pixels, 4, 3, new[] { new Cell(0, 0), new Cell(3, 2), new Cell(-1, 0), new Cell(4, 0), new Cell(0, 3) }, color);

            // 画素は左下から並ぶので、マップの 1 行目 (y = 0) は画素の一番上の行になる。
            Assert.That(pixels[8], Is.EqualTo(color));
            Assert.That(pixels[3], Is.EqualTo(color));
            var painted = 0;
            foreach (var pixel in pixels)
            {
                painted += pixel.Equals(color) ? 1 : 0;
            }

            Assert.That(painted, Is.EqualTo(2));
            Assert.Throws<ArgumentException>(() => VoiceFlash.Paint(new Color32[5], 4, 3, Array.Empty<Cell>(), color));
        }

        [Test]
        public void ThePushToTalkKeyIsVByDefault()
        {
            Assert.That(VoiceCaptureSpec.Default.PushToTalkBinding, Is.EqualTo("<Keyboard>/v"));
        }

        // 文言の表 (strings.json) のキーを変えないよう、声の欄のキーは今までの rts.voice.hud. で引く。
        [Test]
        public void TheVoiceHudKeysKeepTheRtsStringKeys()
        {
            var host = new GameObject("Voice");
            VoiceHudKeys keys;
            try
            {
                keys = host.AddComponent<VoiceControl>().Keys;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }

            Assert.That(VoiceControl.HudKeyPrefix, Is.EqualTo("rts.voice.hud."));
            Assert.That(keys.PushToTalk, Is.EqualTo("rts.voice.hud.pushToTalk"));
            Assert.That(keys.OpenMic, Is.EqualTo("rts.voice.hud.openMic"));
            Assert.That(keys.OrderPrefix, Is.EqualTo("rts.voice.hud.order."));
            Assert.That(keys.RefusedPrefix, Is.EqualTo("rts.voice.hud.refused."));
            Assert.That(keys.HeardPrefix, Is.EqualTo("rts.voice.hud.heard."));
            Assert.That(keys.AllSquads, Is.EqualTo("rts.voice.hud.allSquads"));
            Assert.That(keys.LastTarget, Is.EqualTo("rts.voice.hud.lastTarget"));
        }

        [Test]
        public void TheMatchEndedKeyIsFixed()
        {
            Assert.That(VoiceHeard.MatchEndedKey, Is.EqualTo("matchEnded"));
        }
    }
}
