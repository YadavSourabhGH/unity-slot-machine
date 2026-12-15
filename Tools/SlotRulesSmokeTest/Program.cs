using LuckyReels;

static void Check(bool condition, string message)
{
    if (!condition)
        throw new Exception(message);
}

var definitions = SlotMachine.Symbols;
Check(definitions.Sum(symbol => symbol.Weight) == 100, "Weights must total 100.");
foreach (SymbolDefinition definition in definitions)
{
    var line = new[] { definition.Id, definition.Id, definition.Id };
    Check(SlotMachine.CalculateAward(line) == SlotMachine.Bet * definition.Multiplier,
        "Incorrect payout for " + definition.Label);
}

Check(SlotMachine.CalculateAward(new[]
{
    SymbolId.Cherry, SymbolId.Lemon, SymbolId.Cherry
}) == 0, "Mixed symbols must not pay.");

var game = new SlotMachine(new SequenceRandom(29, 30, 99));
Check(game.TrySpin(out SpinResult result), "Expected a spin.");
Check(result.Symbols.SequenceEqual(new[]
{
    SymbolId.Cherry, SymbolId.Lemon, SymbolId.Diamond
}), "Weight boundaries are wrong.");
Check(result.Balance == 190 && !result.IsWin, "Losing balance is wrong.");

var jackpot = new SlotMachine(new SequenceRandom(90, 95, 99));
Check(jackpot.TrySpin(out result) && result.Award == 500 && result.Balance == 690,
    "Jackpot settlement is wrong.");

var empty = new SlotMachine(new SequenceRandom(), 9);
Check(!empty.TrySpin(out _) && empty.Balance == 9, "Insufficient credits changed the balance.");
empty.RefillDemoCredits();
Check(empty.Balance == SlotMachine.StartingBalance, "Demo refill failed.");

using var random = new CryptoRandomSource();
for (int i = 0; i < 10000; i++)
    Check(random.Next(100) is >= 0 and < 100, "RNG produced an out-of-range sample.");

Console.WriteLine("Slot rules smoke test passed.");

sealed class SequenceRandom : IRandomSource
{
    private readonly Queue<int> values;
    public SequenceRandom(params int[] values) => this.values = new Queue<int>(values);
    public int Next(int exclusiveMaximum)
    {
        if (exclusiveMaximum != 100)
            throw new Exception("Unexpected weight total.");
        return values.Dequeue();
    }
}
