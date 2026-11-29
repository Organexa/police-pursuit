# Session handover — Police Pursuit (2026-11-29)

Read this, then `docs/PROGRESS.md` (history) and `docs/FEATURE-TICKETS.md` (ticket OW list). Do not redo anything marked done.

## Objective
Original mobile police-pursuit game for Organexa (Unity 6 URP, Android first). Two modes:
- **Endless run** (F1–F14, approved PRD): lane-based getaway, ads, IAP, sign-in, cloud save, leaderboard, admin panel. Live on `main`.
- **Open world** (ticket OW1–OW43, added 2026-11-27 at the user's request, "add as new mode"): a walled 4×4 test district with physics cars, police AI, on-foot play, ranged + melee combat (no gore), arrest, the "Midnight Prison Break" mission (police or prisoner side), traffic, pedestrians, lights, weather, helicopter, dogs, spike strips, canal. All placeholder art (boxes/capsules).

## Architecture (open world)
Everything is built in code at runtime (no scene edits). `Core/GameManager.cs` owns states (`FreeRoam`, `MissionResult`) and creates `Gameplay/OpenWorld.cs`, which builds the district and owns every open-world system:
`VehicleController` (Rigidbody + WheelColliders) · `PoliceChase` (grid-route AI, shared `Steer`) · `FleeDriver` · `Walker` + `TouchStick`/`LookPad` · `Health`/`IDamageable` · `WeaponData` (ScriptableObject) / `WeaponController` · `MeleeController` · `Suspect` · `Mission` · `CivilTraffic` (+`CivilCar`) · `TrafficLights` · `Pedestrians` · `RoadBlock` · `Helicopter` · `PoliceDog` · `PrintTrail` · `Weather` · `Puddles` · `SpikeStrip` · `CrossroadSpikes`. UI in `UI/GameUI.cs` (`BuildRoamHud`, `TickRoam`, mission intro/result). Tests: `Tests/EditMode/CoreTests.cs`, `Tests/PlayMode/FlowTests.cs` (one big file).

## State of the branch `feat/f1-f14`
- Everything is committed and pushed: GitHub is at `5bb56fc` (milestone 4 without a phone). Scratch: EditMode 50/50, PlayMode 65/65; CI green; emulator autotest 15/15. The master prompt's gap analysis is `docs/GAP-ANALYSIS.md` (uncommitted at the user's request: "later").
- Done 2026-11-28 evening, each tested, autotested on the emulator, committed with the user's OK:
  - Milestone 1, vehicle feel (`a07f356`, `6e34e82`, `e09f222`): head/brake lights, skid marks (sideways slides and locked brakes only; measured: forwardSlip is about +1 spinning, -1 locked) and soft see-through smoke (`Resources/Smoke.shader`; the opaque `Flat` shader drew grey squares), five-gear engine note in the open world (it had no engine sound), crash damage for your car only (HUD bar, bonnet smoke, dead at 0, repaired on a fresh start).
  - `82195a1`: app named "Police Pursuit" by "Organexa" (`Editor/PackageName.cs`; it was "unity"/"DefaultCompany").
  - `8b0e862`: traction control (`VehicleController.TractionControl`, slip 0.5): 3 s launch 42 -> 48 km/h, wheelspin halved (measured table in the code comment).
  - `3c963e5`: 16 ComfyUI props (4 dumpsters + 4 barriers by the outer walls between the parked cars, 4 benches in the park, 4 hydrants by walls on the northern road), placed by `OpenWorld.PlaceStreetProps`; test `StreetPropsStayOffRoadsWalkwaysAndThePond`.
  - `d616c48` (milestone 2): HUD bars (health/stamina on foot, car condition driving), mini-map from UI boxes, Settings > Controls layout (Hand right/left, Button size 80-130%, saved in `SaveData.leftHanded/buttonScale`).
- Done 2026-11-29, each tested, emulator-autotested, pushed with the user's OK:
  - `a00b9b7` HUD polish: no repeated "Car %" text; bars 18 high with 14 px outlined labels.
  - `2d68bfe` milestone 3: `Gameplay/PlayerStateMachine.cs` (the master prompt's 10 player states and their allowed changes), exposed as `OpenWorld.States`; on foot, getting in/out, combat, arrest, busts and mission ends all go through it; you can't get in mid-strike.
  - `5bb56fc` milestone 4 without a phone: motion blur is a setting (Settings > Controls layout, off by default, only on High/Ultra); Ultra preset (4x MSAA, 20 cars/pedestrians, never auto-picked); props and parked police cars are LOD groups (`-lod1` copies from `tools/game_mesh.py`, culled below 1.2% of screen height).
  - `fccb666` milestone 6, Mission 2 "Downtown Pursuit" (both sides) on a mission framework: `Mission` is a base class (stages, time limit, queued lines, checkpoint retry, reward); Mission 1 is `PrisonBreak`; `DowntownPursuit.cs`; menu "Missions" list (Mission 2 opens after a Mission 1 win); "From checkpoint" on the result screen. Pushed untested locally (Unity licence missing on this PC: "No valid Unity Editor license found", no Unity Hub installed) at the user's word; CI found two order-dependent tests (`040b16a`) and a real bug: pedestrians walking anticlockwise froze at outer corners (`009c516`). CI green on `009c516` (EditMode 51/51, PlayMode 69/69); emulator autotest 15/15, all 11 screenshots fine (the autotest starts Mission 1 only, not Mission 2 or the list).
  - Autotest flake: after a cold emulator boot Android's "System UI isn't responding" dialog blocked the first run; a rerun passed. `tools/android_autotest.py` could dismiss it (not done).
- Admin panel redesign from another session was merged by the user (PR #7, `a1b14d9`).
- Separate projects with their own sessions, not in this repo: `C:\Organexa-Business-Suite` (InvoicePro, CleanQuote) and `C:\trypost` (TryPost: waits for the user to restart Windows after the WSL2 install, then Docker Desktop).
- **All 43 open-world tickets are ☑ (done)**: played on the phone in five rounds with `docs/PHONE-CHECK.md` (every box ticked, frame rate / buttons / text included).
- Today's fixes, all in PlayMode tests and on CI:
  - `11ed156`: `PoliceChase` and `FleeDriver` steer in `FixedUpdate` (long CI frames ran many physics steps on stale inputs). Real game bug found by it: within 8 m the police stalled at ~7.7 m, outside the 7 m bust range; they now creep in (coast above 2 m/s, pedal 0.5 below). Checked on the phone.
  - `b437033`: on-foot buttons at least 20 canvas units apart (FIRE/RELOAD/DODGE caught each other on the phone; new test `OnFootButtonsKeepAThumbsWidthApart`); police slow to 8 m/s (`PoliceChase.CornerSpeed`) before a crossroads where their route turns (they ran wide into building corners); `SirenSpooksTheEscapee` waits a physics step. Checked on the phone.
- A CI run can show red only because the backend job's Supabase CLI download hit GitHub's rate limit (happened on #80); re-run it, it is not a test failure.

## The user's standing pattern
Test → commit only once it passes → push when the user says (they reply "Commit and push" each time; ask). When several steps edit the same files they are tested together and split into commits; tell the user the in-between commits were not tested on their own. A side session will not commit on a relayed message: it needs the user's own words in that session, or the parent session commits.

## How tests are run (no Unity MCP here)
- Never open the real project for tests and never upgrade its Unity (project pins 6000.3.29f1). Use a scratch copy with Unity **6000.6.10f1**: `C:\Program Files\Unity\Hub\Editor\6000.6.10f1\Editor\Unity.exe`.
- Copy `unity/Assets`, `unity/Packages`, `unity/ProjectSettings` to a scratch folder; also copy repo `shared/` next to it (EditMode tests read `../shared/*.json`). Run `-batchmode -projectPath <copy> -runTests -testPlatform EditMode|PlayMode -testResults <xml> -logFile <log>`; check `<log>` for `error CS` first, then the XML. In sh scripts, build Windows paths with `/`, not `\\$var` (that escapes the `$`).
- Delete old result XML before each run (stale XML once looked like a pass). Don't run two Unity instances on one copy; never kill all `Unity.exe` (the user may have their own editor open; closing processes needs the user's OK).
- Last passing results (2026-11-29, `5bb56fc`): scratch EditMode 50/50, PlayMode 65/65.
- **Device autotest (no hands):** `python tools/android_autotest.py Builds/<sha>/PolicePursuit.apk` runs CI's test APK on the `Medium_Phone_API_37.0` emulator (it starts one with `-gpu host` if none is attached) and writes `report.txt` + screenshots to `Builds/<sha>/autotest/`. Docs: `docs/TESTING.md` 2.5. Review every screenshot: they found the opaque smoke and the camera lag. Pitfalls: another session's emulator without `-gpu host` stalls Unity (close it, with that session's OK); another app launched on the shared emulator pauses the run (the Organexa session agreed to stay off it during runs). Fetch the APK: run page in the built-in browser, `navigate` to the artifact URL (reports "failed" but downloads), find it on the Desktop or as a `.tmp` in Downloads by its SHA-256.
- Measure before tuning: a scratch-only probe test (never committed) gave the slip signs and the traction table; keep doing that rather than guessing.
- Last scratch copy (warm `Library`, in a temp folder that may be cleaned): `C:\Users\Pritam Singh\AppData\Local\Temp\claude\d2999c7a72780b98\f1a41871-1fd4-4da9-8b1e-16d877f85094\scratchpad\proj`. Seeding a new copy's `Library` from an old one saves most of the import.
- New PlayMode tests: wait on conditions with generous limits, not fixed short waits; CI frames are long.

## Phone builds
android-check builds a `debug-apk` artifact (kept 3 days) on every push to `feat/f1-f14`. To fetch it: open the run in the built-in browser (signed in), `navigate` to `/actions/runs/<run>/artifacts/<id>` (reports "failed", but the zip downloads to the user's Desktop), check its SHA-256 against the one on the run page, move it to `Builds/<sha>/` (git-ignored) and unzip. Latest: `Builds/b7b488f/PolicePursuit.apk`. The user installs it themselves.

## Known issues / not verified
- Placeholder art, no animations; dogs can get stuck at fence corners only when their corner rule finds no clear corner; puddle "reflections" are a tint.
- `.gitignore` comment above `art/generated/` mentions only the OpenAI script (cosmetic).
- An untracked copy of the Go language source sits in the repo root (`api/ bin/ doc/ lib/ misc/ pkg/ src/ test/ go.env PATENTS VERSION CONTRIBUTING.md LICENSE README.md SECURITY.md codereview.cfg`): not ours, never commit it.
- Unity license file expires 2026-12-24 (renew via Unity Hub, update `UNITY_LICENSE` secret).

## Tools, MCP, plugins
- No Unity MCP. GitHub CLI `gh` is not installed; the unauthenticated GitHub API was rate-limited once (60/h) — read run pages in the built-in browser instead.
- **Finding failing CI tests:** game-ci prints the results XML into the job log. In the built-in browser (signed in to GitHub), on a github.com page run `fetch('/Organexa/police-pursuit/commit/<full sha>/checks/<jobId>/logs')` with javascript_tool and regex `<test-case ... result="Failed">` for name, message and `FlowTests.cs:<line>`. No download needed; the `unity-test-results` artifact is the alternative.
- Connected/relevant: Supabase MCP (project `police-pursuit`, ref `dumwtlqllfyhbdxglsvc`), built-in browser, Artifact tool. Playwright and the Fusion plugin failed to connect.
- **Art: the user wants ComfyUI for every image, scene, design and 3D model** (saved in memory). ComfyUI 0.46.0 at `C:\ComfyUI` (venv Python 3.12, PyTorch 2.15 CPU). Start `C:\ComfyUI\run_cpu.bat`; close Unity first if RAM is short (16 GB). Output `art/generated/` (git-ignored, never commit). `tools/gen_image.py` (OpenAI) only if the user asks.
  - Images: `tools/comfy_image.py "<prompt>" --name x` (SDXL Turbo, ~1–3 min per 512×512).
  - 3D: `C:\ComfyUI\venv\Scripts\python.exe tools/comfy_3d.py <image>` (not with `-I`) → BiRefNet removes the background, TripoSR builds a vertex-coloured `.obj` (~3.5 min). Then `... tools/game_mesh.py <mesh.obj> --length L --width W --height H` → game-ready `<name>-game/` (Y up, front +Z, metres, pivot on the ground, ~8k triangles, colours baked to a PNG, white material); pass real width/height, TripoSR makes things too fat. Checked importing into Unity 6000.6.
  - Installed: custom node `ComfyUI-Flowty-TripoSR` (commit a0c94ac, with a local patch in `tsr/system.py` renaming ViT keys for transformers 5; never `pip install -r` its requirements.txt, it pins transformers 4.35), `models/checkpoints/triposr.ckpt` (1.68 GB), `models/background_removal/birefnet.safetensors` (444 MB, MIT), pip `trimesh scikit-image omegaconf imageio fast-simplification xatlas`. All downloads were SHA-256-checked. Hunyuan3D 2.1 is in ComfyUI core but needs a GPU. Ask before any new model download.
  - Made so far: a police car (8,000 triangles, 4.6 × 1.9 × 1.5 m). Good for a parked/background prop, not the car you drive (hidden side and wheels are blobs). **In the game since `7ab263d`:** `Resources/ParkedPoliceCar/` (URP Lit, no `.meta` files committed, as in the rest of the repo), placed by `OpenWorld.ParkPoliceCars()` as 8 parked cars in the strip between the outer roads and the wall (off every road, so roadblock gaps and spike strips are untouched); test `ParkedPoliceCarsSitOffEveryRoad`. The user checked them on the phone (2026-11-28): fine.

## Key decisions
Open world is a separate mode beside the endless run · placeholder art until the user buys character/animation packs (or ComfyUI props stand in) · fairness rules: AI never faster than the player, strips/roadblocks always leave a way through, civilians and dogs cannot be hurt · keyboard keys exist for editor testing · `com.unity.modules.vehicles` and `.particlesystem` added to the manifest.

## GUI work (from 2026-11-29)
- Master prompt: `docs/GUI-MASTER-PROMPT.md` (copy of the Desktop file `# POLICE PURSUIT 3D — UNITY 6 PREMI.txt`, which ends inside section 17). GUI decisions and milestones G1–G5: `docs/DECISIONS.md` (GUI section). Asset list: `docs/ASSET-MANIFEST.md`.
- **G1 done and pushed (`4ed5a6e`, CI fixes up to `58fff8a`): CI green (EditMode 52/52, PlayMode 74/74, APK built), emulator autotest 15/15 with all screenshots reviewed.** `TextSetup` unpacks the TMP Essential Resources .unitypackage itself (a queued package import never runs in a one-shot CI build; uGUI 2.0's package names entries `./guid/...`). Contents: `UI/Style.cs` (palette, metal and fade sprites made in code, ButtonFx press animation, ScreenFade, LightFlash), all text on TextMeshPro (`Editor/TextSetup.cs` imports TMP essentials and makes dynamic SDF fonts on load; gitignored), new main menu, pause menu for every mode (`GameManager.PausedFrom`, `RestartFromPause`), driving dashboard (speed, gear, RPM lamps via `Sound.Rpm`, nitro bar), NITRO button (`OpenWorld.Nitro`, Shift on a keyboard), CAM button (`OpenWorld.CameraView`: chase, far, bonnet; C key), POLICE MODE / ESCAPE MODE (missions list for one side).
- Screenshots in batch mode: `WaitForEndOfFrame` never fires; render `Camera.main` into a RenderTexture with the canvas switched to Screen Space Camera, save raw bytes and convert with `C:\ComfyUI\venv\Scripts\python.exe` (PIL); the project has no image-encoding module. A scratch-only probe did this (not committed).
- Unity's licence works again (Unity Hub installed and signed in, 2026-11-29).

- **G2 done and pushed (`05450fd`): scratch EditMode 53/53, PlayMode 77/77; CI green; emulator autotest 15/15 with all 11 screenshots reviewed.** `UI/GameUI.Pursuit.cs` (objective panel with mission clock and wanted diamonds, two-line radio bar for dispatch/crew lines, status line: TARGET/STATION as police, POLICE distance coloured as the one running, mission progress meter, roadblock/spike alert row with notes, map goal pads, roadblock and suspect markers), `UI/UITheme.cs`, `Mission.Progress`, `OpenWorld.Target/LoseProgress/PadCount`. Screenshots of both HUDs reviewed.

- **G3 done and pushed (`358cd7f`): scratch EditMode 53/53, PlayMode 79/79; CI green; emulator autotest 15/15.** `UI/GameUI.Combat.cs` (weapon card, opponent card, combo pips, GUARD; result screen with stats, unlock note, NEXT MISSION), `WeaponController.ReloadProgress`, `MeleeController.ComboShown`, `GameManager.LastWasFirstWin`; control sets fade on switch. Screenshots of the on-foot HUD and both result screens reviewed.

- **G4 built and tested on the scratch copy (EditMode 56/56, PlayMode 79/79; server `node --test` 8/8), not committed:** `UI/Showroom.cs` (3D bay, turntable, lights, RenderTexture camera, `ShowroomView` drag/wheel), `UI/GameUI.Garage.cs` (garage screen: carousel, stats with upgrade preview, upgrade buttons, paint chips, unlock/select/buy), `Core/Upgrades.cs`, `SaveData` upgrades/paints/merge, `QueuedRun.engine_level`, `shared/cars.json` "upgrades", `submit-score` engine check. **`submit-score` must be redeployed (ask the user first) before a build with upgrades reaches players.** Newer editors log an editor-only URP `.urtshader` error the first time an extra camera renders; the garage test lets only that message through.

## Exact next steps
Working through `docs/GAP-ANALYSIS.md` milestones in order (the user said "go in that order"). Milestones 1–3 are done; 4 is done except the phone part. Ask the user which to take next; don't start one unasked.
1. Milestone 4, phone part: real frame rates/profiler on the user's phone over USB, or Firebase Test Lab (account set up by the user).
2. The user still has to try Settings > Controls layout (hand, button size, motion blur) on the phone; the autotest doesn't open Settings.
3. Milestone 5 (animations): waits on the user's character-pack decision.
4. Milestones 6 and 7 done: Mission 2 (play it on the phone: `docs/PHONE-CHECK.md` round 6); `docs/DECISIONS.md` and `docs/TEST-REPORT.md` written 2026-11-29 (keep both current after each milestone). Local scratch tests work again.
5. Optional: dismiss the "System UI isn't responding" dialog in `tools/android_autotest.py`.
Open questions that are the user's: character art and animations; open-world scores on the leaderboard (needs a server rule); committing `docs/GAP-ANALYSIS.md`.
