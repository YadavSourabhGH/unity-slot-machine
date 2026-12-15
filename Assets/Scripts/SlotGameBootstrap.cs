using System.Collections;
using UnityEngine;

namespace LuckyReels
{
    public sealed class SlotGameBootstrap : MonoBehaviour
    {
        private CryptoRandomSource random;
        private SlotMachine machine;
        private SlotGameView view;
        private bool spinning;

        private void Awake()
        {
            random = new CryptoRandomSource();
            machine = new SlotMachine(random);
            view = new SlotGameView();
            view.SetBalance(machine.Balance);
            view.SpinButton.onClick.AddListener(Spin);
            view.RefillButton.onClick.AddListener(Refill);
        }

        private void Spin()
        {
            if (spinning || !machine.TrySpin(out SpinResult result))
                return;

            StartCoroutine(PlaySpin(result));
        }

        private IEnumerator PlaySpin(SpinResult result)
        {
            spinning = true;
            view.SetSpinning();
            view.SetBalance(result.Balance - result.Award); // Show stake paid before revealing award.

            StartCoroutine(view.Reels[0].SpinTo(result.Symbols[0], 1.75f, 4));
            StartCoroutine(view.Reels[1].SpinTo(result.Symbols[1], 2.15f, 5));
            yield return StartCoroutine(view.Reels[2].SpinTo(result.Symbols[2], 2.6f, 6));

            view.ShowResult(result);
            spinning = false;
        }

        private void Refill()
        {
            if (spinning || machine.CanSpin)
                return;
            machine.RefillDemoCredits();
            view.ShowRefill(machine.Balance);
        }

        private void OnDestroy()
        {
            if (random != null)
                random.Dispose();
        }
    }
}
