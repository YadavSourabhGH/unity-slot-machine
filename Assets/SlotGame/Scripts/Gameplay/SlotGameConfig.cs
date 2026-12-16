using System;
using PocketArcade.Core;
using UnityEngine;

namespace PocketArcade
{
    [Serializable]
    public sealed class SymbolDefinition
    {
        public string displayName;
        public Sprite sprite;
        [Min(1)] public int payoutMultiplier;
    }

    [CreateAssetMenu(menuName = "Pocket Arcade/Game Configuration")]
    public sealed class SlotGameConfig : ScriptableObject
    {
        [Min(1)] public int startingCredits = 1000;
        [Min(1)] public int bet = 10;
        [Range(1f, 4f)] public float spinDuration = 2f;
        [Range(0.1f, 0.5f)] public float stopInterval = 0.25f;
        public Sprite cabinet;
        public SymbolDefinition[] symbols;

        public SlotRules CreateRules()
        {
            if (cabinet == null) throw new InvalidOperationException("Cabinet artwork is missing.");
            if (symbols == null || symbols.Length < 2)
                throw new InvalidOperationException("Configure at least two symbols.");
            if (spinDuration < 1f || stopInterval < 0.1f)
                throw new InvalidOperationException("Invalid animation timing.");

            var multipliers = new int[symbols.Length];
            for (int i = 0; i < symbols.Length; i++)
            {
                if (symbols[i] == null || symbols[i].sprite == null ||
                    string.IsNullOrWhiteSpace(symbols[i].displayName))
                    throw new InvalidOperationException("Each symbol needs artwork and a name.");
                multipliers[i] = symbols[i].payoutMultiplier;
            }
            return new SlotRules(startingCredits, bet, multipliers);
        }
    }
}
