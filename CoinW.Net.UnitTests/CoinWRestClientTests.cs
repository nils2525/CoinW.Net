using CoinW.Net.Clients;
using CryptoExchange.Net.Clients;
using CryptoExchange.Net.Objects;
using CryptoExchange.Net.Testing;
using NUnit.Framework;
using System;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;

namespace CoinW.Net.UnitTests
{
    [TestFixture()]
    public class CoinWRestClientTests
    {
        [Test]
        public void SpotSignatureIncludesCommandAndRefreshesNonce()
        {
            using var client = new CoinWRestClient();
            var provider = new CoinWSpotAuthenticationProvider(new CoinWCredentials("key", "secret"));
            var parameters = new Parameters(CoinWExchange._parameterSerializationSettings)
            {
                { "symbol", "BTC,ETH" },
                { "command", "returnDepositsWithdrawals" }
            };
            var request = new RestRequestConfiguration(
                new RequestDefinition("https://api.coinw.com", "/api/v1/private", HttpMethod.Post) { Authenticated = true },
                parameters, null, null, HttpMethodParameterPosition.InUri, RequestBodyFormat.Json);

            var previousNonce = string.Empty;
            for (var i = 0; i < 2; i++)
            {
                provider.ProcessRequest((RestApiClient)client.SpotApi, request);
                var nonce = parameters["nonce"].ToString();
                Assert.That(Guid.TryParse(nonce, out _), Is.True);
                Assert.That(nonce, Is.Not.EqualTo(previousNonce));
                Assert.That(parameters["timestamp"].ToString(), Does.Match("^[0-9]{13}$"));
                Assert.That(parameters["api_key"], Is.EqualTo("key"));
                var payload = $"api_key=key&command=returnDepositsWithdrawals&nonce={nonce}&symbol=BTC,ETH&timestamp={parameters["timestamp"]}";
                var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes("secret"), Encoding.UTF8.GetBytes(payload));
                Assert.That(parameters["sign"], Is.EqualTo(Convert.ToHexString(expected)));
                Assert.That(request.GetQueryString(), Does.Contain("symbol=BTC%2CETH"));
                previousNonce = nonce;
            }
        }

        [Test]
        public void CheckInterfaces()
        {
            CryptoExchange.Net.Testing.TestHelpers.CheckForMissingRestInterfaces<CoinWRestClient>();
            CryptoExchange.Net.Testing.TestHelpers.CheckForMissingSocketInterfaces<CoinWSocketClient>();
        }

        [Test]
        public void TestSpotRestSharedApiDiscoveryMatchesAggregate()
        {
            var (missingOptions, missingInterfaces) = TestHelpers.ValidateSharedApi(new CoinWRestClient().SpotApi.SharedApi);

            Assert.That(missingOptions, Is.Empty);
            Assert.That(missingInterfaces, Is.Empty);
        }

        [Test]
        public void TestSpotSocketSharedApiDiscoveryMatchesAggregate()
        {
            var (missingOptions, missingInterfaces) = TestHelpers.ValidateSharedApi(new CoinWSocketClient().SpotApi.SharedApi);

            Assert.That(missingOptions, Is.Empty);
            Assert.That(missingInterfaces, Is.Empty);
        }

        [Test]
        public void TestFuturesRestSharedApiDiscoveryMatchesAggregate()
        {
            var (missingOptions, missingInterfaces) = TestHelpers.ValidateSharedApi(new CoinWRestClient().FuturesApi.SharedApi);

            Assert.That(missingOptions, Is.Empty);
            Assert.That(missingInterfaces, Is.Empty);
        }

        [Test]
        public void TestFuturesSocketSharedApiDiscoveryMatchesAggregate()
        {
            var (missingOptions, missingInterfaces) = TestHelpers.ValidateSharedApi(new CoinWSocketClient().FuturesApi.SharedApi);

            Assert.That(missingOptions, Is.Empty);
            Assert.That(missingInterfaces, Is.Empty);
        }

        [Test]
        public void TestSpotRestSharedApiDoesntHaveUnsupportedCapabilities()
        {
            var unsupported = TestHelpers.ValidateUnsupportedCapabilities(new CoinWRestClient().SpotApi.SharedApi);

            Assert.That(unsupported, Is.Empty);
        }

        [Test]
        public void TestSpotSocketSharedApiDoesntHaveUnsupportedCapabilities()
        {
            var unsupported = TestHelpers.ValidateUnsupportedCapabilities(new CoinWSocketClient().SpotApi.SharedApi);

            Assert.That(unsupported, Is.Empty);
        }

        [Test]
        public void TestFuturesRestSharedApiDoesntHaveUnsupportedCapabilities()
        {
            var unsupported = TestHelpers.ValidateUnsupportedCapabilities(new CoinWRestClient().FuturesApi.SharedApi);

            Assert.That(unsupported, Is.Empty);
        }

        [Test]
        public void TestFuturesSocketSharedApiDoesntHaveUnsupportedCapabilities()
        {
            var unsupported = TestHelpers.ValidateUnsupportedCapabilities(new CoinWSocketClient().FuturesApi.SharedApi);

            Assert.That(unsupported, Is.Empty);
        }
    }
}
