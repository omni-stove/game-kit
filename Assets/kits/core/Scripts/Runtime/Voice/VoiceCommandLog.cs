using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GameKit.Core;

namespace GameKit.Runtime
{
    public static class VoiceCommandLog
    {
        public const string Tag = VoiceSettingsLog.Tag;

        public static string Microphones(IReadOnlyList<string> devices)
        {
            return devices == null || devices.Count == 0
                ? Tag + " microphones: none"
                : Tag + " microphones: " + string.Join(", ", Quote(devices));
        }

        public static string MicrophoneOpened(string device, int sampleRate, int channels)
        {
            return Tag + " microphone " + DeviceName(device) + " opened at " + Format(sampleRate) + " Hz, " + Format(channels)
                + " channel(s); converting to " + Format(VoiceUtterance.SampleRate) + " Hz mono";
        }

        public static string MicrophoneUnavailable(string device, string reason)
        {
            return Tag + " microphone " + DeviceName(device) + " is unavailable: " + reason + "; feeding silence so push-to-talk still reaches the recognizer";
        }

        public static string MicrophoneNotFound(string device)
        {
            return Tag + " microphone '" + device + "' is not connected; using the default microphone";
        }

        public static string Captured(VoiceUtterance utterance, int queued)
        {
            return Tag + " captured " + Seconds(utterance.Seconds) + " (" + utterance.End + "), queued=" + Format(queued);
        }

        public static string Discarded(VoiceCaptureEnd end, float seconds, float minSeconds)
        {
            return Tag + " discarded " + Seconds(seconds) + " (" + end + "); shorter than minSeconds " + Seconds(minSeconds);
        }

        public static string Dropped(float seconds, int maxQueued)
        {
            return Tag + " dropped a waiting " + Seconds(seconds) + " utterance; more than maxQueued " + Format(maxQueued) + " were waiting";
        }

        public static string RecognizerUnavailable(string reason)
        {
            return Tag + " recognizer unavailable: " + reason;
        }

        public static string RecognizerFailed(string reason, double seconds)
        {
            return Tag + " recognizer failed in " + Milliseconds(seconds) + ": " + reason;
        }

        public static string Recognized(string text, GameLanguage language, double seconds)
        {
            return Tag + " recognized '" + text + "' language=" + Code(language) + " in " + Milliseconds(seconds);
        }

        public static string WhisperLibraryLoaded(string path, string systemInfo, double seconds)
        {
            return Tag + " whisper library " + path + " loaded in " + Milliseconds(seconds)
                + (string.IsNullOrWhiteSpace(systemInfo) ? string.Empty : " (" + systemInfo.Trim() + ")");
        }

        public static string WhisperModelLoaded(string path, double seconds)
        {
            return Tag + " whisper model " + path + " loaded in " + Milliseconds(seconds);
        }

        public static string WhisperModelFailed(string reason)
        {
            return Tag + " whisper model unavailable: " + reason;
        }

        public static string WhisperTranscribed(double audioSeconds, string languageCode, bool detected, int threads, double seconds)
        {
            return Tag + " whisper transcribed " + Seconds(audioSeconds) + " of audio as " + languageCode + (detected ? " (detected)" : string.Empty)
                + " in " + Milliseconds(seconds) + " with " + Format(threads) + " thread(s)";
        }

        public static string NoGrammar(GameLanguage language)
        {
            return Tag + " no voice grammar for language " + Code(language) + " (Resources/" + VoiceGrammarJson.ResourcePath(language)
                + "); the text is not matched";
        }

        public static string GrammarInvalid(string resourcePath, string problem)
        {
            return Tag + " voice grammar " + resourcePath + " is invalid: " + problem;
        }

        public static string Matched(VoiceMatch match, double seconds)
        {
            return Tag + " " + Stage(match.Source) + " " + Describe(match) + " in " + Milliseconds(seconds);
        }

        public static string LlmFailed(string reason, double seconds)
        {
            return Tag + " llm failed in " + Milliseconds(seconds) + ": " + reason;
        }

        public static string NoLlm(VoiceRefusal refusal)
        {
            return Tag + " no LLM is available; keeping the grammar refusal " + refusal;
        }

        public static string LlmRelay(VoiceLlmRelaySpec spec)
        {
            return spec.Enabled
                ? Tag + " llm relay " + spec.Endpoint + " (timeout " + Seconds(spec.TimeoutSeconds) + ")"
                : Tag + " llm relay is off (" + VoiceLlmRelayJson.EnabledItem + " is false in Resources/" + VoiceLlmRelayJson.ResourcePath
                    + "); phrases the grammar refuses stay refused";
        }

        public static string LlmRelayInvalid(string sourceName, string problem)
        {
            return Tag + " voice LLM relay " + sourceName + " is invalid: " + problem + "; the relay is off";
        }

        public static string LlmRelayFailed(string endpoint, VoiceRefusal refusal, string reason)
        {
            return Tag + " llm relay " + endpoint + " " + refusal + ": " + reason;
        }

        public static string Command(VoiceCommandResult result)
        {
            return Tag + " command " + Describe(result.Match) + " source=" + Stage(result.Match.Source) + Timings(result);
        }

        public static string Finished(VoiceCommandResult result)
        {
            return Tag + " no command: " + result.Outcome + Timings(result);
        }

        public static string HandlerFailed(string message)
        {
            return Tag + " a command handler threw: " + message;
        }

        public static string Describe(VoiceMatch match)
        {
            var builder = new StringBuilder();
            if (match.IsAccepted)
            {
                builder.Append("accepted intent=").Append(match.IntentId);
            }
            else
            {
                builder.Append("refused ").Append(match.Refusal);
                if (match.IntentId != null)
                {
                    builder.Append(" intent=").Append(match.IntentId);
                }

                if (match.SlotId != null)
                {
                    builder.Append(" slot=").Append(match.SlotId);
                }

                if (match.Choices.Count > 0)
                {
                    builder.Append(" choices=").Append(string.Join("|", match.Choices));
                }
            }

            foreach (var slot in match.Slots)
            {
                builder.Append(' ').Append(slot.SlotId).Append('=').Append(slot.CandidateId);
            }

            if (match.IsAccepted)
            {
                builder.Append(" confidence=").Append(match.Confidence.ToString("0.00", CultureInfo.InvariantCulture));
            }

            builder.Append(" text='").Append(match.Text).Append('\'');
            return builder.ToString();
        }

        private static string Timings(VoiceCommandResult result)
        {
            return " (audio " + Seconds(result.AudioSeconds) + ", recognize " + Milliseconds(result.RecognizeSeconds) + ", match "
                + Milliseconds(result.MatchSeconds) + ", llm " + Milliseconds(result.LlmSeconds) + ")";
        }

        private static string Stage(VoiceMatchSource source)
        {
            return source == VoiceMatchSource.Llm ? "llm" : "grammar";
        }

        private static string Code(GameLanguage language)
        {
            return language.IsDefined ? language.Code : "-";
        }

        private static string DeviceName(string device)
        {
            return string.IsNullOrEmpty(device) ? "(default)" : "'" + device + "'";
        }

        private static IEnumerable<string> Quote(IReadOnlyList<string> devices)
        {
            foreach (var device in devices)
            {
                yield return "'" + device + "'";
            }
        }

        private static string Seconds(double seconds)
        {
            return seconds.ToString("0.00", CultureInfo.InvariantCulture) + "s";
        }

        private static string Milliseconds(double seconds)
        {
            return (seconds * 1000d).ToString("0", CultureInfo.InvariantCulture) + "ms";
        }

        private static string Format(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
