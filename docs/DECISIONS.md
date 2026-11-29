# DECISIONS — Police Pursuit

_Last updated: 2026-11-29_

> **What this doc is:** the decisions behind the game, each with its reason, so a later session does not undo one by accident. The master development prompt (section 25) asks for it.
> Decisions for the endless run and the backend (engine, Supabase, sign-in, ads, anti-cheat, licence) are in `PROGRESS.md` ("Decisions so far") and `MEMORY.md` and are not repeated here.
> **Dates:** when it was decided or first built ("—" = not recorded).
> **Who decided:** "you" = the owner; "built" = chosen while building and kept since.

## How we work

| Date | Decision | Why | Who |
|---|---|---|---|
| 2026-11-26 | Test before committing; commit and push only when you say so. | You review every step; nothing half-tested lands on GitHub. | you |
| 2026-11-26 | Tests run on a scratch copy with Unity 6000.6.10f1. The project stays on 6000.3.29f1 and is never upgraded. | An upgrade cannot be undone; the copy keeps the real project untouched. | you |
| 2026-11-28 | Work through `GAP-ANALYSIS.md` one milestone at a time, in its order. | The master prompt asks for one milestone at a time; the order puts what everything else needs first. | you |
| 2026-11-28 | Every CI build is also run on the Android emulator (`tools/android_autotest.py`), and every screenshot is looked at. Emulator frame rates are not taken as phone performance. | Screenshots caught bugs the tests could not (opaque smoke, camera lag). The emulator translates Arm code, so its frame rate means nothing. | you / built |
| 2026-11-29 | With no Unity licence on this PC, a change may be pushed untested so CI runs the tests; it is then fixed until CI is green. | You chose "Push, test on CI" over signing in locally. CI caught three problems in the Mission 2 push. | you |
| 2026-11-28 | Measure before tuning (a scratch-only probe test, never committed). | Guessed values were wrong before (wheel slip signs, traction). | built |

## Open world

| Date | Decision | Why | Who |
|---|---|---|---|
| 2026-11-27 | The open world is a second mode beside the endless run, not a replacement. | You chose "add as new mode". | you |
| 2026-11-27 | The whole district is built in code at runtime (`OpenWorld.cs`); no scene edits. | Code diffs and merges cleanly, and PlayMode tests can build the world headless. | built |
| 2026-11-27 | Placeholder shapes (boxes, capsules) until you decide on a character/animation pack. | Animations, door use and handcuff clips depend on that pack; it is your purchase. | you |
| — | Every image, prop and 3D model is made with local ComfyUI (TripoSR models only as background props). | Your wish; TripoSR's hidden sides are too rough for the car you drive. | you |
| 2026-11-27 | Fairness rules: AI cars are never faster than yours; spike strips and roadblocks always leave a way through; civilians and dogs cannot be hurt. Mission 2's stinger punctures only the getaway car. | The prompt protects civilians; a chase you cannot win is not fun. | built |
| 2026-11-27 | Fictional weapons (Pulse Pistol, Scrap Blaster), no gore; a downed player starts over with no injury shown. | The master prompt asks for fictional weapons and no gore. | prompt |
| 2026-11-28 | Folders stay `Scripts/Core`, `Gameplay`, `UI`, not the prompt's `Assets/_PolicePursuit/` layout. | Section 22 says to adapt to the existing project; moving files would break history and the endless run. | built |
| 2026-11-28 | AI cars steer in `FixedUpdate`. | Long CI frames ran many physics steps on stale steering. | built |
| 2026-11-28 | Traction control at wheel slip 0.5. | Measured: 3 s launch 42 → 48 km/h, wheelspin halved. | built |
| 2026-11-28 | One `PlayerStateMachine` with the prompt's 10 player states and the changes allowed between them (milestone 3). | Animations and new missions need one record of what the player is doing; a flag could not say "mid-strike". | built |
| 2026-11-28 | Motion blur is a setting: off by default, only on High and Ultra. | Section 5 asks for little blur on phones; it smeared every camera jump. | built |
| 2026-11-28 | An Ultra preset (4x MSAA, 20 cars and pedestrians) that is never picked automatically. | High-end phones can opt in; nobody gets it by surprise. | built |
| 2026-11-28 | Props and parked police cars are LOD groups (a quarter-detail copy, culled below 1.2% of screen height). | Cheaper draw calls far away, no visible pop up close. | built |

## Missions

| Date | Decision | Why | Who |
|---|---|---|---|
| 2026-11-27 | Mission 1 is the prompt's vertical slice, "Midnight Prison Break", playable as police or prisoner. | Section 17: one complete mission first. | prompt |
| 2026-11-29 | Missions share a base class (`Mission`: stages, time limit, queued dispatch/crew lines, checkpoint, reward); each mission is a subclass. | Section 16 asks for a reusable framework; ten missions in one class would not stay readable. | built |
| 2026-11-29 | Mission 2 "Downtown Pursuit" is playable on both sides (police, robber). | You chose "Police and robber". | you |
| 2026-11-29 | Checkpoints let a failed attempt retry from the last stage reached; they are not saved when the app closes. | You chose "Retry from stage" over save and resume. | you |
| 2026-11-29 | A "Missions" menu lists the missions; each one opens after the one before is won (either side). | You chose the missions list. | you |
| 2026-11-29 | Mission text is shown as lines on screen; no voice or cutscenes yet. | No voice or animation assets yet. | built |

## Still open (yours to decide)

- Character art and animations (blocks milestone 5).
- Open-world scores on the leaderboard (needs a server rule first).
- Phone performance evidence: your phone over USB, or Firebase Test Lab with an account you set up.
