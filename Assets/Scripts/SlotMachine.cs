using System;
using System.Collections.Generic;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace LuckyReels
{
    public enum SymbolId
    {
        Cherry,
        Lemon,
        Bell,
        Seven,
        Diamond
    }

    public struct SymbolDefinition
    {
        public readonly SymbolId Id;
        public readonly string Label;
        public readonly int Weight;
        public readonly int Multiplier;

        public SymbolDefinition(SymbolId id, string label, int weight, int multiplier)
        {
            Id = id;
            Label = label;
            Weight = weight;
            Multiplier = multiplier;
        }
    }

    public interface IRandomSource
    {
        // Returns an integer in [0, exclusiveMaximum).
        int Next(int exclusiveMaximum);
    }

    // Avoids modulo bias: discard the small remainder of the 32-bit range before reducing.
    // Cryptographic randomness is not required for a demo, but makes outcomes unpredictable.
    public sealed class CryptoRandomSource : IRandomSource, IDisposable
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern int LuckyReelsRandom32();
#else
        private readonly System.Security.Cryptography.RandomNumberGenerator generator =
            System.Security.Cryptography.RandomNumberGenerator.Create();
        private readonly byte[] bytes = new byte[4];
#endif

        public int Next(int exclusiveMaximum)
        {
            if (exclusiveMaximum <= 0)
                throw new ArgumentOutOfRangeException(nameof(exclusiveMaximum));

            ulong range = 1UL << 32;
            ulong limit = range - range % (uint)exclusiveMaximum;
            uint sample;
            do
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                sample = unchecked((uint)LuckyReelsRandom32());
#else
                generator.GetBytes(bytes);
                sample = BitConverter.ToUInt32(bytes, 0);
#endif
            } while ((ulong)sample >= limit);

            return (int)(sample % (uint)exclusiveMaximum);
        }

        public void Dispose()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            generator.Dispose();
#endif
        }
    }

    public struct SpinResult
    {
        public readonly SymbolId[] Symbols;
        public readonly int Award;
        public readonly int Balance;
        public readonly bool IsWin;

        public SpinResult(SymbolId[] symbols, int award, int balance)
        {
            Symbols = symbols;
            Award = award;
            Balance = balance;
            IsWin = award > 0;
        }
    }

    // Pure game rules; no Unity UI or animation dependencies.
    public sealed class SlotMachine
    {
        public const int ReelCount = 3;
        public const int Bet = 10;
        public const int StartingBalance = 200;

        public static readonly IReadOnlyList<SymbolDefinition> Symbols =
            Array.AsReadOnly(new[]
            {
                new SymbolDefinition(SymbolId.Cherry, "CHERRY", 30, 8),
                new SymbolDefinition(SymbolId.Lemon, "LEMON", 25, 12),
                new SymbolDefinition(SymbolId.Bell, "BELL", 20, 16),
                new SymbolDefinition(SymbolId.Seven, "SEVEN", 15, 24),
                new SymbolDefinition(SymbolId.Diamond, "DIAMOND", 10, 50)
            });

        private readonly IRandomSource random;
        private readonly int totalWeight;

        public int Balance { get; private set; }

        public SlotMachine(IRandomSource random, int startingBalance = StartingBalance)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            if (startingBalance < 0)
                throw new ArgumentOutOfRangeException(nameof(startingBalance));

            Balance = startingBalance;
            foreach (SymbolDefinition symbol in Symbols)
                totalWeight += symbol.Weight;
        }

        public bool CanSpin => Balance >= Bet;

        public bool TrySpin(out SpinResult result)
        {
            if (!CanSpin)
            {
                result = default(SpinResult);
                return false;
            }

            Balance -= Bet;
            var symbols = new SymbolId[ReelCount];
            for (int i = 0; i < ReelCount; i++)
                symbols[i] = DrawSymbol();

            int award = CalculateAward(symbols);
            Balance += award;
            result = new SpinResult(symbols, award, Balance);
            return true;
        }

        public void RefillDemoCredits()
        {
            if (CanSpin)
                throw new InvalidOperationException("Refill is only available when credits run out.");
            Balance = StartingBalance;
        }

        public static int CalculateAward(IReadOnlyList<SymbolId> symbols)
        {
            if (symbols == null || symbols.Count != ReelCount)
                throw new ArgumentException("Exactly three symbols are required.", nameof(symbols));

            if (symbols[0] != symbols[1] || symbols[1] != symbols[2])
                return 0;

            foreach (SymbolDefinition definition in Symbols)
                if (definition.Id == symbols[0])
                    return Bet * definition.Multiplier;

            throw new ArgumentException("Unknown symbol.", nameof(symbols));
        }

        private SymbolId DrawSymbol()
        {
            int roll = random.Next(totalWeight);
            foreach (SymbolDefinition symbol in Symbols)
            {
                if (roll < symbol.Weight)
                    return symbol.Id;
                roll -= symbol.Weight;
            }

            throw new InvalidOperationException("Invalid symbol weights.");
        }
    }
}
