using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GameKit.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Logging;
using NUnit.Framework;

namespace Voice.Intent.Server.Tests
{
    // 中継を Kestrel ごと手元の空いた口で起動し、ゲームと同じ VoiceLlmRelayClient から送って確かめる。Claude API は呼ばない。
    public sealed class VoiceIntentServerTests
    {
        private const string _moveAnswer = "{\"intent\":\"move\",\"slots\":{\"squad\":\"alpha\",\"place\":\"north-bridge\",\"from\":null},\"confidence\":0.7}";

        private StringWriter _written;
        private TextWriter _log;
        private WebApplication _app;
        private FakeModel _model;
        private Uri _endpoint;

        [SetUp]
        public void SetUp()
        {
            _written = new StringWriter();
            _log = TextWriter.Synchronized(_written);
            _model = new FakeModel();
        }

        [TearDown]
        public async Task TearDown()
        {
            if (_app != null)
            {
                await _app.StopAsync().ConfigureAwait(false);
                await _app.DisposeAsync().ConfigureAwait(false);
                _app = null;
            }

            _log.Dispose();
            _written.Dispose();
        }

        private async Task Start(params (string Key, string Value)[] settings)
        {
            var options = TestSettings.Options(settings);
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
            builder.Logging.ClearProviders();
            _app = VoiceIntentApp.Build(builder, options, _model, _log);
            _app.Urls.Clear();
            _app.Urls.Add("http://127.0.0.1:0");
            await _app.StartAsync().ConfigureAwait(false);
            using var addresses = _app.Urls.GetEnumerator();
            Assert.That(addresses.MoveNext(), Is.True);
            _endpoint = new Uri(new Uri(addresses.Current), options.Path);
        }

        private async Task<VoiceLlmRelayResult> Resolve(string text = TestRequests.Text)
        {
            using var client = new VoiceLlmRelayClient(new VoiceLlmRelaySpec(true, _endpoint.ToString(), 5f));
            return await client.ResolveAsync(text, TestRequests.Grammar(), TestRequests.Candidates(), CancellationToken.None).ConfigureAwait(false);
        }

        private async Task<(HttpStatusCode Status, string Body)> Post(string body, string contentType = "application/json")
        {
            using var http = new HttpClient();
            using var content = new StringContent(body, Encoding.UTF8, contentType);
            using var response = await http.PostAsync(_endpoint, content).ConfigureAwait(false);
            return (response.StatusCode, await response.Content.ReadAsStringAsync().ConfigureAwait(false));
        }

        [Test]
        public async Task TheLlmsCommandReachesTheGame()
        {
            await Start().ConfigureAwait(false);
            _model.Answer = _ => IntentModelAnswer.Answered(_moveAnswer, "tokens in=230 out=25");

            var result = await Resolve().ConfigureAwait(false);

            Assert.That(result.Failure, Is.Null);
            Assert.That(result.Match.IsAccepted, Is.True);
            Assert.That(result.Match.Source, Is.EqualTo(VoiceMatchSource.Llm));
            Assert.That(result.Match.IntentId, Is.EqualTo("move"));
            Assert.That(result.Match.ValueOf("squad"), Is.EqualTo("alpha"));
            Assert.That(result.Match.ValueOf("place"), Is.EqualTo("north-bridge"));
            Assert.That(result.Match.Confidence, Is.EqualTo(0.7f));
            Assert.That(_model.Texts, Is.EqualTo(new[] { TestRequests.Text }));
            var log = _written.ToString();
            Assert.That(log, Does.Match(@"\[VoiceIntent\] 200 in \d+ms: intent=move slots=2 confidence=0\.70 model=fake-model tokens in=230 out=25"));
            Assert.That(log, Does.Not.Contain(TestRequests.Text));
        }

        [Test]
        public async Task AValueOutsideTheCandidatesIsRefusedBeforeTheGameSeesIt()
        {
            await Start().ConfigureAwait(false);
            _model.Answer = _ => IntentModelAnswer.Answered("{\"intent\":\"move\",\"slots\":{\"squad\":\"alpha\",\"place\":\"west-tower\",\"from\":null},\"confidence\":0.9}", string.Empty);

            var result = await Resolve().ConfigureAwait(false);

            Assert.That(result.Failure, Is.Null);
            Assert.That(result.Match.Refusal, Is.EqualTo(VoiceRefusal.UnknownValue));
            Assert.That(result.Match.IntentId, Is.EqualTo("move"));
            Assert.That(result.Match.SlotId, Is.EqualTo("place"));
            Assert.That(_written.ToString(), Does.Contain(": refused UnknownValue intent=move slot=place model=fake-model"));
        }

        [Test]
        public async Task AnIntentOutsideTheGrammarIsRefused()
        {
            await Start().ConfigureAwait(false);
            _model.Answer = _ => IntentModelAnswer.Answered("{\"intent\":\"attack\",\"slots\":{},\"confidence\":0.9}", string.Empty);

            var result = await Resolve().ConfigureAwait(false);

            Assert.That(result.Match.Refusal, Is.EqualTo(VoiceRefusal.UnknownIntent));
        }

        [Test]
        public async Task NoIntentIsAnUnknownPhrase()
        {
            await Start().ConfigureAwait(false);
            _model.Answer = _ => IntentModelAnswer.Answered(ClaudeIntentModel.NoIntentJson, string.Empty);

            var result = await Resolve().ConfigureAwait(false);

            Assert.That(result.Failure, Is.Null);
            Assert.That(result.Match.Refusal, Is.EqualTo(VoiceRefusal.UnknownPhrase));
        }

        [Test]
        public async Task AConfidenceOutsideZeroToOneIsKeptInRange()
        {
            await Start().ConfigureAwait(false);
            _model.Answer = _ => IntentModelAnswer.Answered("{\"intent\":\"retreat\",\"slots\":{\"squad\":null,\"place\":null,\"from\":null},\"confidence\":1.3}", string.Empty);

            var result = await Resolve().ConfigureAwait(false);

            Assert.That(result.Match.IsAccepted, Is.True);
            Assert.That(result.Match.IntentId, Is.EqualTo("retreat"));
            Assert.That(result.Match.Confidence, Is.EqualTo(1f));
        }

        [Test]
        public async Task TheLlmRunningOutOfTimeReachesTheGameAsATimeout()
        {
            await Start().ConfigureAwait(false);
            _model.Answer = _ => IntentModelAnswer.TimedOut("Claude API gave no answer within 5s");

            var result = await Resolve().ConfigureAwait(false);

            Assert.That(result.Match.Refusal, Is.EqualTo(VoiceRefusal.LlmTimeout));
            Assert.That(result.Failure, Is.EqualTo("HTTP 504: {\"error\":\"Claude API gave no answer within 5s\"}"));
        }

        [Test]
        public async Task AFailedLlmReachesTheGameAsAFailure()
        {
            await Start().ConfigureAwait(false);
            _model.Answer = _ => IntentModelAnswer.Failed("Claude API HTTP 529: overloaded_error: Overloaded");

            var result = await Resolve().ConfigureAwait(false);

            Assert.That(result.Match.Refusal, Is.EqualTo(VoiceRefusal.LlmFailed));
            Assert.That(result.Failure, Is.EqualTo("HTTP 502: {\"error\":\"Claude API HTTP 529: overloaded_error: Overloaded\"}"));
            Assert.That(_written.ToString(), Does.Contain("[VoiceIntent] 502 in "));
        }

        [Test]
        public async Task AStoppedServerIsRefusedAsAFailure()
        {
            await Start().ConfigureAwait(false);
            await _app.StopAsync().ConfigureAwait(false);
            await _app.DisposeAsync().ConfigureAwait(false);
            _app = null;

            var result = await Resolve().ConfigureAwait(false);

            Assert.That(result.Match.Refusal, Is.EqualTo(VoiceRefusal.LlmFailed));
            Assert.That(result.Failure, Does.StartWith("HttpRequestException: "));
        }

        [TestCase("{}")]
        [TestCase("not json")]
        [TestCase("{\"version\": 1, \"language\": \"ja\", \"text\": \"あ\", \"intents\": [{\"id\": \"stop\", \"patterns\": [\"止まれ\"]}], \"apiKey\": \"x\"}")]
        public async Task AMalformedRequestIsABadRequest(string body)
        {
            await Start().ConfigureAwait(false);

            var (status, answer) = await Post(body).ConfigureAwait(false);

            Assert.That(status, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(answer, Does.StartWith("{\"error\":"));
            Assert.That(_model.Texts, Is.Empty);
        }

        [Test]
        public async Task ARequestThatIsNotJsonIsUnsupported()
        {
            await Start().ConfigureAwait(false);

            var (status, _) = await Post(TestRequests.Json(), "text/plain").ConfigureAwait(false);

            Assert.That(status, Is.EqualTo(HttpStatusCode.UnsupportedMediaType));
        }

        [Test]
        public async Task ARequestLargerThanTheLimitIsRefused()
        {
            await Start(("MaxRequestBytes", "1024")).ConfigureAwait(false);

            var (status, _) = await Post(TestRequests.Json() + new string(' ', 2048)).ConfigureAwait(false);

            Assert.That(status, Is.EqualTo(HttpStatusCode.RequestEntityTooLarge));
            Assert.That(_model.Texts, Is.Empty);
        }

        [Test]
        public async Task TooManyRequestsFromOneClientAreRefused()
        {
            await Start(("RequestsPerMinute", "2")).ConfigureAwait(false);
            _model.Answer = _ => IntentModelAnswer.Answered(ClaudeIntentModel.NoIntentJson, string.Empty);

            await Resolve().ConfigureAwait(false);
            await Resolve().ConfigureAwait(false);
            var third = await Resolve().ConfigureAwait(false);

            Assert.That(third.Match.Refusal, Is.EqualTo(VoiceRefusal.LlmFailed));
            Assert.That(third.Failure, Does.StartWith("HTTP 429: "));
            Assert.That(_model.Texts.Count, Is.EqualTo(2));
        }

        [Test]
        public async Task TheHealthCheckAnswersWithoutTheLlm()
        {
            await Start().ConfigureAwait(false);
            using var http = new HttpClient();

            var answer = await http.GetStringAsync(new Uri(_endpoint, VoiceIntentApp.HealthPath)).ConfigureAwait(false);

            Assert.That(answer, Is.EqualTo("ok"));
            Assert.That(_model.Texts, Is.Empty);
        }

        private sealed class FakeModel : IIntentModel
        {
            private readonly List<string> _texts = new List<string>();

            public Func<VoiceLlmRequest, IntentModelAnswer> Answer { get; set; } = _ => IntentModelAnswer.Failed("no answer is set");

            public string Name => "fake-model";

            public IReadOnlyList<string> Texts
            {
                get
                {
                    lock (_texts)
                    {
                        return _texts.ToArray();
                    }
                }
            }

            public Task<IntentModelAnswer> ChooseAsync(VoiceLlmRequest request, CancellationToken cancellationToken)
            {
                lock (_texts)
                {
                    _texts.Add(request.Text);
                }

                return Task.FromResult(Answer(request));
            }
        }
    }
}
