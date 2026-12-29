using CoinW.Net.Objects.Sockets;
using CryptoExchange.Net.Objects;
using CryptoExchange.Net.RateLimiting;
using CryptoExchange.Net.RateLimiting.Filters;
using CryptoExchange.Net.RateLimiting.Guards;
using CryptoExchange.Net.RateLimiting.Interfaces;

namespace CoinW.Net
{
    internal sealed class CoinWFuturesRateLimitGuard : IRateLimitGuard
    {
        private readonly RateLimitGuard _guard;
        private readonly int _weight;

        public string Name { get; }
        public string Description => Name + ": " + _guard.Description;

        public CoinWFuturesRateLimitGuard(CoinWFuturesSocketChannel channel)
        {
            Name = channel.Name;
            _weight = channel.Weight;
            _guard = new RateLimitGuard(RateLimitGuard.PerHost, new LimitItemTypeFilter(RateLimitItemType.Request),
                channel.Limit, channel.Period, RateLimitWindowType.Sliding);
        }

        // Each matching subscription consumes one request, regardless of its channel identifier.
        public LimitCheck Check(RateLimitItemType type, RequestDefinition definition, string? apiKey, int requestWeight, string? keySuffix, double allowedRateRatio)
            => requestWeight == _weight ? _guard.Check(type, definition, apiKey, 1, keySuffix, allowedRateRatio) : LimitCheck.NotApplicable;

        public RateLimitState ApplyWeight(RateLimitItemType type, RequestDefinition definition, string? apiKey, int requestWeight, string? keySuffix)
            => requestWeight == _weight ? _guard.ApplyWeight(type, definition, apiKey, 1, keySuffix) : RateLimitState.NotApplied;

        public void Reset(RateLimitItemType type, RequestDefinition definition, string? apiKey, string? keySuffix, int? amount)
        {
            // Closing one socket does not reset the exchange's per-IP window.
        }
    }
}
