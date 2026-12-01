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
| 2026-12-01 | Characters come from a free CC0 pack (Quaternius "Ultimate Modular Men": Swat and Punk), an exception to "ComfyUI for all art". | ComfyUI + code motion failed: TripoSR fused the figure's arms into its body, and SDXL Turbo would not draw a T-pose to cut it from. You chose the CC0 pack. | you |
| 2026-12-01 | The on-foot player is the first animated character: Swat for police and free roam, Punk for the escape side; its clip follows its state (idle, walk, run, punch, kick, roll, guard, cuffing, shooting, down). No hands-up or handcuff clips exist in the pack. | Milestone 5 step 1; the suspect, guard and pedestrians are next. | built |
| 2026-12-01 | The suspect is the Punk and the prison guard the Swat character. Stand-ins for clips the pack lacks: a surrendered suspect waves (looping) under the raised-hands bar; a cuffed one walks or idles with the cuffs shown; a downed one plays Death instead of tipping the capsule over. | Milestone 5 step 2; no hands-up or handcuff clips exist in the CC0 pack. | built |
| 2026-12-01 | Handcuffs are a code pose: after the clip, a cuffed suspect's upper arms hang down and back and the forearms meet behind the back, with the cuffs moved onto the wrists. Getting out of a car plays the pack's Interact clip for 0.6 s; getting in stays instant. | The pack has no cuffed or car-door clips, and the car models have no doors; an instant ENTER keeps the controls and tests as they are. | built |
| 2026-12-01 | Pedestrians are the pack's Casual_Hoodie, Casual_2, Suit and Worker in turn: walk, a quicker walk when hurried, run when panicked, idle while waiting to cross, a roll when diving from a car. The six character files add about 48 MB to the repository. | Milestone 5 step 3, your choice. | you |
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
| 2026-12-01 | Mission 3 "The Handoff" (police and dealer), built around the systems no mission used yet: the helicopter, roadblocks, the police dog and wet footprints. 5 minutes, 1,000 coins, opens after Mission 2. | Your approval of the design. | you |
| 2026-12-01 | Police side: stop at the stakeout with the siren off; a siren within 70 m of the meeting point makes the dealer bolt early. The helicopter tracks the dealer's car (30 s to lose them instead of 15 while it is overhead); a held roadblock across its road stops it and the dealer comes out armed. | As designed; reuses Mission 1's fight and Mission 2's chase rules. | you |
| 2026-12-01 | Dealer side: stop on the meeting point for 5 s; the raid is the open world's own chase; once you lose them, ditch the car at the east bridge and walk to the safehouse with a dog let out 36 m behind you. The park fences (dogs cannot jump them) and the pond are the way to shake it off. | As designed. | you |
| 2026-12-01 | A mission roadblock is "held": no spike strip (it would catch your own police car), it never joins a chase and stays until the mission clears it. | The free-roam roadblock clears itself when nobody chases you, and its strip is for the player. | built |

## GUI (master prompt `docs/GUI-MASTER-PROMPT.md`)

| Date | Decision | Why | Who |
|---|---|---|---|
| 2026-11-29 | The Unity 6 GUI prompt on the Desktop is the master prompt for all UI work; its earlier Unreal-worded version is replaced. | Your instruction; the game is Unity 6. | you |
| 2026-11-29 | GUI milestones G1–G5 (the prompt's own milestone list is missing; the file ends inside section 17): G1 theme, main menu, pause, driving HUD; G2 pursuit and jailbreaker HUDs, minimap, objectives; G3 on-foot and melee HUD, automatic HUD switching, result and reward screens; G4 3D garage; G5 splash, logo, loading, settings. | Smallest useful order; each builds on the theme. | you |
| 2026-11-29 | Stay on uGUI built in code; TextMeshPro for all text. | Prompt section 3; no editor scenes or prefabs to keep in sync. | you |
| 2026-11-29 | TMP resources and font assets are made on load by `Editor/TextSetup.cs` and gitignored, like the URP assets. | The scratch editor (uGUI 2.6) is newer than the project's (uGUI 2.0); nothing generated by a newer editor is committed. | built |
| 2026-11-29 | Canvas reference stays 800 × 450 (the prompt suggests 1920 × 1080). | Same 16:9 shape and the same result on screen; changing it would rewrite every UI number. | you |
| 2026-11-29 | Orbitron (headings, digits) and Rajdhani (text), SIL Open Font License, from Google's fonts repository. | Dashboard typography with no paid packs. | you |
| 2026-11-29 | Nitro is real gameplay in the open world: 1.6× torque and 120% top speed for 4 s, refills in 20 s once let go; police stay slower than your normal top speed. | The prompt forbids fake HUD values; a nitro meter needs nitro. | you |
| 2026-11-29 | RPM and gear on the dashboard come from the engine sound's five-gear model; no separate fake gauge. | One model drives what you hear and what you see. | built |
| 2026-11-29 | The open world now pauses (II button, Android back); Restart and Quit moved from the HUD into the pause menu. | Prompt section 7 asks for a pause button; fewer buttons on the driving screen. | built |
| 2026-11-29 | Main menu buttons: PLAY (endless run), POLICE MODE, ESCAPE MODE, MISSIONS, CAREER, GARAGE, PROFILE, SETTINGS, LEADERBOARD, SHOP (CAREER and PROFILE since 2026-11-30). | No button that leads nowhere. | built |
| 2026-11-29 | Themes stay as code constants (`UI/Style.cs`) until G2 needs a second (Jailbreaker) theme; then a ScriptableObject theme. | One theme does not need an asset yet. | built |
| 2026-11-29 | G2: one HUD layout for every mode with a per-mode accent (`UITheme` ScriptableObject: police blue, jailbreaker red, free roam silver); its code lives in `UI/GameUI.Pursuit.cs`. | Prompt section 8: different themes, consistent navigation. | built |
| 2026-11-29 | Mission progress on the HUD is each mission's own stages plus real progress inside the stage (pressure on the escapee, stinger hit, arrest steps, how close you are to losing the police). | No fake progress values. | built |
| 2026-11-29 | Left out of G2: police backup status (the game has no backup units), a separate emergency-light switch (lights follow the siren), a full-screen map with waypoints (no route-finding to drive it). | Prompt: only show what gameplay supports. | built |
| 2026-11-29 | Your map marker stays blue in every mode; red is always the police, orange the suspect, green a goal. | A red you-marker on the escape side read as a police car. | built |
| 2026-11-29 | "Suspects delivered" and "Busted" counters show in free roam only. | In missions they covered the middle of the screen with an unrelated tally. | built |
| 2026-11-29 | G3: on-foot HUD shows a weapon card (name, rounds, reload bar), an opponent card (who, state, health) within 15 m, combo pips while a punch chain can go on, and GUARD while blocking; code in `UI/GameUI.Combat.cs`. | Prompt section 9, from real combat values. | built |
| 2026-11-29 | No weapon selection or aim button yet: you carry one weapon and aim assist aims. | Prompt: only show what gameplay supports. | built |
| 2026-11-29 | One result screen for complete and failed (green or red title) with time, reward, coins, missions won out of 4, and "NEW MISSION UNLOCKED" on a mission's first win, plus NEXT MISSION; failed attempts past a checkpoint keep "From checkpoint". | Prompt sections 30–32 (complete, failed, rewards and progression) without three near-copies of a screen. | built |
| 2026-11-29 | Driving and on-foot controls fade in when they switch (0.2 s). | Prompt section 9: smooth automatic HUD transitions. | built |
| 2026-11-29 | G4: a 3D showroom (one car on a turntable, red and blue lights, own camera into a RenderTexture, built 500 m below the city and switched on only while the garage is open; smaller picture on Low). | Prompt section 10; one car in memory at a time. | built |
| 2026-11-29 | Free paint per owned car: the car's own colour plus 8 (`Upgrades.Paints`), saved and synced; used in the endless run. | Your choice: "Free paint per car". | you |
| 2026-11-29 | Upgrades: engine (+3% top speed per level), handling (+0.4), armour (+5%, capped at 50%), levels 0–3 per car at 300, 700 and 1,500 coins. Saved per car; the cloud merge keeps the higher level. | Your approval of the design. | you |
| 2026-11-29 | The score server allows an engine upgrade's higher top speed: runs send `engine_level`; the rules live in `shared/cars.json` for the game and the server. The server cannot prove the upgrade is owned (as with the car). | Otherwise upgraded runs near the limit would be refused. | you |
| 2026-11-29 | The new `submit-score` is deployed only after asking you, before any build with upgrades goes to players. | Your choice. | you |
| 2026-11-29 | No pinch zoom (buttons and mouse wheel) and no accessories in the garage. | Accessories do not exist in the game; buttons cover zoom on every device. | built |
| 2026-11-29 | The device autotest also opens the garage and takes a screenshot of the showroom, and checks the start-up screens. | The showroom with the real car model can only be seen on a device. | you |
| 2026-11-29 | G5 start-up: Organexa splash, Police Pursuit logo, then a loading screen whose bar follows real work (the open-world city is built there, so the first visit no longer stalls). The game waits paused underneath; a tap skips ahead; nothing here changes which screen you land on. | Prompt section 5, screens 1–3; no fake progress. | built |
| 2026-11-29 | G5 settings: one screen with tabs (Graphics, Audio, Controls, Camera, Accessibility, Privacy); new options: default driving view, look sensitivity on foot, reduced motion (no fades, flashing bars, press animations or showroom spin). Language is shown as English only. | Prompt section 5, screens 33–40; the game has no other language yet. | built |

| 2026-11-30 | Career is a rank ladder: 10 ranks (Rookie to Chief at 0, 500, 1.5k, 3k, 5k, 8k, 12k, 17k, 23k, 30k XP); reaching the n-th rank pays 100 x n coins once. XP = 1 per 100 m in the endless run, 5 per near miss, 50 per arrest, 50 per escape, 200 per mission side won. | Your choice ("Rank ladder") and approval of the design. | you |
| 2026-11-30 | XP is worked out from saved lifetime totals, never stored, so every phone shows the same rank after a cloud merge; the highest rank paid is saved so a reward is never paid twice. | One source of truth; no drift between phones. | built |
| 2026-11-30 | Profile shows the Google name (or GUEST), rank, endless-run totals (best, coins, runs, distance, near misses), city totals (arrests, escapes, busted, time) and the garage (cars owned, upgrade levels, achievements). | Your choice of all three groups. | you |
| 2026-11-30 | 12 in-game achievements, each paying coins once, saved and synced (union in the cloud merge), announced with a pop-up; no Google Play Games. | Your choice ("In-game, synced"); Play Games needs a Play Console setup. | you |
| 2026-11-30 | Lifetime totals merge as the larger of the two phones' values, not the sum. | A sum would count the same play twice after each sync; one phone is the norm. | built |
| 2026-11-30 | Ranks and achievements reached before they existed are paid at the first start (end of the intro), and after a purchase or a cloud merge. | Existing players are not left behind. | built |
| 2026-11-30 | "Collector" needs every car, premium cars (bought with money) included. | As approved ("every car owned"); change it to coin cars only if you prefer. | you |

## Still open (yours to decide)

- Character art and animations (blocks milestone 5).
- Open-world scores on the leaderboard (needs a server rule first).
- Phone performance evidence: your phone over USB, or Firebase Test Lab with an account you set up.
| 2026-12-01 | Daily challenges: three a day (UTC) from a pool of six, the same on every phone; progress is the growth of the lifetime totals since the day began, each pays 100-150 coins and 60-100 career XP once. Today's progress stays on the phone; the daily XP merges by max. | No new counters during play; reuses the career rules and pop-ups. | built |
| 2026-12-01 | A fuel station replaces the building south-west of the centre (stopping 2 s under its canopy repairs the car and refills the nitro) and Blackwater Prison the one north-east of it (6 m walls, an open gate onto the road Mission 1's escape starts on, cell block, guard tower, floodlights). Both built in code from boxes. | The first two places the gap analysis listed for §14; the prison gives Mission 1's story a place, the fuel station gives a damaged car a way back without a fresh start. | built |
| 2026-12-01 | Mission 1 starts at Blackwater Prison: as the prisoner you start in the yard facing the open gate; as the police the escapee's car starts on the road outside the gate. | The story says the inmate is over the prison wall; the prison now exists, so the mission begins there. | built |
| 2026-12-01 | Mission 1's prison alarm: for its first 60 s the prison's gate and tower lights flash red and a synthesised two-tone klaxon sounds, loud in the yard and silent 150 m away. | Gives the escape its alarm from the story; no audio files. | built |
| 2026-12-01 | Pedestrians held by a siren wait until none has been heard for 0.6 s, not just until the next quarter-second check misses it. | A siren car slowing under 3 m/s for a moment (a bump, a junction) let people step out in front of it; it also made `SirenHoldsPedestriansAtTheKerb` fail on CI now and then. | built |
| 2026-12-01 | Audio mixing stays in code: `Sound.Update` sets every level, and while a dispatch line is on screen the music and ambience duck to 35% over about 0.2 s. No Unity AudioMixer asset. | An AudioMixer can only be created in the Unity editor (no public API), and the repository keeps no editor-made assets or .meta files; the code mixer already gives the ducking. | built |
| 2026-12-01 | Civil cars stay pulled over until no siren has been heard for 0.5 s (the same idea as the pedestrians' 0.6 s). | A siren car dipping under 3 m/s for a moment waved traffic back out; `PoliceSideHasASirenThatClearsTraffic` failed once locally for a reason not pinned down, and this covers the likely one. | built |
