# TEST-REPORT — Police Pursuit

_Last updated: 2026-11-29, for `fd5ac84` on `feat/f1-f14` (code last changed in `009c516`)_

> **What this doc is:** the latest test results, what they cover and what is still untested. The master development prompt (section 25) asks for it. How the tests are run is in `TESTING.md`; the history of earlier runs is in `PROGRESS.md`.

## Latest results

| Check | Where | Result | Commit |
|---|---|---|---|
| EditMode (pure C#) | GitHub CI, `test` run #111 | **51/51 passed** | `009c516` |
| PlayMode (game runs headless) | GitHub CI, `test` run #111 | **69/69 passed** | `009c516` |
| Edge Functions and database rules (RLS) | GitHub CI, `backend` job, run #111 | passed | `009c516` |
| Device autotest | `Medium_Phone_API_37.0` emulator, CI's debug APK from `android-check` #37 (SHA-256 checked) | **15/15 passed**, 0 errors or exceptions logged, all 11 screenshots looked at | `009c516` |
| Phone check | Your phone, `PHONE-CHECK.md` rounds 1–5 | all ticked | 2026-11-28 build (before milestones 3, 4 and 6) |
| Scratch copy (local Unity 6000.6.10f1) | this PC | **not run**: "No valid Unity Editor license found" (Unity Hub is not installed) | — |

Emulator figures (not phone performance; the emulator translates Arm code): 34.7 fps average, 15 fps at the 5th percentile, 94 MB memory.

## What the tests cover

| Area | Tests (PlayMode unless marked) |
|---|---|
| Endless run, menus, ads, IAP, cloud save, leaderboard | `MenuRunPauseBustedResultsMenu`, `ContinueOnceThenDoubleCoins`, `CriticalUpdateStopsTheRun`, `TutorialCanBeStartedAndSkipped`; EditMode `ScoreMatchesSharedCases`, `CloudSaveMergeRules`, `ScoreUploadAndLeaderboardReplies`, `PurchasesAreGrantedOnce`, `InterstitialAtMostOnceEveryThreeRuns` and others |
| Driving and car feel | `OpenWorldCarDrivesBrakesAndReturnsToMenu`, `CarLightsBrakeLightsAndCrashDamage`, `HandbrakeSlideLeavesSkidMarksAndSmoke`; EditMode `EngineChangesGearAndThePitchDropsAtEachChange` |
| On foot, combat, arrest | `OpenWorldLeaveTheCarWalkAndGetBackIn`, `OpenWorldShootReloadAndGetShotAt`, `OpenWorldMeleeComboBlockAndDodge`, `OpenWorldSurrenderCuffEscortAndDeliver`, `PlayerStateMachineFollowsThePlay`; EditMode `PlayerStatesOnlyChangeAlongTheirRules`, `HealthGoesDownOnceAndRestores` |
| Police, wanted level, helicopter, dogs, spikes, roadblocks | about 30 tests, e.g. `OpenWorldPoliceCatchAParkedCar`, `LosingThePoliceDropsTheWantedLevel`, `HelicopterSearchlightAtWantedFour`, `PoliceDogChasesYouOnFoot`, `SpikeStripBlowsYourTyresButLeavesALaneClear`, `RoadblockLeavesAGapAndClears`; EditMode `CrossroadSpikesAlwaysLeaveOneWayOut` |
| Traffic, lights, pedestrians | `OpenWorldTrafficDrivesStopsAndCrashes`, `OpenWorldTrafficWaitsForGreen`, `OpenWorldPedestriansWalkPanicAndCannotBeHurt`, `OpenWorldPedestriansCrossOnRed`, `PedestrianWalksBackwardsPastAnOuterCorner`, `SirenHoldsPedestriansAtTheKerb` and others |
| Missions | `PrisonBreakAsPolice`, `PrisonBreakAsPrisonerEscapesAndCanFail`, `DowntownPursuitAsPolice` (stinger stop, surrender, arrest, 750 coins), `DowntownPursuitAsRobberRetriesFromTheCheckpoint` (line queue, checkpoint retry with the clock restored), `MissionsListLocksMissionTwoUntilMissionOneIsWon`; EditMode `MissionsUnlockInStoryOrderAndRetryFromTheStart`, `MissionsWonMergeAndFleeingPicksTheFarRoad` |
| HUD, controls, graphics | `HudBarsAndMiniMapFollowTheGame`, `OnFootButtonsKeepAThumbsWidthApart`, `LeftHandedAndLargerButtonsKeepTheirGaps`, `MotionBlurOnlyWhenTurnedOn`, `PropsAndParkedCarsDropDetailWithDistance`, `UsesTheUniversalPipeline`; EditMode `UltraAddsCarsAndSmoothingAndIsNeverPickedForYou` |
| On a device (emulator autotest) | boot, app name, free roam, acceleration, brake lights, skid marks, exit car, walk, shoot, enter car, 16 street props, crash damage, Mission 1 start, siren, no errors |

## Bugs the tests found in the latest rounds

| Found by | Bug | Fixed in |
|---|---|---|
| CI PlayMode, `OpenWorldPedestriansWalkPanicAndCannotBeHurt` | Pedestrians walking anticlockwise froze for good at the district's outer corners. | `009c516` |
| CI PlayMode | Two tests depended on test order (delivery count carried over from the new Mission 2 test). | `040b16a` |
| CI PlayMode | Police stalled at 7.7 m, outside the 7 m bust range. | `11ed156` |
| Phone check | FIRE, RELOAD and DODGE buttons caught each other. | `b437033` |
| Emulator screenshots | Tyre smoke drew as opaque grey squares. | `6e34e82` |
| Emulator screenshots | After a teleport the camera lagged behind the car and blurred (badly framed prop shots; led to the motion blur setting). | `6922c6c`, `5bb56fc` |

## Not tested yet

- **Mission 2 on a device:** covered by CI tests only. The autotest starts Mission 1 only, and you have not played Downtown Pursuit or the Missions list on your phone yet.
- **Settings > Controls layout on your phone** (hand, button size, motion blur): the autotest does not open Settings.
- **Real phone performance** (milestone 4's phone part): no profiler run on a real device yet.
- **Windows PC build:** never made.
- **Local scratch tests:** blocked until the Unity licence is back on this PC.
- **Missing test areas:** saving and loading in the middle of the open world, and touch input on a real screen (tests set the inputs directly).
