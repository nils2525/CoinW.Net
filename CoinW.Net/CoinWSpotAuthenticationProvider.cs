using CoinW.Net.Objects.Sockets;
using CryptoExchange.Net;
using CryptoExchange.Net.Authentication;
using CryptoExchange.Net.Clients;
using CryptoExchange.Net.Objects;
using CryptoExchange.Net.Sockets;
using CryptoExchange.Net.Sockets.Default;
using System;
using System.Collections.Generic;

namespace CoinW.Net
{
    internal class CoinWSpotAuthenticationProvider : AuthenticationProvider<CoinWCredentials, CoinWCredentials>
    {
        public CoinWSpotAuthenticationProvider(CoinWCredentials credentials) : base(credentials, credentials)
        {
        }

        public override void ProcessRequest(RestApiClient apiClient, RestRequestConfiguration request)
        {
            if (!request.RequestDefinition.Authenticated)
                return;

            request.QueryParameters ??= new Parameters(CoinWExchange._parameterSerializationSettings);
            request.QueryParameters["api_key"] = Credential.Key;
            request.QueryParameters["timestamp"] = GetMillisecondTimestamp(apiClient, false);
            request.QueryParameters["nonce"] = Guid.NewGuid().ToString();

            // Sign the unescaped values, including command, before the client URL-encodes the query.
            var parameters = new SortedDictionary<string, object>(request.QueryParameters, StringComparer.Ordinal);
            parameters.Remove("sign");
            var payload = parameters.CreateParamString(false, request.ArraySerialization);
            request.QueryParameters["sign"] = SignHMACSHA256(payload, SignOutputType.Hex).ToUpperInvariant();
        }

        public override Query? GetAuthenticationQuery(SocketApiClient apiClient, SocketConnection connection, Dictionary<string, object?>? context = null)
        {
            return new CoinWLoginQuery(apiClient, Credential.Key, Credential.Secret);
        }
    }
}
