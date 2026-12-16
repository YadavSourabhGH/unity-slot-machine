using System;
using PocketArcade.Core;

internal static class Program
{
    private static int assertions;
    private static readonly int[] Multipliers = { 25, 5, 10, 15 };

    private static void Main()
    {
        AllCombinations();
        SpinTransaction();
        InsufficientFunds();
        InvalidConfigurationAndInputs();
        InvalidRandomSourceDoesNotDebit();
        SeededReplay();
        DistributionDiagnostic();
        LongSession();
        Console.WriteLine("PASS: " + assertions + " assertions across 8 suites.");
    }

    private static SlotRules Rules(int balance = 1000) => new SlotRules(balance, 10, Multipliers);

    private static void AllCombinations()
    {
        var rules = Rules();
        int wins = 0;
        for (int a = 0; a < 4; a++)
        for (int b = 0; b < 4; b++)
        for (int c = 0; c < 4; c++)
        {
            int expected = a == b && b == c ? Multipliers[a] * 10 : 0;
            int actual = rules.Evaluate(new[] { a, b, c });
            Equal(expected, actual, "Every possible combination has its correct payout");
            if (actual > 0) wins++;
        }
        Equal(4, wins, "Four winning outcomes among 64 combinations");
    }

    private static void SpinTransaction()
    {
        var session = new SlotSession(Rules(), new SequenceRandom(0, 0, 0));
        True(!session.TryCompleteSpin(out _), "Cannot settle an idle session");
        True(session.TryBeginSpin(out var targets), "Accept a funded spin");
        Equal(990L, session.Balance, "One debit");
        Equal(SessionState.Spinning, session.State, "Locked while spinning");
        for (int i = 0; i < 100; i++)
            True(!session.TryBeginSpin(out _), "Rapid input cannot start extra spins");
        True(!session.Reset(), "Reset cannot abandon an unsettled bet");
        targets[0] = 3;
        True(session.TryCompleteSpin(out int payout), "Settle the spin");
        Equal(250, payout, "Animation cannot mutate authoritative outcome");
        Equal(1240L, session.Balance, "Gross payout accounting");
        Equal(1, session.SpinsPlayed, "One completed round");
        True(!session.TryCompleteSpin(out _), "Cannot double-settle");
        Equal(1240L, session.Balance, "Duplicate settlement cannot credit");
        True(session.Reset(), "Idle reset succeeds");
        Equal(1000L, session.Balance, "Reset restores credits");
        Equal(0, session.LastPayout, "Reset clears payout");
        Equal(0, session.SpinsPlayed, "Reset clears counter");
        True(session.TryBeginSpin(out _), "Can spin after reset");
        Equal(0, session.LastPayout, "New spin clears old payout");
    }

    private static void InsufficientFunds()
    {
        var session = new SlotSession(Rules(10), new SequenceRandom(0, 1, 2));
        True(session.TryBeginSpin(out _), "Exact-bet balance is allowed");
        Equal(0L, session.Balance, "Debit to zero");
        True(session.TryCompleteSpin(out int payout), "Settle loss");
        Equal(0, payout, "Losing payout is zero");
        True(!session.CanSpin, "Zero balance blocks another spin");
        True(!session.TryBeginSpin(out _), "Cannot spend below zero");
        Equal(0L, session.Balance, "Blocked attempt preserves balance");
        True(session.Reset(), "Can reset after depletion");
        Equal(10L, session.Balance, "Configured starting balance restored");

        session = new SlotSession(Rules(15), new SequenceRandom(0, 1, 2));
        session.TryBeginSpin(out _);
        session.TryCompleteSpin(out _);
        Equal(5L, session.Balance, "Remainder below bet preserved");
        True(!session.CanSpin, "Positive insufficient balance also blocks");
    }

    private static void InvalidConfigurationAndInputs()
    {
        Throws<ArgumentOutOfRangeException>(() => new SlotRules(1000, 0, Multipliers));
        Throws<ArgumentOutOfRangeException>(() => new SlotRules(5, 10, Multipliers));
        Throws<ArgumentException>(() => new SlotRules(1000, 10, new[] { 1 }));
        Throws<ArgumentException>(() => new SlotRules(1000, 10, null));
        Throws<ArgumentOutOfRangeException>(() => new SlotRules(1000, 10, new[] { 0, 1 }));
        Throws<OverflowException>(() => new SlotRules(1000, 10, new[] { int.MaxValue, 1 }));
        Throws<ArgumentException>(() => Rules().Evaluate(new[] { 1, 1 }));
        Throws<ArgumentException>(() => Rules().Evaluate(null));
        Throws<ArgumentOutOfRangeException>(() => Rules().Evaluate(new[] { 0, 1, 4 }));
        Throws<ArgumentOutOfRangeException>(() => Rules().Evaluate(new[] { -1, 0, 0 }));
        Throws<ArgumentNullException>(() => new RandomOutcomeGenerator(null, 4));
        Throws<ArgumentOutOfRangeException>(() => new RandomOutcomeGenerator(new SystemRandomSource(1), 1));
        var input = new[] { 25, 5, 10, 15 };
        var rules = new SlotRules(1000, 10, input);
        input[0] = 1;
        Equal(250, rules.Evaluate(new[] { 0, 0, 0 }), "Rule configuration is defensively copied");
    }

    private static void InvalidRandomSourceDoesNotDebit()
    {
        var session = new SlotSession(Rules(), new SequenceRandom(4));
        Throws<InvalidOperationException>(() => session.TryBeginSpin(out _));
        Equal(1000L, session.Balance, "RNG failure cannot consume credits");
        Equal(SessionState.Ready, session.State, "RNG failure cannot lock game");
    }

    private static void SeededReplay()
    {
        var first = new RandomOutcomeGenerator(new SystemRandomSource(12345), 4);
        var second = new RandomOutcomeGenerator(new SystemRandomSource(12345), 4);
        for (int i = 0; i < 1000; i++)
        {
            int[] a = first.Generate();
            int[] b = second.Generate();
            for (int reel = 0; reel < 3; reel++) Equal(a[reel], b[reel], "Seeded outcomes reproduce");
        }
    }

    private static void DistributionDiagnostic()
    {
        const int samples = 100000;
        var generator = new RandomOutcomeGenerator(new SystemRandomSource(76342), 4);
        var counts = new int[3, 4];
        int wins = 0;
        var rules = Rules();
        for (int i = 0; i < samples; i++)
        {
            int[] result = generator.Generate();
            for (int reel = 0; reel < 3; reel++) counts[reel, result[reel]]++;
            if (rules.Evaluate(result) > 0) wins++;
        }
        for (int reel = 0; reel < 3; reel++)
        for (int symbol = 0; symbol < 4; symbol++)
            True(Math.Abs(counts[reel, symbol] - samples / 4) < samples * 0.01,
                "Seeded sample detects gross symbol bias");
        True(wins > 5750 && wins < 6750, "Win frequency is near theoretical 6.25%");
        Console.WriteLine("RNG diagnostic: " + wins + " wins / " + samples + " (not a fairness certification).");
    }

    private static void LongSession()
    {
        var rules = Rules(1000000);
        var session = new SlotSession(rules, new SystemRandomSource(431));
        long expected = rules.StartingBalance;
        for (int spin = 0; spin < 10000; spin++)
        {
            True(session.TryBeginSpin(out var result), "Soak test begins each spin");
            expected -= rules.Bet;
            Equal(expected, session.Balance, "Soak debit matches ledger");
            True(session.TryCompleteSpin(out int payout), "Soak test settles each spin");
            Equal(rules.Evaluate(result), payout, "Soak payout matches rules");
            expected += payout;
            Equal(expected, session.Balance, "Soak balance matches ledger");
        }
        Equal(10000, session.SpinsPlayed, "Soak test completed 10,000 rounds");
    }

    private static void True(bool condition, string message)
    {
        assertions++;
        if (!condition) throw new Exception(message);
    }

    private static void Equal<T>(T expected, T actual, string message)
    {
        assertions++;
        if (!Equals(expected, actual)) throw new Exception(message + ": expected " + expected + ", got " + actual);
    }

    private static void Throws<T>(Action action) where T : Exception
    {
        assertions++;
        try { action(); } catch (T) { return; }
        throw new Exception("Expected " + typeof(T).Name);
    }

    private sealed class SequenceRandom : IRandomSource
    {
        private readonly int[] values;
        private int index;
        public SequenceRandom(params int[] values) { this.values = values; }
        public int Next(int exclusiveMaximum) => values[index++ % values.Length];
    }
}
