using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class VoiceLlmRelayClientTests
    {
        private const string _text = "さっきの部隊を橋の向こうへ回して";

        private static readonly VoiceLlmRelaySpec _spec = new VoiceLlmRelaySpec(true, "http://127.0.0.1:8790/voice/intent", 2f);

        private static VoiceLlmRelayResult Resolve(VoiceLlmRelayClient client, CancellationToken token = default)
        {
            return client.ResolveAsync(_text, VoiceTestGrammar.Grammar(), VoiceTestGrammar.Candidates(), token).GetAwaiter().GetResult();
        }

        [Test]
        public void TheRequestIsPostedAndTheAnswerBecomesACommand()
        {
            using (var handler = new RelayHandler(HttpStatusCode.OK, @"{""intent"": ""move"", ""slots"": {""squad"": ""alpha"", ""place"": ""north-bridge""}, ""confidence"": 0.9}"))
            using (var client = new VoiceLlmRelayClient(_spec, handler))
            {
                var result = Resolve(client);

                Assert.That(result.Failure, Is.Null);
                Assert.That(result.Match.IsAccepted, Is.True);
                Assert.That(result.Match.Source, Is.EqualTo(VoiceMatchSource.Llm));
                Assert.That(result.Match.IntentId, Is.EqualTo("move"));
                Assert.That(result.Match.ValueOf("place"), Is.EqualTo("north-bridge"));
                Assert.That(handler.Methods, Is.EqualTo(new[] { HttpMethod.Post }));
                Assert.That(handler.Uris[0], Is.EqualTo(new Uri("http://127.0.0.1:8790/voice/intent")));
                Assert.That(handler.ContentTypes[0], Is.EqualTo("application/json"));
                var request = VoiceLlmJson.ReadRequest(handler.Bodies[0], "sent");
                Assert.That(request.Text, Is.EqualTo(_text));
                Assert.That(request.Candidates.Find("squad", "alpha"), Is.Not.Null);
            }
        }

        [Test]
        public void ARefusalFromTheRelayKeepsItsReasonWithoutAFailure()
        {
            using (var handler = new RelayHandler(HttpStatusCode.OK, @"{""refusal"": ""UnknownValue"", ""intent"": ""move"", ""slot"": ""place""}"))
            using (var client = new VoiceLlmRelayClient(_spec, handler))
            {
                var result = Resolve(client);

                Assert.That(result.Failure, Is.Null);
                Assert.That(result.Match.Refusal, Is.EqualTo(VoiceRefusal.UnknownValue));
                Assert.That(result.Match.SlotId, Is.EqualTo("place"));
            }
        }

        [Test]
        public void AnErrorStatusIsRefusedAsFailedWithTheStatusAndBody()
        {
            using (var handler = new RelayHandler(HttpStatusCode.BadGateway, "{\"error\": \"the model did not answer\"}\n"))
            using (var client = new VoiceLlmRelayClient(_spec, handler))
            {
                var result = Resolve(client);

                Assert.That(result.Match.Refusal, Is.EqualTo(VoiceRefusal.LlmFailed));
                Assert.That(result.Match.Source, Is.EqualTo(VoiceMatchSource.Llm));
                Assert.That(result.Failure, Is.EqualTo("HTTP 502: {\"error\": \"the model did not answer\"}"));
            }
        }

        [Test]
        public void TheRelayRunningOutOfTimeIsRefusedAsTimedOut()
        {
            using (var handler = new RelayHandler(HttpStatusCode.GatewayTimeout, "{\"error\": \"Claude API gave no answer within 5s\"}"))
            using (var client = new VoiceLlmRelayClient(_spec, handler))
            {
                var result = Resolve(client);

                Assert.That(result.Match.Refusal, Is.EqualTo(VoiceRefusal.LlmTimeout));
                Assert.That(result.Failure, Is.EqualTo("HTTP 504: {\"error\": \"Claude API gave no answer within 5s\"}"));
            }
        }

        [Test]
        public void ABrokenAnswerIsAnInvalidResponseWithAFailure()
        {
            using (var handler = new RelayHandler(HttpStatusCode.OK, "<html>proxy</html>"))
            using (var client = new VoiceLlmRelayClient(_spec, handler))
            {
                var result = Resolve(client);

                Assert.That(result.Match.Refusal, Is.EqualTo(VoiceRefusal.InvalidResponse));
                Assert.That(result.Failure, Is.EqualTo("the relay answered with an invalid response: <html>proxy</html>"));
            }
        }

        [Test]
        public void AnUnreachableRelayIsRefusedAsFailed()
        {
            using (var handler = new RelayHandler(new HttpRequestException("Connection refused")))
            using (var client = new VoiceLlmRelayClient(_spec, handler))
            {
                var result = Resolve(client);

                Assert.That(result.Match.Refusal, Is.EqualTo(VoiceRefusal.LlmFailed));
                Assert.That(result.Failure, Does.StartWith("HttpRequestException: Connection refused"));
            }
        }

        [Test]
        public void NoAnswerWithinTheTimeoutIsRefusedAsTimedOut()
        {
            var spec = new VoiceLlmRelaySpec(true, "http://127.0.0.1:8790/voice/intent", 0.05f);
            using (var handler = RelayHandler.Silent())
            using (var client = new VoiceLlmRelayClient(spec, handler))
            {
                var result = Resolve(client);

                Assert.That(result.Match.Refusal, Is.EqualTo(VoiceRefusal.LlmTimeout));
                Assert.That(result.Failure, Is.EqualTo("no answer within 0.05s"));
            }
        }

        [Test]
        public void CancellingThrowsInsteadOfRefusing()
        {
            using (var cancel = new CancellationTokenSource())
            using (var handler = RelayHandler.Silent())
            using (var client = new VoiceLlmRelayClient(_spec, handler))
            {
                cancel.Cancel();

                Assert.That(() => Resolve(client, cancel.Token), Throws.InstanceOf<OperationCanceledException>());
            }
        }

        [Test]
        public void ADisabledRelaySendsNothing()
        {
            using (var handler = new RelayHandler(HttpStatusCode.OK, "{}"))
            using (var client = new VoiceLlmRelayClient(VoiceLlmRelaySpec.Default, handler))
            {
                var result = Resolve(client);

                Assert.That(client.IsEnabled, Is.False);
                Assert.That(result.Match.Refusal, Is.EqualTo(VoiceRefusal.LlmFailed));
                Assert.That(result.Failure, Is.EqualTo("the relay is disabled"));
                Assert.That(handler.Bodies, Is.Empty);
            }
        }

        private sealed class RelayHandler : HttpMessageHandler
        {
            private readonly HttpStatusCode _status;
            private readonly string _answer;
            private readonly Exception _failure;
            private readonly bool _silent;

            public RelayHandler(HttpStatusCode status, string answer)
            {
                _status = status;
                _answer = answer;
            }

            public RelayHandler(Exception failure)
            {
                _failure = failure;
            }

            private RelayHandler(bool silent)
            {
                _silent = silent;
            }

            public List<HttpMethod> Methods { get; } = new List<HttpMethod>();

            public List<Uri> Uris { get; } = new List<Uri>();

            public List<string> ContentTypes { get; } = new List<string>();

            public List<string> Bodies { get; } = new List<string>();

            public static RelayHandler Silent()
            {
                return new RelayHandler(true);
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Methods.Add(request.Method);
                Uris.Add(request.RequestUri);
                ContentTypes.Add(request.Content.Headers.ContentType.MediaType);

                // Unity の .NET Standard 2.1 には CancellationToken を取る ReadAsStringAsync がない。
#pragma warning disable CA2016
                Bodies.Add(request.Content.ReadAsStringAsync().GetAwaiter().GetResult());
#pragma warning restore CA2016
                if (_failure != null)
                {
                    throw _failure;
                }

                if (_silent)
                {
                    // 答えない中継。取り消されるまで終わらない。
                    var never = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
                    cancellationToken.Register(() => never.TrySetCanceled(cancellationToken));
                    return never.Task;
                }

                return Task.FromResult(new HttpResponseMessage(_status) { Content = new StringContent(_answer, Encoding.UTF8, "application/json") });
            }
        }
    }
}
