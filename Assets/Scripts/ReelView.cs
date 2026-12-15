using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyReels
{
    // A masked five-cell strip. The easing changes the strip's position continuously;
    // only off-center cells are recycled, so there is no symbol snap at each step.
    public sealed class ReelView
    {
        private const float CellHeight = 67f;
        private readonly RectTransform[] cells = new RectTransform[5];
        private readonly Text[] labels = new Text[5];
        private readonly Image[] backgrounds = new Image[5];
        private readonly Image border;
        private int currentIndex;

        public ReelView(Transform parent, int reelIndex, float horizontalPosition)
        {
            var frame = SlotUi.Box(parent, "Reel " + (reelIndex + 1),
                new Vector2(horizontalPosition, 5), new Vector2(204, 194), SlotUi.Gold);
            border = frame.GetComponent<Image>();
            var viewport = SlotUi.Box(frame, "Masked symbol window", Vector2.zero,
                new Vector2(194, 184), SlotUi.Recess);
            viewport.gameObject.AddComponent<RectMask2D>();

            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = SlotUi.Box(viewport, "Symbol cell " + i, Vector2.zero,
                    new Vector2(182, 61), SlotUi.Cabinet);
                backgrounds[i] = cells[i].GetComponent<Image>();
                labels[i] = SlotUi.Label(cells[i], "Symbol name", "", Vector2.zero,
                    new Vector2(170, 59), 22, SlotUi.Cream, FontStyle.Bold);
            }

            currentIndex = reelIndex;
            DrawAt(currentIndex, 0f);
        }

        public void SetWinningHighlight(bool winning)
        {
            border.color = winning ? SlotUi.FromHex("#FFF3A2") : SlotUi.Gold;
        }

        public IEnumerator SpinTo(SymbolId target, float duration, int rotations)
        {
            int count = SlotMachine.Symbols.Count;
            int targetIndex = (int)target;
            int distance = (targetIndex - currentIndex + count) % count;
            int steps = rotations * count + distance;
            int startIndex = currentIndex;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // Ease out into the exact chosen symbol, with no last-frame teleport.
                float position = steps * (1f - Mathf.Pow(1f - t, 2.6f));
                int wholeSteps = Mathf.Min(Mathf.FloorToInt(position), steps);
                DrawAt(startIndex + wholeSteps, position - wholeSteps);
                yield return null;
            }

            currentIndex = targetIndex;
            DrawAt(currentIndex, 0f);
        }

        private void DrawAt(int baseIndex, float fraction)
        {
            int count = SlotMachine.Symbols.Count;
            for (int i = 0; i < cells.Length; i++)
            {
                int index = ((baseIndex + i - 2) % count + count) % count;
                SymbolDefinition symbol = SlotMachine.Symbols[index];
                cells[i].anchoredPosition = new Vector2(0, (i - 2 - fraction) * CellHeight);
                labels[i].text = symbol.Label;
                backgrounds[i].color = SymbolColor(symbol.Id);
                labels[i].color = symbol.Id == SymbolId.Lemon ? SlotUi.Ink : SlotUi.Cream;
            }
        }

        private static Color SymbolColor(SymbolId symbol)
        {
            switch (symbol)
            {
                case SymbolId.Cherry: return SlotUi.FromHex("#AA3858");
                case SymbolId.Lemon: return SlotUi.FromHex("#F4D66F");
                case SymbolId.Bell: return SlotUi.FromHex("#9C6BCE");
                case SymbolId.Seven: return SlotUi.FromHex("#356C9B");
                default: return SlotUi.FromHex("#319E9D");
            }
        }
    }
}
