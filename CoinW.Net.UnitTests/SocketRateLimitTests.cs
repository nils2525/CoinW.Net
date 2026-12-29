using CoinW.Net.Clients.SpotApi;
using CoinW.Net.Objects.Internal;
using CoinW.Net.Objects.Options;
using CoinW.Net.Objects.Sockets;
using CoinW.Net.Objects.Sockets.Subscriptions;
using CryptoExchange.Net.Objects;
using CryptoExchange.Net.Objects.Errors;
using CryptoExchange.Net.RateLimiting;
using CryptoExchange.Net.RateLimiting.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace CoinW.Net.UnitTests
{
    [TestFixture]
    public class SocketRateLimitTests
    {
        private static RequestDefinition Socket(int id)
            => new RequestDefinition("wss://ws.futurescw.com", "/perpum", HttpMethod.Get) { ConnectionId = id };

        private sealed class TestSpotApi : CoinWSocketClientSpotApi
        {
            public TestSpotApi(CoinWSocketOptions options) : base(NullLoggerFactory.Instance, options) { }

            public IRateLimitGate GetSocketGate() => GetWebSocketParameters("wss://ws.futurescw.com").RateLimiter;
            public Task OnHttp429Async() => HandleConnectRateLimitedAsync();
        }

        [TestCase(null)]
        [TestCase(30)]
        [NonParallelizable]
        public async Task ExistingSpotSocketObservesCooldownWithoutBlockingFutures(int? overrideSeconds)
        {
            var previous = CoinWExchange.RateLimiter;
            try
            {
                var limits = new CoinWRateLimiters();
                CoinWExchange.RateLimiter = limits;
                var options = new CoinWSocketOptions();
                if (overrideSeconds.HasValue)
                    options.ConnectDelayAfterRateLimited = TimeSpan.FromSeconds(overrideSeconds.Value);

                using var api = new TestSpotApi(options.Set(new CoinWSocketOptions()));
                var gate = api.GetSocketGate();
                Assert.That(gate, Is.SameAs(limits.SpotSocket));
                Assert.That(await gate.GetRetryAfterTime(), Is.Null);

                var before = DateTime.UtcNow;
                await api.OnHttp429Async();

                Assert.That(await gate.GetRetryAfterTime(), Is.GreaterThanOrEqualTo(before.AddSeconds(overrideSeconds ?? 5)));
                Assert.That(await limits.FuturesSocket.GetRetryAfterTime(), Is.Null);
            }
            finally
            {
                CoinWExchange.RateLimiter = previous;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task AnotherSocketDisconnectingDoesNotClearTheCooldown(bool futures)
        {
            var limits = new CoinWRateLimiters();
            var gate = futures ? limits.FuturesSocket : limits.SpotSocket;
            var until = DateTime.UtcNow.AddSeconds(5);
            await gate.SetRetryAfterGuardAsync(until, RateLimitItemType.Connection);

            // CEN resets requests on disconnect and refunds connections that received no HTTP response.
            await gate.ResetAsync(RateLimitItemType.Request, Socket(1), null, null, null, CancellationToken.None);
            Assert.That(await gate.GetRetryAfterTime(), Is.EqualTo(until));
            await gate.ResetAsync(RateLimitItemType.Connection, Socket(2), null, null, 1, CancellationToken.None);
            Assert.That(await gate.GetRetryAfterTime(), Is.EqualTo(until));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RejectedSubscriptionReturnsExchangeError(bool futures)
        {
            var message = new CoinWSocketResponse<CoinWSubscriptionResponse>
            {
                Data = new CoinWSubscriptionResponse { Success = false, ErrorCode = 29001, ErrorMessage = "API access frequently" }
            };
            var result = futures
                ? new CoinWFuturesQuery<CoinWSubscriptionResponse>(new CoinWFuturesSocketRequest { Parameters = new() }, false)
                    .HandleMessage(null!, default, "reply", message)
                : new CoinWSpotQuery<CoinWSubscriptionResponse>(new CoinWSpotSocketRequest { Parameters = new() }, false)
                    .HandleMessage(null!, default, "reply", message);

            Assert.That(result.Success, Is.False);
            Assert.That(result.Error!.ErrorType, Is.EqualTo(ErrorType.RateLimitRequest));
            Assert.That(result.Error.ErrorCode, Is.EqualTo("29001"));
            Assert.That(result.Error.Message, Is.EqualTo(message.Data.ErrorMessage));
            Assert.That(result.OriginalData, Is.EqualTo("reply"));
        }

        [Test]
        public void RejectedSubscriptionWithoutErrorCodeStillFails()
        {
            var query = new CoinWSpotQuery<CoinWSubscriptionResponse>(new CoinWSpotSocketRequest { Parameters = new() }, false);
            var message = new CoinWSocketResponse<CoinWSubscriptionResponse> { Data = new() { Success = false } };

            var result = query.HandleMessage(null!, default, null, message);

            Assert.That(result.Success, Is.False);
            Assert.That(result.Error!.ErrorCode, Is.Null);
        }

        [Test]
        public Task ReconnectingSocketsShareTheTickerWindow()
            => CheckWindow(CoinWFuturesSocketChannel.Ticker, "ticker_swap", 3);

        [Test]
        public Task ReconnectingSocketsShareTheDepthWindow()
            => CheckWindow(CoinWFuturesSocketChannel.Depth, "depth", 10);

        [Test]
        public Task ReconnectingSocketsShareTheTradeWindow()
            => CheckWindow(CoinWFuturesSocketChannel.Trades, "fills", 50);

        private static async Task CheckWindow(CoinWFuturesSocketChannel channel, string topic, int limit)
        {
            var gate = new CoinWRateLimiters().FuturesSocket;
            var first = Socket(1);
            var second = Socket(2);
            var subscription = new CoinWFuturesSubscription<object>(NullLogger.Instance, channel, "BTC", (_, _, _) => { });
            var query = subscription.CreateSubscriptionQuery(null!)!;
            var weight = query.Weight;
            Assert.That(((CoinWFuturesSocketRequest)query.Request).Parameters.Type, Is.EqualTo(topic));
            async Task<bool> Send(RequestDefinition socket, int queryWeight)
                => (await gate.ProcessAsync(NullLogger.Instance, 1, RateLimitItemType.Request, socket, null,
                    queryWeight, RateLimitingBehaviour.Fail, null, 1, CancellationToken.None)).Success;

            for (var i = 0; i < limit; i++)
                Assert.That(await Send(i % 2 == 0 ? first : second, weight), Is.True);

            // CEN resets the disconnecting socket's request guards before resubscribing.
            await gate.ResetAsync(RateLimitItemType.Request, first, null, null, null, CancellationToken.None);
            Assert.That(await Send(first, subscription.CreateSubscriptionQuery(null!)!.Weight), Is.False);
            Assert.That(await Send(second, subscription.CreateUnsubscriptionQuery(null!)!.Weight), Is.False);
            var other = channel == CoinWFuturesSocketChannel.Depth ? CoinWFuturesSocketChannel.Trades : CoinWFuturesSocketChannel.Depth;
            Assert.That(await Send(second, other.Weight), Is.True);
            Assert.That(await Send(first, new CoinWPingQuery().Weight), Is.True);

            using var cancellation = new CancellationTokenSource();
            var pending = gate.ProcessAsync(NullLogger.Instance, 2, RateLimitItemType.Request, second, null,
                weight, RateLimitingBehaviour.Wait, null, 1, cancellation.Token);
            Assert.That(pending.IsCompleted, Is.False);
            cancellation.Cancel();
            Assert.That((await pending).Success, Is.False);
        }

        [Test]
        public async Task FuturesSocketsCanReconnectTogether()
        {
            var gate = new CoinWRateLimiters().FuturesSocket;
            async Task<bool> Connect(RequestDefinition socket)
                => (await gate.ProcessAsync(NullLogger.Instance, 1, RateLimitItemType.Connection, socket, null,
                    1, RateLimitingBehaviour.Fail, null, 1, CancellationToken.None)).Success;

            Assert.That(await Connect(Socket(1)), Is.True);
            Assert.That(await Connect(Socket(2)), Is.True);
        }
    }
}
