using CryptoExchange.Net.Objects;
using CryptoExchange.Net.Objects.Errors;
using System.Text.Json.Serialization;

namespace CoinW.Net.Objects.Internal
{
    internal record CoinWSubscriptionResponse
    {
        [JsonPropertyName("result")]
        public bool Success { get; set; }
        [JsonPropertyName("errorCode")]
        public int? ErrorCode { get; set; }
        [JsonPropertyName("errorMsg")]
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Accepts a subscription or unsubscription only when CoinW confirms it.
        /// </summary>
        internal static CallResult<T> GetResult<T>(T? response, ErrorMapping errors, string? originalData) where T : CoinWSubscriptionResponse
        {
            if (response?.Success == true)
                return CallResult<T>.Ok(response, originalData);

            var message = response?.ErrorMessage ?? "Subscription request rejected";
            var error = response?.ErrorCode is int code
                ? new ServerError(code, errors.GetErrorInfo(code.ToString(), message))
                : new ServerError(ErrorInfo.Unknown with { Message = message });
            return CallResult<T>.Fail(error, originalData);
        }
    }
}
