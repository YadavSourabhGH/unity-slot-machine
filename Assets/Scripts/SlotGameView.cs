using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LuckyReels
{
    // Runtime-generated graphics keep the project playable without third-party art.
    // Replace these views with supplied prefabs when the missing asset link is available.
    public sealed class SlotGameView
    {
        public readonly ReelView[] Reels = new ReelView[SlotMachine.ReelCount];
        public readonly Button SpinButton;
        public readonly Button RefillButton;

        private readonly Text balanceText;
        private readonly Text messageText;
        private readonly Text awardText;

        public SlotGameView()
        {
            var canvasObject = new GameObject("Slot Game UI",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1200, 800);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = .5f;

            var background = SlotUi.Box(canvas.transform, "Midnight background", Vector2.zero,
                Vector2.zero, SlotUi.Ink);
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            background.offsetMin = Vector2.zero;
            background.offsetMax = Vector2.zero;

            SlotUi.Box(canvas.transform, "Cabinet shadow",
                new Vector2(9, -12), new Vector2(1000, 692), new Color(0, 0, 0, .38f));
            var cabinet = SlotUi.Box(canvas.transform, "Cabinet", Vector2.zero,
                new Vector2(1000, 692), SlotUi.Cabinet);
            SlotUi.Box(cabinet, "Top gold rule", new Vector2(0, 337),
                new Vector2(970, 5), SlotUi.Gold);

            SlotUi.Label(cabinet, "Title", "LUCKY REELS", new Vector2(0, 278),
                new Vector2(850, 68), 47, SlotUi.Cream, FontStyle.Bold);
            SlotUi.Label(cabinet, "Subtitle", "THREE OF A KIND  /  ONE PAYLINE",
                new Vector2(0, 233), new Vector2(700, 31), 16, SlotUi.Muted);

            var balanceCard = SlotUi.Box(cabinet, "Balance card", new Vector2(-185, 166),
                new Vector2(285, 78), SlotUi.Recess);
            SlotUi.Label(balanceCard, "Balance label", "CREDITS", new Vector2(0, 19),
                new Vector2(250, 22), 13, SlotUi.Muted, FontStyle.Bold);
            balanceText = SlotUi.Label(balanceCard, "Balance value", "200",
                new Vector2(0, -13), new Vector2(240, 45), 30, SlotUi.Cream, FontStyle.Bold);

            var betCard = SlotUi.Box(cabinet, "Bet card", new Vector2(185, 166),
                new Vector2(285, 78), SlotUi.Recess);
            SlotUi.Label(betCard, "Bet label", "BET PER SPIN", new Vector2(0, 19),
                new Vector2(250, 22), 13, SlotUi.Muted, FontStyle.Bold);
            SlotUi.Label(betCard, "Bet value", SlotMachine.Bet.ToString(),
                new Vector2(0, -13), new Vector2(240, 45), 30, SlotUi.Gold, FontStyle.Bold);

            SlotUi.Box(cabinet, "Payline", new Vector2(0, 5),
                new Vector2(724, 4), new Color(1, .82f, .43f, .35f));
            for (int i = 0; i < Reels.Length; i++)
                Reels[i] = new ReelView(cabinet, i, (i - 1) * 237);

            messageText = SlotUi.Label(cabinet, "Status", "MATCH ALL THREE TO WIN",
                new Vector2(0, -140), new Vector2(850, 40), 21, SlotUi.Cream, FontStyle.Bold);
            awardText = SlotUi.Label(cabinet, "Award", "GOOD LUCK!",
                new Vector2(0, -170), new Vector2(700, 30), 17, SlotUi.Muted);

            SpinButton = SlotUi.Action(cabinet, "Spin button", "SPIN  -  10",
                new Vector2(0, -239), new Vector2(294, 66), SlotUi.Gold);
            RefillButton = SlotUi.Action(cabinet, "Demo refill", "REFILL DEMO CREDITS",
                new Vector2(0, -239), new Vector2(294, 66), SlotUi.Gold);
            RefillButton.gameObject.SetActive(false);

            SlotUi.Label(cabinet, "Payout table", "3 CHERRY  x8     3 LEMON  x12     3 BELL  x16     3 SEVEN  x24     3 DIAMOND  x50",
                new Vector2(0, -311), new Vector2(940, 38), 15, SlotUi.Gold, FontStyle.Bold);
            SlotUi.Label(canvas.transform, "Footer", "DEMO CREDITS ONLY  •  NO REAL MONEY",
                new Vector2(0, -375), new Vector2(750, 22), 12, SlotUi.Muted);

            if (Object.FindObjectOfType<EventSystem>() == null)
            {
                var events = new GameObject("UI Event System", typeof(EventSystem),
                    typeof(StandaloneInputModule));
                Object.DontDestroyOnLoad(events);
            }
            Object.DontDestroyOnLoad(canvasObject);
        }

        public void SetBalance(int balance)
        {
            balanceText.text = balance.ToString();
        }

        public void SetSpinning()
        {
            SpinButton.interactable = false;
            messageText.text = "REELS IN MOTION";
            awardText.text = "WATCH THE PAYLINE";
            foreach (ReelView reel in Reels)
                reel.SetWinningHighlight(false);
        }

        public void ShowResult(SpinResult result)
        {
            SetBalance(result.Balance);
            SpinButton.interactable = true;
            messageText.text = result.IsWin ? "THREE OF A KIND!" : "NOT THIS TIME";
            messageText.color = result.IsWin ? SlotUi.Gold : SlotUi.Cream;
            awardText.text = result.IsWin
                ? "WIN  +" + result.Award + " CREDITS"
                : "SPIN AGAIN FOR 10 CREDITS";
            foreach (ReelView reel in Reels)
                reel.SetWinningHighlight(result.IsWin);
            SpinButton.gameObject.SetActive(result.Balance >= SlotMachine.Bet);
            RefillButton.gameObject.SetActive(result.Balance < SlotMachine.Bet);
            if (result.Balance < SlotMachine.Bet)
                awardText.text = "OUT OF CREDITS  •  REFILL TO KEEP PLAYING";
        }

        public void ShowRefill(int balance)
        {
            SetBalance(balance);
            messageText.text = "BACK IN THE GAME";
            awardText.text = "DEMO CREDITS REFILLED";
            SpinButton.gameObject.SetActive(true);
            RefillButton.gameObject.SetActive(false);
        }
    }
}
