using System;
using System.Collections.Generic;
using LuckyReels;
using NUnit.Framework;

public sealed class SlotMachineTests
{
    private sealed class SequenceRandom : IRandomSource
    {
        private readonly Queue<int> values;

        public SequenceRandom(params int[] values)
        {
            this.values = new Queue<int>(values);
        }

        public int Next(int exclusiveMaximum)
        {
            Assert.AreEqual(100, exclusiveMaximum);
            return values.Dequeue();
        }
    }

    [Test]
    public void ThreeMatchingSymbolsPayTheirConfiguredMultiplier()
    {
        foreach (SymbolDefinition symbol in SlotMachine.Symbols)
        {
            var line = new[] { symbol.Id, symbol.Id, symbol.Id };
            Assert.AreEqual(SlotMachine.Bet * symbol.Multiplier, SlotMachine.CalculateAward(line));
        }
    }

    [Test]
    public void MixedSymbolsNeverPay()
    {
        Assert.AreEqual(0, SlotMachine.CalculateAward(
            new[] { SymbolId.Cherry, SymbolId.Cherry, SymbolId.Diamond }));
    }

    [Test]
    public void WeightBoundariesAndIndependentReelsAreApplied()
    {
        var game = new SlotMachine(new SequenceRandom(29, 30, 99));
        Assert.IsTrue(game.TrySpin(out SpinResult result));
        CollectionAssert.AreEqual(
            new[] { SymbolId.Cherry, SymbolId.Lemon, SymbolId.Diamond }, result.Symbols);
        Assert.IsFalse(result.IsWin);
        Assert.AreEqual(190, result.Balance);
    }

    [Test]
    public void WinningSpinDeductsBetAndCreditsAwardOnce()
    {
        var game = new SlotMachine(new SequenceRandom(90, 95, 99));
        Assert.IsTrue(game.TrySpin(out SpinResult result));
        Assert.AreEqual(500, result.Award);
        Assert.AreEqual(690, result.Balance);
        Assert.AreEqual(result.Balance, game.Balance);
    }

    [Test]
    public void InsufficientCreditsCannotSpinAndCanBeRefilledForDemo()
    {
        var game = new SlotMachine(new SequenceRandom(), 9);
        Assert.IsFalse(game.TrySpin(out _));
        Assert.AreEqual(9, game.Balance);
        game.RefillDemoCredits();
        Assert.AreEqual(SlotMachine.StartingBalance, game.Balance);
    }

    [Test]
    public void InvalidPayoutLinesAreRejected()
    {
        Assert.Throws<ArgumentException>(() => SlotMachine.CalculateAward(new[] { SymbolId.Cherry }));
    }
}
