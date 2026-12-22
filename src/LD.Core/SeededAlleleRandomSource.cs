using System;

namespace LivestockDynasty.Core
{
    /// <summary>Seeded pseudo-random source; use the same seed to reproduce a breeding roll.</summary>
    public sealed class SeededAlleleRandomSource : IAlleleRandomSource
    {
        private readonly Random _random;
        public SeededAlleleRandomSource(int seed) { _random = new Random(seed); }
        public int NextAlleleIndex() => _random.Next(0, 2);
    }
}
