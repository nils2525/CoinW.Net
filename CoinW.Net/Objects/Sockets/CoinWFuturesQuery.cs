using CryptoExchange.Net.Objects;
using CryptoExchange.Net.Sockets;
using CoinW.Net.Objects.Internal;
using CryptoExchange.Net.Converters.SystemTextJson;
using System;
using CryptoExchange.Net.Sockets.Default;
using CryptoExchange.Net.Sockets.Default.Routing;

namespace CoinW.Net.Objects.Sockets
{
    internal class CoinWFuturesQuery<T> : Query<T> where T : CoinWSubscriptionResponse
    {
        public CoinWFuturesQuery(CoinWFuturesSocketRequest request, bool authenticated, int weight = 1) : base(request, authenticated, weight)
        {
            MessageRouter = MessageRouter.CreateForQuery<CoinWSocketResponse<T>, T>("SubResponse", request.Parameters.Type + request.Parameters.PairCode?.ToLowerInvariant() + EnumConverter.GetString(request.Parameters.Interval), HandleMessage);
        }

        public CallResult<T> HandleMessage(SocketConnection connection, DateTime receiveTime, string? originalData, CoinWSocketResponse<T> message)
        {
            return CoinWSubscriptionResponse.GetResult(message.Data, CoinWErrors.FuturesErrors, originalData);
        }
    }
}
