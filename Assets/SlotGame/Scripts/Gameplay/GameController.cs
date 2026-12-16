using System;
using System.Runtime.InteropServices;
using PocketArcade.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed class GameController : MonoBehaviour
    {
        [SerializeField] private SlotGameConfig configuration;
        private SlotSession session;
        private SlotGameView view;
        private ArcadeAudio audioCues;
        private bool reducedMotion;
        private int reelsStopped;

        public void Configure(SlotGameConfig config) => configuration = config;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int ArcadeReducedMotion();
        [DllImport("__Internal")] private static extern void ArcadeAnnounce(string message);
        [DllImport("__Internal")] private static extern void ArcadeReady();
#endif

        private void Start()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Application.runInBackground = false;
            try
            {
                if (configuration == null) throw new InvalidOperationException("Game configuration is missing.");
                session = new SlotSession(configuration.CreateRules(), new SystemRandomSource());
                view = gameObject.AddComponent<SlotGameView>();
                view.Build(configuration);
                audioCues = gameObject.AddComponent<ArcadeAudio>();
#if UNITY_WEBGL && !UNITY_EDITOR
                WebGLInput.captureAllKeyboardInput = false;
                reducedMotion = ArcadeReducedMotion() != 0;
#endif
                view.SpinRequested += Spin;
                view.ResetRequested += ResetGame;
                view.SoundToggled += ToggleSound;
                view.MotionToggled += ToggleMotion;
                view.SetMotion(reducedMotion);
                Refresh();
#if UNITY_WEBGL && !UNITY_EDITOR
                ArcadeReady();
#endif
                Announce("Game ready. " + configuration.startingCredits + " credits. Each spin costs " + configuration.bet + ".");
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                ShowFatalError();
            }
        }

        private void Update()
        {
            if (view == null || session == null) return;
            if (Input.GetKeyDown(KeyCode.Escape) && view.ModalOpen) view.SetModal(false);
            if (!Input.GetKeyDown(KeyCode.Space) || view.ModalOpen) return;
            // A selected UI button handles Space itself. Do not also spin.
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected == null || selected.GetComponent<Button>() == null) Spin();
        }

        public void Spin()
        {
            if (session == null || view.ModalOpen || !session.TryBeginSpin(out var targets)) return;
            reelsStopped = 0;
            view.SetStatus("A LITTLE SUSPENSE…");
            Refresh();
            audioCues.PlaySpin();
            for (int i = 0; i < view.Reels.Length; i++)
                view.Reels[i].SpinTo(targets[i], configuration.spinDuration + i * configuration.stopInterval, reducedMotion, OnReelStopped);
            Announce("Spinning.");
        }

        private void OnReelStopped()
        {
            audioCues.PlayStop();
            reelsStopped++;
            if (reelsStopped != SlotRules.ReelCount || !session.TryCompleteSpin(out int payout)) return;
            if (payout > 0)
            {
                view.SetStatus("THREE OF A KIND!  +" + payout + " CREDITS", true);
                audioCues.PlayWin();
            }
            else view.SetStatus(session.CanSpin ? "NO MATCH. GIVE IT ANOTHER SPIN." : "OUT OF CREDITS. RESET TO PLAY AGAIN.");
            Refresh();
            Announce((payout > 0 ? "You won " + payout + " credits. " : "No match. ") +
                session.Balance + " credits remaining." + (session.CanSpin ? "" : " Reset to play again."));
        }

        public void ResetGame()
        {
            if (session == null || view.ModalOpen || !session.Reset()) return;
            for (int i = 0; i < view.Reels.Length; i++) view.Reels[i].ResetDisplay(i % configuration.symbols.Length);
            view.SetStatus("FRESH CREDITS. FRESH START.");
            Refresh();
            Announce("Game reset. " + session.Balance + " credits.");
        }

        public void ToggleSound()
        {
            if (audioCues == null) return;
            audioCues.Enabled = !audioCues.Enabled;
            view.SetSound(audioCues.Enabled);
            audioCues.PlayStop();
        }

        public void ToggleMotion()
        {
            if (session == null || session.State == SessionState.Spinning) return;
            reducedMotion = !reducedMotion;
            view.SetMotion(reducedMotion);
        }

        public void OpenPaytable()
        {
            if (session != null && session.State == SessionState.Ready) view.SetModal(true);
        }

        private void Refresh() => view.Refresh(session.Balance, session.LastPayout, session.SpinsPlayed,
            session.State == SessionState.Spinning, session.CanSpin);

        private static void Announce(string message)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            ArcadeAnnounce(message);
#endif
        }

        private void ShowFatalError()
        {
            var canvas = new GameObject("Setup error", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var label = UIFactory.Label("Error", canvas.transform,
                "Game setup is incomplete.\nIn Unity, run Pocket Arcade → Prepare Project, then build again.",
                20, 20, 700, 180, 24);
            label.color = Color.white;
            Announce("Game setup failed. Please rebuild the project.");
        }
    }
}
