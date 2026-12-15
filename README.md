# Lucky Reels

A small three-reel slot-machine demo made with Unity 2022.3 LTS. Match **all three symbols** on the center payline to win. Credits are fictional; no purchases or real-money gambling.

## Play

![Lucky Reels screenshot](docs/screenshot.png)

1. Open this folder as a Unity project in **Unity 2022.3.50f1** (another 2022.3 LTS patch should also work).
2. Open `Assets/Scenes/Main.unity` and press **Play**.
3. Press **SPIN** to wager 10 demo credits. Reels stop one after another and the result is shown after the final reel lands.
4. When you run out of credits, press **REFILL DEMO CREDITS** to continue.

The scene contains a bootstrap component that builds the interface at runtime. The visuals use Unity's built-in UI shapes and font, so no asset import is required.

| Three matching symbols | Multiplier | Award for a 10-credit bet |
| --- | ---: | ---: |
| Cherry | 8× | 80 |
| Lemon | 12× | 120 |
| Bell | 16× | 160 |
| Seven | 24× | 240 |
| Diamond | 50× | 500 |

Reel weights are 30/25/20/15/10 respectively. Every reel is drawn independently, and only three matching symbols pay. The theoretical return is **66.25%** of wagered credits; this is a demonstration of rules, not a claim of real-world fairness certification.

## WebGL build and run

**Status: the compiled Unity WebGL build is not in this repository.** The machine used to author the project did not have Unity or its WebGL Build Support installed, so a valid Unity WebGL export could not be generated or verified. `Build/WebGL` contains only a placeholder file until an actual export is made.

A playable HTML5 recreation of the same game (same rules, weights, payouts, and staggered reel animation) is deployed here:

🔗 **https://yadavsourabhgh.github.io/unity-slot-machine/**

To generate the official Unity WebGL export, install WebGL Build Support in Unity Hub, open the project, and run **Lucky Reels → Build WebGL**, then commit the generated `Build/WebGL/` folder.

To produce the requested build:

1. Install **WebGL Build Support** for Unity 2022.3 in Unity Hub.
2. Open the project, then select **Lucky Reels → Build WebGL**. This exports to `Build/WebGL/` with `Assets/Scenes/Main.unity` as the entry scene. A command-line alternative is:

   ```sh
   /path/to/Unity.app/Contents/MacOS/Unity \
     -batchmode -quit -projectPath /absolute/path/to/this/repo \
     -executeMethod WebGlBuild.Build -logFile unity-build.log
   ```

3. Serve the build over HTTP rather than opening `index.html` as a local file:

   ```sh
   python3 -m http.server 8000 --directory Build/WebGL
   ```

4. Open <http://localhost:8000/> in a browser. Host on HTTPS or localhost: the WebGL RNG uses the browser's `crypto.getRandomValues`.
5. Commit the **generated** `Build/WebGL/` files and push them for a complete submission.

## Approach

- `Assets/Scripts/SlotMachine.cs` owns all rules and credits, apart from the UI. A cryptographic random source draws unbiased weighted values by rejection sampling. WebGL uses the browser's Web Crypto API through `Assets/Plugins/WebGL/LuckyReelsRandom.jslib`.
- The spin outcome is settled **before** animation; rendering cannot change an outcome. `ReelView` animates a masked strip with ease-out movement, staggered durations, and exact landing positions.
- `SlotGameView` creates a readable screen and payout legend at runtime. The refill button is a demo-only convenience feature.
- `Assets/Tests/EditMode/SlotMachineTests.cs` covers matching payouts, losses, weight boundaries, credit handling, and refill. Run via **Window → General → Test Runner → EditMode** in Unity. With a .NET 8+ SDK, the standalone rules check can also run using:

  ```sh
  dotnet run --project Tools/SlotRulesSmokeTest/SlotRulesSmokeTest.csproj
  ```

## Project layout

```text
Assets/
  Animations/       Reserved for authored animation assets; reel motion is scripted
  Editor/           WebGL export command
  Plugins/WebGL/    Browser crypto bridge
  Prefabs/          Reserved for future art-driven prefabs
  Scenes/           Main playable scene
  Scripts/          Rules, UI, reels, and bootstrap
  Tests/EditMode/   Unity tests
  UI/               Reserved for imported UI art; current art is generated at runtime
Packages/           Unity package manifest
ProjectSettings/    Unity version and build scene
Tools/              Standalone rules smoke test
Build/WebGL/        Generated WebGL export destination (not yet generated)
```

The assignment's asset link contained no URL, so no supplied art or design document was available. All current visuals are original placeholder UI. No sounds or audio assets are used.
