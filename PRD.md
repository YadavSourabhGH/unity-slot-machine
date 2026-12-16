# PRD — Jackpot: Pocket Arcade

## Confirmed scope

- Unity game deployed as a static website (Web build).
- Provided artwork; no backend, account, database, or real-money transactions.
- Prioritize fast startup, smooth play, and clear assignment-ready code.
- Three reels, one center payline. Three identical center symbols win.
- Four supplied symbols replace the earlier five-symbol draft assumption.
- Starting balance 1,000; fixed bet 10; gross payouts 250/50/100/150 for seven/cherries/bell/bar.
- Optional bonus mechanics are deferred.

## User flow

Load the website → load Unity → spin → debit once → independently select outcomes →
animate and stop left to right → evaluate → credit once → show result → repeat.
Insufficient credits disable spinning; Reset restores the starting balance.

## Required behavior

1. Outcomes are determined once before animation and independent of click timing.
2. Spin/reset cannot interrupt or overlap an active round.
3. Every rendered center symbol matches the stored result.
4. Only all-three matches win, according to the displayed paytable.
5. Balance, bet, payout, and result feedback remain visible.
6. Reel scrolling is continuous, frame-rate independent, and ends exactly aligned.
7. No per-frame spawning/destruction of reel symbols.
8. A loading indicator and useful load-failure message wrap the Unity player.
9. Web files run on static HTTPS hosting without application services.
10. Keyboard input, reduced motion, sound control, and accessible web controls are available.

## Technical approach

Unity 6 LTS, UGUI, IL2CPP Web build, one scene, ScriptableObject configuration,
pure C# gameplay rules, injected RNG source, pooled reel images, and synthesized audio.
Only four symbols and one cabinet sprite are referenced by the build.

## Acceptance

- All 64 combinations evaluate correctly.
- Every accepted spin has one debit and at most one payout.
- Repeated input and insufficient credits cannot corrupt state.
- 100 consecutive browser spins finish without errors or misaligned symbols.
- Target 60 FPS on an agreed reference desktop.
- Target under 15 MB compressed transfer and under 5 seconds cold startup at 30 Mbps;
  these are provisional goals to validate on the compiled build.
- Public HTTPS deployment loads and completes the game loop.

## Deliverables and status

Game source, Web template, automated editor setup/build, static-host configuration,
core tests, and setup instructions are supplied.
Compilation, visual/runtime verification, measured performance, and public deployment
require Unity Editor with Web Build Support and remain pending.
