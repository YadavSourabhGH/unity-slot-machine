using System;

namespace PocketArcade.Core
{
    public interface IRandomSource
    {
        int Next(int exclusiveMaximum);
    }

    /// <summary>
    /// A single PRNG per session. Never reseed on a click or use animation timing
    /// to determine an outcome. A seeded source can be injected in tests.
    /// </summary>
    public sealed class SystemRandomSource : IRandomSource
    {
        private readonly Random random;

        public SystemRandomSource() { random = new Random(); }
        public SystemRandomSource(int seed) { random = new Random(seed); }
        public int Next(int exclusiveMaximum) => random.Next(exclusiveMaximum);
    }

    public sealed class RandomOutcomeGenerator
    {
        private readonly IRandomSource random;
        private readonly int symbolCount;

        public RandomOutcomeGenerator(IRandomSource random, int symbolCount)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            if (symbolCount < 2) throw new ArgumentOutOfRangeException(nameof(symbolCount));
            this.symbolCount = symbolCount;
        }

        public int[] Generate()
        {
            var result = new int[SlotRules.ReelCount];
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = random.Next(symbolCount);
                if (result[i] < 0 || result[i] >= symbolCount)
                    throw new InvalidOperationException("Random source returned an invalid symbol.");
            }
            return result;
        }
    }
}
