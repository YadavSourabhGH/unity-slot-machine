using System;

namespace PocketArcade.Core
{
    public enum SessionState { Ready, Spinning }

    /// <summary>Owns the transaction boundary: one debit and at most one settlement per spin.</summary>
    public sealed class SlotSession
    {
        private readonly SlotRules rules;
        private readonly RandomOutcomeGenerator generator;
        private int[] pendingSymbols;

        public long Balance { get; private set; }
        public int LastPayout { get; private set; }
        public int SpinsPlayed { get; private set; }
        public SessionState State { get; private set; }
        public bool CanSpin => State == SessionState.Ready && Balance >= rules.Bet;

        public SlotSession(SlotRules rules, IRandomSource random)
        {
            this.rules = rules ?? throw new ArgumentNullException(nameof(rules));
            generator = new RandomOutcomeGenerator(random, rules.SymbolCount);
            Reset();
        }

        public bool TryBeginSpin(out int[] animationTargets)
        {
            animationTargets = null;
            if (!CanSpin) return false;

            // Generate before debiting so an invalid source cannot take credits.
            pendingSymbols = generator.Generate();
            animationTargets = (int[])pendingSymbols.Clone();
            Balance -= rules.Bet;
            LastPayout = 0;
            State = SessionState.Spinning;
            return true;
        }

        public bool TryCompleteSpin(out int payout)
        {
            payout = 0;
            if (State != SessionState.Spinning) return false;

            payout = rules.Evaluate(pendingSymbols);
            Balance = checked(Balance + payout);
            LastPayout = payout;
            SpinsPlayed++;
            pendingSymbols = null;
            State = SessionState.Ready;
            return true;
        }

        public bool Reset()
        {
            if (State == SessionState.Spinning) return false;
            Balance = rules.StartingBalance;
            LastPayout = 0;
            SpinsPlayed = 0;
            State = SessionState.Ready;
            return true;
        }
    }
}
