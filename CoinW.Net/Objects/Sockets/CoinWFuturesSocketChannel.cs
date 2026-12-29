using System;

namespace CoinW.Net.Objects.Sockets
{
    // The send queue passes only the query weight to the gate. Reserve 1 for ordinary
    // messages and use distinct weights to identify channels with their own limits.
    internal sealed class CoinWFuturesSocketChannel
    {
        public static readonly CoinWFuturesSocketChannel Ticker = new("ticker_swap", 2, 3, TimeSpan.FromSeconds(1));
        public static readonly CoinWFuturesSocketChannel Depth = new("depth", 3, 10, TimeSpan.FromSeconds(2));
        public static readonly CoinWFuturesSocketChannel Trades = new("fills", 4, 50, TimeSpan.FromSeconds(2));

        public string Name { get; }
        public int Weight { get; }
        public int Limit { get; }
        public TimeSpan Period { get; }

        private CoinWFuturesSocketChannel(string name, int weight, int limit, TimeSpan period)
        {
            Name = name;
            Weight = weight;
            Limit = limit;
            Period = period;
        }
    }
}
