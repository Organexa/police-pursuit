# Gap analysis — Master Development Prompt vs. the game (2026-11-28)

Compares the user's *Master Development Prompt — Police Pursuit 3D* (on their Desktop; §2 asks for this analysis) with the
open-world mode on `feat/f1-f14` at `5e9572b`. The endless-run mode (F1–F14, `docs/PRD.md`) is outside that prompt.
The project's own rules (`CLAUDE.md`: test first, commit only when asked) take precedence where the two differ.

**Key:** ✅ done (tested in PlayMode and on the phone) · ◐ partly · ❌ missing · ⛔ blocked on a decision or asset.

## Where it stands, by section

| § | Area | Status | What exists / what is missing |
|---|------|--------|-------------------------------|
| 2 | Protect the existing project | ✅ | Built inside the existing project; nothing recreated or deleted; tests on a scratch copy; Unity version never upgraded. |
| 3 | Two roles (police, escaped prisoner) | ◐ | Both playable in Midnight Prison Break on shared systems. Missing: patrol, dispatch calls, backup calls, vehicle switching, checkpoint escapes. |
| 4 | Vehicle physics | ◐ | Rigidbody + WheelColliders, balanced handling, handbrake slide, roll-over recovery, siren and light bar. Missing: gears, torque curve, ABS, traction/stability control, surface and wet grip, damage, skid marks, smoke, head/brake lights, vehicle classes, handling presets (`VehicleController` notes this as a shortcut). |
| 5 | Cameras | ◐ | Chase camera with speed FOV, wall avoidance, CAM toggle. Missing: hood/cockpit, shake settings, cinematic/replay cameras, motion-sensitivity options. |
| 6 | Vehicle ↔ on foot | ◐ | EXIT/ENTER, safe exit side, police chase you on foot, car dies at the garage. Getting out plays a door-shutting gesture (2026-12-01). Missing: getting-in animation and doors (the car models have none), seats/occupants, AI entering cars, the central `PlayerStateMachine` (on-foot vs driving is a flag on `OpenWorld`). |
| 7 | Character controller | ◐ ⛔ | Walk, sprint, jump, look, stamina, health, wading. Missing: crouch, strafe, aim mode, hit reactions, footsteps. **No animation at all** (capsules) — waits on the character/animation pack. |
| 8 | Ranged combat | ◐ ⛔ | Fictional Pulse Pistol / Scrap Blaster in `WeaponData` (ScriptableObject), `IDamageable`, magazine/reload, 15° aim assist, flash and spark, no gore, civilians cannot be hurt. Missing: inventory, aim mode, armour, recoil, combat audio, AI combat states beyond the one suspect; animations ⛔. |
| 9 | Melee | ◐ ⛔ | Light/heavy, 3-hit combo, lock-on, block, dodge, stamina, spam refusal, suspect guards and strikes. Missing: counter, grapple, difficulty settings; animations ⛔. |
| 10 | Police AI | ◐ | Chase in sight or along the road grid, swerve/brake for traffic and people, back out when stuck, slow for turns, roadblocks that join the chase, helicopter, dogs, spike strips; never faster than you. Missing: patrol/dispatch/investigate/search states, backup spawning, police leaving their car, distance-based AI updates. |
| 11 | Suspect AI | ◐ | Escapee drives away from you, speeds up under your siren, bails out armed, fights, surrenders at 35%. Missing: fear/confidence parameters, difficulty scaling, varied behaviour between runs. |
| 12 | Wanted system | ◐ | 5 stars (+1 per 30 s, lose them out of sight), helicopter from 4. Missing: per-level ScriptableObjects, unit counts, rewards by level; the music layers follow the endless run's `game.Wanted` and only play while driving in the endless run, so in the open world only the bass layer plays. |
| 13 | Arrest and capture | ◐ ⛔ | Surrender, hold-to-arrest with progress, escort, rides along, station delivery, result screen, 500 coins. A cuffed suspect's arms are posed behind the back in code with the cuffs on the wrists (2026-12-01; no cuffing clip in the pack). Missing: a separate "escaped prisoner captured" screen. |
| 14 | Open world | ◐ | 4×4-block district: tunnel, canal and bridges, park, pond, station pad, rain/fog, puddles, traffic lights, traffic, pedestrians, parked police cars. A fuel station (stop under the canopy to repair) and Blackwater Prison (walled yard, open gate, cell block, guard tower) added 2026-12-01. Missing: highways, residential/industrial/rural/mountain/forest, day/night cycle, LOD/occlusion/streaming. (§14 itself says finish the slice first.) |
| 15 | Traffic and pedestrians | ◐ | Grid lanes, signals, stop for people, pull over for sirens, respawn, density by preset, pedestrians cross on red. Missing: object pooling for cars, distance-based simulation, spline network. |
| 16 | Missions | ◐ | Midnight Prison Break with intro, side choice, objectives, 5-minute limit, fail/retry, reward, saved wins. Missing: missions 2–10, dialogue, cutscenes, checkpoints, mid-mission save/resume. |
| 17 | Vertical slice | ◐ ⛔ | Playable end to end and checked on the phone (2026-11-28, all 43 OW tickets). Not "complete" by §17's own bar: no animations, cinematic intro is text only. |
| 18 | Mobile UI | ◐ | Context-only buttons (drive / on foot), spaced for thumbs (tested), siren, horn, CAM, wanted stars, objective line, health/stamina as text. Missing: mini-map, RPM, bars for health/stamina/vehicle condition, button size/opacity/left-handed settings, boost. |
| 19 | Visuals | ◐ | URP, neon glow, fog, lit windows, puddle tint, Low/Medium/High presets. Missing: Ultra preset, reflection probes, real reflections, character/vehicle materials (placeholder shapes; private car models where available; ComfyUI props). |
| 20 | Audio | ◐ | Synthesised engine (open world: five-gear pitch, milestone 1), siren by distance, horn, splash, layered music. Skid squeal, open-world crash sound, footsteps and open-world music by wanted level added 2026-12-01, then city ambience and a radio blip before each mission line. Music and ambience duck under dispatch lines (2026-12-01); all levels are set in `Sound.Update`, which stands in for a mixer. Missing: a spoken dispatch voice, a Unity AudioMixer asset (only the editor can make one). |
| 21 | Progression | ◐ | Coins, garage and shop, leaderboard (endless run), mission wins saved and merged in the cloud. Career XP, ranks and achievements added 2026-11-30; daily challenges (three a day, coins and XP) 2026-12-01. Missing for open world: ratings, customisation. No real-money prizes (as required). |
| 22 | Architecture | ◐ | Adapted, not duplicated: `Scripts/Core`, `Scripts/Gameplay`, `Scripts/UI`; one `GameManager`. Not the `Assets/_PolicePursuit/` layout (acceptable: §22 says adapt). Few events/interfaces; `OpenWorld` owns most systems. |
| 23 | Android performance | ❌ | 30/60 fps targets by preset, fixed-size print pool. **Never profiled**; no LODs, occlusion culling, instancing checks, thermal tests. Windows PC build never made. |
| 24 | Tests | ✅ | 43 EditMode + 56 PlayMode tests, CI on every push, phone checks per round. Missing areas: save/load in the open world, mobile input, object pooling. |
| 25 | Context and docs | ◐ | Lite workflow, no unneeded subagents, scoped searches, handover kept. Have `CLAUDE.md`, `docs/PROGRESS.md`, `docs/ARCHITECTURE.md`, `docs/TESTING.md`, `docs/FEATURE-TICKETS.md` (as TASKS). Missing: `DECISIONS.md`, `TEST-REPORT.md`. |
| 27 | Milestone reports | ◐ | Reports give changes, tests and what is left, not the exact 6-point format. |

## Blockers (yours to decide)

1. **Character art and animations** (§6–9, §13, §17): buy a pack (humanoid rig + locomotion, combat, arrest/handcuff clips), or keep capsules. Most of the remaining slice polish depends on this.
2. **Performance evidence** (§23): needs a profiler session on a real mid-range Android device.
3. **Open-world scores on the leaderboard** (§21): needs a server rule first.

## Suggested next milestones (one at a time, tested, then phone-checked)

| # | Milestone | Why now | Prompt § |
|---|-----------|---------|----------|
| 1 | Vehicle feel: brake/head lights, skid marks and tyre smoke, simple gearbox sound, collision damage with a vehicle-condition state. **Done 2026-11-28** (plus traction control) | No art needed; biggest feel gain while driving | 4, 20 |
| 2 | HUD: mini-map, health/stamina/vehicle bars, button size + left-handed option. **Done 2026-11-28** (`d616c48`) | No art needed; §18 lists them for the slice | 18 |
| 3 | Central player state machine replacing the on-foot flag. **Done 2026-11-28** (`2d68bfe`) | Prerequisite for animations and the later missions | 6 |
| 4 | Profiler pass on the phone, LODs for city tiles and props, Ultra preset. **Done without the phone 2026-11-28** (`5bb56fc`: LODs, Ultra, motion blur setting); phone profiling open | Evidence the prompt requires before claiming performance | 19, 23 |
| 5 | Animations (after the art decision): locomotion, punch/kick, aim/reload, handcuff | Completes the vertical slice | 7–9, 13, 17 |
| 6 | Mission 2 (Downtown Pursuit) on the mission framework, with checkpoints and dialogue lines. **Done 2026-11-29** (`fccb666`, both sides) | Starts §16 once the slice is complete | 16 |
| 7 | `DECISIONS.md` and `TEST-REPORT.md`. **Done 2026-11-29** | Docs §25 asks to maintain | 25 |
