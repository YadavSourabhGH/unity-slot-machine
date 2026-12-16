using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    /// <summary>
    /// Five recycled images form a continuous strip. The final symbol is assigned
    /// before it enters the window, so stopping never requires a visible sprite swap.
    /// </summary>
    public sealed class ReelController : MonoBehaviour
    {
        private const int PoolSize = 5;
        private const float CellHeight = 104f;
        private readonly Image[] images = new Image[PoolSize];
        private readonly RectTransform[] positions = new RectTransform[PoolSize];
        private readonly int[] assignedCells = new int[PoolSize];
        private SymbolDefinition[] symbols;
        private int initialSymbol;
        private int finalSymbol;
        private int finalCell;
        private int reelIndex;
        public bool IsSpinning { get; private set; }

        public void Initialize(SymbolDefinition[] definitions, int index)
        {
            symbols = definitions;
            reelIndex = index;
            for (int i = 0; i < PoolSize; i++)
            {
                var item = new GameObject("Pooled symbol " + i, typeof(RectTransform), typeof(Image));
                item.transform.SetParent(transform, false);
                positions[i] = item.GetComponent<RectTransform>();
                positions[i].anchorMin = positions[i].anchorMax = new Vector2(0.5f, 0.5f);
                positions[i].sizeDelta = new Vector2(96, 96);
                images[i] = item.GetComponent<Image>();
                images[i].preserveAspect = true;
                images[i].raycastTarget = false;
            }
            ResetDisplay(index % symbols.Length);
        }

        public void ResetDisplay(int symbol)
        {
            initialSymbol = finalSymbol = symbol;
            finalCell = 0;
            for (int i = 0; i < PoolSize; i++) assignedCells[i] = int.MinValue;
            Render(0f);
        }

        public void SpinTo(int symbol, float duration, bool reducedMotion, Action stopped)
        {
            if (IsSpinning) return;
            finalSymbol = symbol;
            finalCell = reducedMotion ? 1 : 22 + reelIndex * 3;
            for (int i = 0; i < PoolSize; i++) assignedCells[i] = int.MinValue;
            StartCoroutine(Animate(duration, reducedMotion, stopped));
        }

        private IEnumerator Animate(float duration, bool reducedMotion, Action stopped)
        {
            IsSpinning = true;
            if (reducedMotion)
            {
                // A stationary replacement avoids scrolling for motion-sensitive players.
                yield return new WaitForSecondsRealtime(0.18f + reelIndex * 0.12f);
            }
            else
            {
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);
                    Render(TravelProgress(t) * finalCell * CellHeight);
                    yield return null;
                }
            }
            Render(finalCell * CellHeight);
            initialSymbol = finalSymbol;
            IsSpinning = false;
            stopped?.Invoke();
        }

        // Integral of an accelerate / cruise / decelerate velocity curve.
        // Its derivative is zero at both ends and continuous at the boundaries.
        private static float TravelProgress(float t)
        {
            const float acceleration = 0.12f;
            const float braking = 0.50f;
            const float area = acceleration * 0.5f + (braking - acceleration) + (1f - braking) * 0.5f;
            float distance;
            if (t < acceleration) distance = t * t / (2f * acceleration);
            else if (t < braking) distance = acceleration * 0.5f + t - acceleration;
            else
            {
                float u = (t - braking) / (1f - braking);
                distance = acceleration * 0.5f + braking - acceleration +
                    (1f - braking) * (u - u * u + u * u * u / 3f);
                // The quadratic brake has area 1/3 rather than 1/2.
            }
            const float actualArea = area - (1f - braking) / 6f;
            return distance / actualArea;
        }

        private void Render(float travel)
        {
            int center = Mathf.FloorToInt(travel / CellHeight);
            for (int offset = -2; offset <= 2; offset++)
            {
                int cell = center + offset;
                int pool = ((cell % PoolSize) + PoolSize) % PoolSize;
                positions[pool].anchoredPosition = new Vector2(0f, travel - cell * CellHeight);
                if (assignedCells[pool] == cell) continue;
                assignedCells[pool] = cell;
                int symbol = cell == finalCell ? finalSymbol :
                    cell == 0 ? initialSymbol : ((cell + reelIndex) % symbols.Length + symbols.Length) % symbols.Length;
                images[pool].sprite = symbols[symbol].sprite;
            }
        }
    }
}
