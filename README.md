# Jackpot · Pocket Arcade

A client-only Unity slot game for the web, built around the supplied pixel-art assets.
Three reels, one center payline, virtual credits. No backend, account, database, or paid service.

## Current status

The game source, editor setup, Web template, static-host configuration, and standalone
gameplay tests are implemented. **The Unity player has not been compiled or deployed.**
This environment has no Unity Editor. Unity runtime behavior and browser performance
must be verified after the first build; the performance numbers below are targets.

## See it now (design preview)

`preview/index.html` is a self-contained HTML reproduction of the intended layout, rules,
and reel motion, using the same artwork and the same 1,000-unit coordinate system as the
Unity scene. Open that file in a browser to try the game loop immediately.

It is a **design preview, not the submission build**. The Unity project is what gets
compiled and deployed; the preview exists so the game can be reviewed before the first
Unity build.

## Open and play in Unity

1. Install **Unity 6.0 LTS** with **Web Build Support** through Unity Hub.
   The project version is `6000.0.40f1`; a newer 6000.0 LTS patch can upgrade it.
   Activate your Unity license if prompted.
2. In Unity Hub, choose **Add → Add project from disk** and select this folder.
3. Wait for package import and compilation. Initial editor setup creates the configuration,
   game prefab, and scene. If needed, run **Pocket Arcade → Prepare Project**.
4. Choose **Pocket Arcade → Open Game Scene**, then press **Play**.
5. Choose **Pocket Arcade → Build Web** for a release build at `Builds/Web`.

The first IL2CPP build can take several minutes. Later builds reuse Unity's build cache.
The setup command preserves existing scene, prefab, and configuration assets.
Commit Unity-generated `.meta` files and scene/configuration assets after the first import.

### Command-line build (macOS)

Close the Unity Editor before building the same project in batch mode:

```bash
bash scripts/build-web.sh
```

If your Editor is in another location:

```bash
UNITY_EDITOR="/path/to/Unity.app/Contents/MacOS/Unity" bash scripts/build-web.sh
```

Build logs are written to `Builds/web-build.log`. The build requires an active Unity
license and the Web module; it cannot be produced with Node.js or .NET alone.

## Run in a browser

After building:

```bash
python3 scripts/serve-web.py
```

Open **http://localhost:8080**. Serve the build over HTTP; opening `index.html`
with `file://` will not work.

## Deploy the website

Upload the **contents of `Builds/Web`**, including `Build/`, `index.html`, and
`style.css`, to any static HTTPS host. The source project itself is not the website.

- **Netlify:** drag `Builds/Web` onto Netlify's manual deployment page.
- **Cloudflare Pages:** use a direct-upload Pages project and upload `Builds/Web`.
- **Vercel:** run `npx vercel --prod` from `Builds/Web` and select a static project.
- **Existing website:** place the build at a path such as `/games/jackpot/`, or embed it:

```html
<iframe
  src="/games/jackpot/"
  title="Jackpot slot game"
  width="100%"
  height="1000"
  style="border:0;max-width:1100px"
  allow="fullscreen"
  allowfullscreen
></iframe>
```

All game paths are relative, so subdirectory hosting works. Gzip compression with
Unity decompression fallback supports ordinary static hosts without custom
`Content-Encoding` rules. Do not mark `.unityweb` responses as gzip unless your host
configuration and Unity output are intentionally changed together.
The game is single-threaded and does not require COOP/COEP headers.

## Controls and rules

- Click **Spin**, or focus the game canvas and press **Space**.
- Arrow keys move between selected Unity controls; Enter/Space activates them.
- **Payouts** explains the paytable. Escape closes it.
- **Reset** restores 1,000 credits after a completed round.
- **Sound** toggles synthesized audio; it starts off.
- **Motion** disables scrolling animations. The browser's reduced-motion preference
  is respected at startup.
- The website includes native HTML controls and a live status region for assistive technology.

Each spin costs **10** credits. Only three matching **center symbols** win.
The upper and lower visible symbols are decorative and do not form additional paylines.

| Symbol | Multiplier | Total credited |
| --- | ---: | ---: |
| Seven | 25× | 250 |
| Cherries | 5× | 50 |
| Bell | 10× | 100 |
| Bar | 15× | 150 |

`Final balance = previous balance − 10 + payout`. The stake is not refunded separately.
No match pays zero. With four independent, equally likely symbols, the theoretical
win probability is **4/64 = 6.25%** and the mathematical gross return is **55/64 ≈ 85.94%**.
This is an assignment simulation, not a real-money system.

There is no local balance persistence. Reloading or Reset starts a new session.
If you change the bet or paytable in the configuration asset, also update the accessible
help text in `Assets/WebGLTemplates/PocketArcade/index.html`.

## Architecture

```text
Assets/
  [original supplied files, retained]
  SlotGame/
    Art/                 Cropped cabinet and four optimized symbol PNGs
    Configuration/       Generated ScriptableObject configuration
    Editor/              Initial project setup and Web build command
    Plugins/WebGL/       Reduced-motion and accessible-status browser bridge
    Prefabs/             Generated SlotGame prefab
    Scenes/              Generated Arcade scene
    Scripts/
      Core/              Pure C# rules, RNG, and transactional session
      Gameplay/          Configuration, orchestration, synthesized audio
      Reels/             Recycled symbol strip animation
      UI/                UI construction and presentation
  WebGLTemplates/
    PocketArcade/        Responsive loading page and Unity loader
Deployment/              Static-host headers/configuration
Tests/CoreTests/         Dependency-free core verification
scripts/                 Build and local HTTP serving
```

`SlotSession` owns credit accounting and the spin lock. `RandomOutcomeGenerator`
samples one independent symbol per reel using a single session PRNG. The outcome
is generated before animation and cloned for presentation; animation cannot change
the authoritative result. `SlotRules` evaluates stable symbol IDs.
`GameController` settles only after all three reels finish.

The UI is constructed once on startup; it does not need hand-wired scene references.
Symbols and payout values are configured in the generated ScriptableObject asset.

## Performance choices

- Five reused images per reel; no symbol instantiation/destruction while spinning.
- Frame-time-based animation and no physics, post-processing, real-time lights, or external fonts.
- Only referenced runtime artwork ships: approximately 23 KB of optimized PNG source.
  This is **not** the total Web download size; the Unity runtime and Wasm dominate it.
- Point-filtered pixel art, no mipmaps or CPU-readable textures.
- Device pixel ratio capped at 1.5; target frame rate 60 FPS.
- 64 MB initial Web memory, growth capped at 256 MB.
- Gzip build compression and browser data caching enabled.
- Short synthesized cues avoid audio asset downloads.

### First-build acceptance

Use current desktop Chrome, Firefox, and Safari where available. Check a mobile-sized
viewport as well; mobile performance remains a secondary target.

1. Confirm no C# compiler errors or runtime exceptions.
2. Complete 100 consecutive spins. Check symbol alignment and credit accounting.
3. Rapid-click Spin and try Reset during a spin: no overlapping bets or abandoned rounds.
4. Verify keyboard input, payout modal, sound, reduced motion, depletion, and reset.
5. Switch tabs mid-spin, return, and verify exactly one settlement.
6. Profile normal play: target 60 FPS on the agreed desktop, with no recurring GC
   allocations from reel movement. Record the actual device/browser used.
7. Record compressed network transfer, cold/warm startup times, and peak memory.
   Initial targets: compressed transfer under 15 MB and startup under 5 seconds
   on a 30 Mbps desktop connection. Adjust based on measured Unity build results.
8. Deploy, then repeat the load/spin smoke test over the public HTTPS URL.

## Run the core tests without Unity

Requires .NET SDK 10; no third-party packages:

```bash
dotnet run --project Tests/CoreTests/CoreTests.csproj
node Tests/web-template.test.cjs
```

Tests exercise all 64 combinations, one-time accounting, rapid input, exact/insufficient
balances, reset, configuration validation, outcome immutability, seeded reproduction,
a 100,000-spin distribution diagnostic, and a 10,000-spin ledger soak test.
These tests do not validate Unity compilation, animation, rendering, or browser performance.
The Node test checks loading/error states and the browser-to-Unity bridge using a
mock runtime boundary; it does not replace testing a real Unity build.

## Assets

Original files are retained in `Assets/`. The former lowercase `assets` folder was
normalized to Unity's required `Assets` spelling. The cabinet's unused left margin
was cropped; original pixel artwork was otherwise preserved. The GIF is a reference,
not a runtime dependency. Asset usage rights remain those of the supplied assignment.
