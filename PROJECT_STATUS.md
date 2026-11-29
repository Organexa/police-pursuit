# Project status — Police Pursuit (2026-11-29)

- **Endless run (F1–F14):** built, merged to `main`, backend and admin panel deployed; Android build works on the user's phone. Details: `docs/PROGRESS.md`.
- **Open world (OW1–OW43) and the master-prompt milestones:** on `feat/f1-f14`. Milestones 1–3, 6 (Mission 2 "Downtown Pursuit") and 7 (`docs/DECISIONS.md`, `docs/TEST-REPORT.md`) are done. Milestone 4 is done except phone profiling, and milestone 5 (animations) waits on the character-pack decision. See `docs/GAP-ANALYSIS.md`.
- **GUI (master prompt `docs/GUI-MASTER-PROMPT.md`):** G1 is done and on GitHub (`58fff8a`; CI green, emulator autotest 15/15): TextMeshPro, the new theme, main menu, pause menu for every mode, driving dashboard, nitro and camera views. G2 (pursuit and jailbreaker HUDs, minimap markers, objective and radio) is done (`05450fd`; CI green, emulator autotest 15/15); G3 (on-foot and melee HUD, result and rewards screens) is done (`358cd7f`; CI green, emulator autotest 15/15); G4 (3D garage showroom, free paint, upgrades with the server check) is built and tested on the scratch copy, not committed, and `submit-score` is not redeployed yet; G5 is planned in `docs/DECISIONS.md`.
- **Tests:** scratch copy, Unity 6000.6.10f1: EditMode 56/56, PlayMode 79/79 (G4); submit-score `node --test` 8/8. Last CI run green on `358cd7f`; emulator autotest 15/15 on its APK.
- **Not verified:** G1 and Mission 2 on the user's phone; real-phone performance.
- **Next:** see "Exact next steps" in `SESSION_HANDOVER.md`.
