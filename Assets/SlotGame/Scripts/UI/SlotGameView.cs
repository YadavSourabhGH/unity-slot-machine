using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed class SlotGameView : MonoBehaviour
    {
        public event Action SpinRequested;
        public event Action ResetRequested;
        public event Action SoundToggled;
        public event Action MotionToggled;
        public ReelController[] Reels { get; private set; }
        public bool ModalOpen => modal != null && modal.activeSelf;

        private Text balance;
        private Text lastWin;
        private Text status;
        private Text spinLabel;
        private Text soundLabel;
        private Text motionLabel;
        private Text round;
        private Button spin;
        private Button reset;
        private Button paytable;
        private Button motion;
        private Button closeModal;
        private GameObject modal;
        private Image[] winBorders;
        private SlotGameConfig config;

        public void Build(SlotGameConfig configuration)
        {
            config = configuration;
            var canvasObject = new GameObject("Game Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1000, 1000);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var root = UIFactory.Rect("Game layout", canvas.transform, 0, 0, 1000, 1000);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = Vector2.zero;

            var backdrop = UIFactory.Image("Background", canvas.transform, 0, 0, 0, 0, UIFactory.Ink).rectTransform;
            backdrop.anchorMin = Vector2.zero;
            backdrop.anchorMax = Vector2.one;
            backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
            backdrop.SetAsFirstSibling();

            if (FindFirstObjectByType<EventSystem>() == null)
                new GameObject("UI Input", typeof(EventSystem), typeof(StandaloneInputModule));

            UIFactory.Label("Brand", root, "P O C K E T   A R C A D E", 50, 26, 600, 36, 22, UIFactory.Gold, bold: true);
            round = UIFactory.Label("Round", root, "READY TO PLAY", 650, 26, 300, 36, 17, UIFactory.Muted, TextAnchor.MiddleRight);
            UIFactory.Image("Header line", root, 50, 78, 900, 1, UIFactory.Panel);
            UIFactory.Label("Instructions", root, "Three of a kind. One winning line.", 50, 90, 900, 44, 24,
                UIFactory.Paper, TextAnchor.MiddleCenter);

            // Coordinates are measured against the supplied 816 × 624 artwork,
            // cropped to x=137..782. The pixel grid stays intact.
            var cabinet = UIFactory.Image("Original cabinet artwork", root, 177, 148, 645, 624, Color.white, config.cabinet);
            Reels = new ReelController[3];
            winBorders = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                float x = 92 + 130 * i;
                winBorders[i] = UIFactory.Image("Win frame " + i, cabinet.transform, x - 4, 245, 116, 212, UIFactory.Gold);
                winBorders[i].gameObject.SetActive(false);
                var viewport = UIFactory.Image("Reel window " + i, cabinet.transform, x, 249, 108, 204, UIFactory.Hex("#DDF5F5"));
                viewport.gameObject.AddComponent<RectMask2D>();
                Reels[i] = viewport.gameObject.AddComponent<ReelController>();
                Reels[i].Initialize(config.symbols, i);
                // A faint center band identifies the only evaluated row.
                UIFactory.Image("Payline edge top", cabinet.transform, x, 299, 108, 2, new Color(0.35f, 0.38f, 0.6f, 0.25f));
                UIFactory.Image("Payline edge bottom", cabinet.transform, x, 403, 108, 2, new Color(0.35f, 0.38f, 0.6f, 0.25f));
            }
            UIFactory.Label("Payline left", cabinet.transform, "›", 65, 327, 24, 48, 35, UIFactory.Gold, TextAnchor.MiddleCenter, true);
            UIFactory.Label("Payline right", cabinet.transform, "‹", 465, 327, 24, 48, 35, UIFactory.Gold, TextAnchor.MiddleCenter, true);
            UIFactory.Image("Cabinet display", cabinet.transform, 74, 578, 400, 46, UIFactory.Hex("#222541"));
            status = UIFactory.Label("Result message", cabinet.transform, "YOUR NEXT LITTLE LUCKY BREAK", 80, 580, 386, 40, 17,
                UIFactory.Gold, TextAnchor.MiddleCenter, true);

            UIFactory.Image("Controls panel", root, 100, 791, 800, 98, UIFactory.Panel);
            UIFactory.Label("Balance label", root, "CREDITS", 125, 800, 200, 25, 16, UIFactory.Muted);
            balance = UIFactory.Label("Balance value", root, "", 125, 825, 205, 50, 35, bold: true);
            UIFactory.Label("Bet label", root, "BET", 355, 800, 120, 25, 16, UIFactory.Muted);
            UIFactory.Label("Bet value", root, config.bet.ToString(), 355, 825, 120, 50, 35, bold: true);
            UIFactory.Label("Last win label", root, "LAST WIN", 505, 800, 150, 25, 16, UIFactory.Muted);
            lastWin = UIFactory.Label("Last win value", root, "—", 505, 825, 150, 50, 35, UIFactory.Gold, bold: true);
            spin = UIFactory.Button("Spin", root, "SPIN", 685, 805, 195, 70, () => SpinRequested?.Invoke(), true);
            spinLabel = spin.GetComponentInChildren<Text>();
            paytable = UIFactory.Button("Payouts", root, "PAYOUTS", 100, 909, 170, 52, () => SetModal(true));
            reset = UIFactory.Button("Reset", root, "RESET", 280, 909, 150, 52, () => ResetRequested?.Invoke());
            var sound = UIFactory.Button("Sound", root, "SOUND OFF", 440, 909, 220, 52, () => SoundToggled?.Invoke());
            soundLabel = sound.GetComponentInChildren<Text>();
            motion = UIFactory.Button("Motion", root, "MOTION ON", 670, 909, 230, 52, () => MotionToggled?.Invoke());
            motionLabel = motion.GetComponentInChildren<Text>();
            UIFactory.Label("Footer", root, "SPACE TO SPIN   ·   VIRTUAL CREDITS ONLY", 100, 968, 800, 28, 14,
                UIFactory.Muted, TextAnchor.MiddleCenter);
            BuildPaytable(root);
        }

        private void BuildPaytable(Transform root)
        {
            var shade = UIFactory.Image("Paytable modal", root, 0, 0, 1000, 1000, new Color(0.025f, 0.035f, 0.08f, 0.96f));
            shade.raycastTarget = true;
            modal = shade.gameObject;
            UIFactory.Image("Modal card", shade.transform, 165, 180, 670, 640, UIFactory.Panel);
            UIFactory.Label("Modal eyebrow", shade.transform, "THE WINNING COMBINATIONS", 205, 210, 590, 36, 18, UIFactory.Gold);
            UIFactory.Label("Modal heading", shade.transform, "Match all three.", 205, 250, 590, 65, 44, bold: true);
            UIFactory.Label("Modal intro", shade.transform, "Only the center line counts. Every symbol is equally likely.", 205, 320, 590, 58, 21, UIFactory.Muted);
            for (int i = 0; i < config.symbols.Length; i++)
            {
                var symbol = config.symbols[i];
                float y = 390 + i * 67;
                for (int j = 0; j < 3; j++)
                    UIFactory.Image(symbol.displayName, shade.transform, 205 + j * 54, y, 48, 48, Color.white, symbol.sprite);
                UIFactory.Label("Symbol name", shade.transform, symbol.displayName, 385, y, 190, 50, 23);
                UIFactory.Label("Payout", shade.transform, "+" + (config.bet * symbol.payoutMultiplier) + " credits", 565, y, 230, 50, 24,
                    UIFactory.Gold, TextAnchor.MiddleRight, true);
            }
            UIFactory.Label("Accounting note", shade.transform, "Each spin costs " + config.bet + " credits. Payouts include the stake.\nTwo matches do not win. Reset starts a fresh session.",
                205, 670, 590, 65, 19, UIFactory.Muted);
            closeModal = UIFactory.Button("Close payouts", shade.transform, "BACK TO GAME", 205, 745, 590, 50, () => SetModal(false), true);
            modal.SetActive(false);
        }

        public void SetModal(bool visible)
        {
            modal.SetActive(visible);
            // Block navigation into underlying controls as well as pointer input.
            foreach (var selectable in GetComponentsInChildren<Selectable>(true))
            {
                if (selectable.transform.IsChildOf(modal.transform)) continue;
                var navigation = selectable.navigation;
                navigation.mode = visible ? Navigation.Mode.None : Navigation.Mode.Automatic;
                selectable.navigation = navigation;
            }
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(visible ? closeModal.gameObject : paytable.gameObject);
        }

        public void Refresh(long credits, int payout, int spins, bool spinning, bool canSpin)
        {
            balance.text = credits.ToString("N0");
            lastWin.text = payout == 0 ? "—" : "+" + payout.ToString("N0");
            spin.interactable = canSpin && !spinning;
            reset.interactable = !spinning;
            motion.interactable = !spinning;
            paytable.interactable = !spinning;
            spinLabel.text = spinning ? "SPINNING" : "SPIN";
            round.text = spins == 0 ? "READY TO PLAY" : "SPINS PLAYED  /  " + spins.ToString("D2");
        }

        public void SetStatus(string message, bool winner = false)
        {
            status.text = message;
            status.color = winner ? UIFactory.Gold : UIFactory.Paper;
            foreach (var border in winBorders) border.gameObject.SetActive(winner);
        }

        public void SetSound(bool enabled) => soundLabel.text = enabled ? "SOUND ON" : "SOUND OFF";
        public void SetMotion(bool reduced) => motionLabel.text = reduced ? "MOTION OFF" : "MOTION ON";
    }
}
