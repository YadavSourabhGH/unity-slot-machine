using System;
using System.Collections.Generic;

namespace PocketArcade.Core
{
    /// <summary>Pure C# rules shared by the Unity game and standalone verification.</summary>
    public sealed class SlotRules
    {
        public const int ReelCount = 3;
        private readonly int[] multipliers;

        public int SymbolCount => multipliers.Length;
        public int Bet { get; }
        public int StartingBalance { get; }

        public SlotRules(int startingBalance, int bet, IReadOnlyList<int> payoutMultipliers)
        {
            if (bet <= 0 || startingBalance < bet)
                throw new ArgumentOutOfRangeException(nameof(bet), "Starting balance must cover a positive bet.");
            if (payoutMultipliers == null || payoutMultipliers.Count < 2)
                throw new ArgumentException("At least two symbols are required.", nameof(payoutMultipliers));

            multipliers = new int[payoutMultipliers.Count];
            for (int i = 0; i < multipliers.Length; i++)
            {
                if (payoutMultipliers[i] <= 0)
                    throw new ArgumentOutOfRangeException(nameof(payoutMultipliers));
                // Fail at configuration time, not in the middle of a spin.
                checked { _ = payoutMultipliers[i] * bet; }
                multipliers[i] = payoutMultipliers[i];
            }

            Bet = bet;
            StartingBalance = startingBalance;
        }

        public int MultiplierFor(int symbolId)
        {
            ValidateSymbol(symbolId);
            return multipliers[symbolId];
        }

        public int Evaluate(IReadOnlyList<int> symbols)
        {
            if (symbols == null || symbols.Count != ReelCount)
                throw new ArgumentException("Exactly three reel outcomes are required.", nameof(symbols));

            for (int i = 0; i < symbols.Count; i++)
                ValidateSymbol(symbols[i]);

            return symbols[0] == symbols[1] && symbols[1] == symbols[2]
                ? checked(Bet * multipliers[symbols[0]])
                : 0;
        }

        private void ValidateSymbol(int id)
        {
            if (id < 0 || id >= SymbolCount)
                throw new ArgumentOutOfRangeException(nameof(id));
        }
    }
}
