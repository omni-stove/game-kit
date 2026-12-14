using System;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] VoiceCommandTypes =
        {
            typeof(ISpeechRecognizer),
            typeof(SpeechRecognition),
            typeof(FixedSpeechRecognizer),
            typeof(HttpVoiceIntentLlm),
            typeof(IVoiceIntentLlm),
            typeof(VoiceCaptureEnd),
            typeof(VoiceCaptureJson),
            typeof(VoiceCaptureMode),
            typeof(VoiceCaptureSpec),
            typeof(VoiceCommandInput),
            typeof(VoiceCommandLog),
            typeof(VoiceCommandOutcome),
            typeof(VoiceCommandOutcomes),
            typeof(VoiceCommandPipeline),
            typeof(VoiceCommandResult),
            typeof(VoiceCommandSettings),
            typeof(VoiceCommandSettingsStore),
            typeof(VoiceListening),
            typeof(VoiceMicrophone),
            typeof(VoiceResampler),
            typeof(VoiceSegmenter),
            typeof(VoiceUtterance),
            typeof(WhisperJson),
            typeof(WhisperPaths),
            typeof(WhisperPlatform),
            typeof(WhisperPrompt),
            typeof(WhisperSpec),
            typeof(WhisperSpeechRecognizer),
        };

        [Test]
        public void VoiceCommandsLogUnderTheVoiceTag()
        {
            Assert.That(VoiceCommandLog.Tag, Is.EqualTo("[Voice]"));
            Assert.That(VoiceCaptureJson.ResourcePath, Is.EqualTo("Tuning/voice-capture"));
            Assert.That(VoiceLlmRelayJson.ResourcePath, Is.EqualTo("Tuning/voice-llm"));
            Assert.That(WhisperJson.ResourcePath, Is.EqualTo("Tuning/voice-whisper"));
        }
    }
}
