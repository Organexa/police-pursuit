using System;
using System.Collections;
using PolicePursuit.Gameplay;
using PolicePursuit.UI;
using UnityEngine;

namespace PolicePursuit.Core
{
    public enum GameState { Menu, Run, Pause, Busted, Results, FreeRoam, MissionResult }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; } = GameState.Menu;
        public RunStats Stats { get; } = new RunStats();
        public PlayerCar Player { get; private set; }
        public Traffic Traffic { get; private set; }
        public CarCamera Cam { get; private set; }
        public GfxPreset Preset { get; private set; }
        public int Wanted { get; private set; } = 1;
        public int TutorialStep { get; private set; } // 0 = normal run, 1 steer, 2 drift, 3 dodge
        public SaveData Settings { get; private set; } // read-only snapshot; never save from it
        public Auth Auth { get; private set; }
        public CloudSave Cloud { get; private set; }
        public Shop Shop { get; private set; }
        public Sound Sound { get; private set; }
        public OpenWorld World { get; private set; } // built on first entry
        public IAds Ads { get; set; } // tests swap in a fake
        public float ContinueLeft { get; private set; } // seconds the "Continue" offer stays up
        public bool CanDouble => State == GameState.Results && !doubled && Stats.Coins > 0 && Ads.RewardedReady;

        Ads realAds;
        bool continued, doubled;

        RoadTiles road;
        Coins coins;
        float stepTime;
        GameUI ui;

        // shortcut: no scene yet, the world is built in code; a build still needs one (empty) scene in Build Settings.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance == null) new GameObject("Game").AddComponent<GameManager>();
        }

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;

            Preset = GraphicsPresets.Load();
            GraphicsPresets.Apply(Preset);

            if (FindAnyObjectByType<Light>() == null)
            {
                var sun = Child<Light>("Sun");
                sun.type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(50, -30, 0);
            }

            Player = Child<PlayerCar>("Player");
            road = Child<RoadTiles>("Road");
            SaveData.MigratePrefs(SaveData.DefaultPath);
            Traffic = Child<Traffic>("Traffic");
            coins = Child<Coins>("Coins");
            Traffic.Init(Player);
            coins.Init(Player);
            Cam = CarCamera.Create(Player.transform);
            ui = Child<GameUI>("UI");
            Sound = Child<Sound>("Sound"); // before the UI builds its buttons
            Sound.Init(this);
            ApplySettings(SaveData.Load(SaveData.DefaultPath));
            Auth = Child<Auth>("Auth");
            Cloud = Child<CloudSave>("CloudSave");
            Cloud.Init(Auth);
            Ads = realAds = Child<Ads>("Ads");
            Shop = Child<Shop>("Shop");
            ui.Init(this);
            Shop.Changed += () =>
            {
                Cloud.MarkDirty();
                PayEarned(); // a bought car can complete Collector
                ui.RefreshSaved();
            };
            Shop.Init();
            Child<Push>("Push").Init(Cloud);
            Cloud.Merged += () =>
            {
                PayEarned(); // the other phone's progress can reach a rank or an achievement
                ui.RefreshSaved();
            };

            Traffic.NearMiss += OnNearMiss;
            coins.Collected += OnCoin;
            Player.Destroyed += OnDestroyedCar;
            Player.Damaged += Buzz;
            Player.Damaged += Sound.Hit;
            Traffic.NearMiss += Sound.NearMiss;
            coins.Collected += Sound.CoinPickup;

            ToMenu();
            var saved = SaveData.Load(SaveData.DefaultPath);
            // The consent choice comes before the tutorial and before any ad loads.
            if (Core.Ads.Configured && saved.adConsent == 0) ui.ShowConsent();
            else
            {
                realAds.SetConsent(saved.adConsent == 1);
                if (!saved.tutorialDone) StartTutorial();
            }
            UpdateCheck.Fetch(OnUpdate);
            // The splash, logo and loading screens (G5) play over a paused game; whatever was started above waits.
            SetFrozen(true);
            ui.PlayIntro();
        }

        // Called when the intro ends: the game underneath goes on, unless it has since been paused or ended a mission.
        public void EndIntro()
        {
            if (State != GameState.Pause && State != GameState.MissionResult) SetFrozen(false);
            PayEarned(); // progress made before ranks and achievements existed is paid at the first start
        }

        // Pays ranks and achievements already reached but not paid yet (Core/Career.cs); saves only when something is paid.
        public void PayEarned()
        {
            var save = SaveData.Load(SaveData.DefaultPath);
            var news = Career.Award(save);
            if (news.Count == 0) return;
            save.Save(SaveData.DefaultPath);
            Cloud.MarkDirty();
            ui.Announce(news);
            ui.RefreshSaved();
        }

        public void OnUpdate(UpdateLevel level, string message)
        {
            if (this == null) return; // the answer can arrive after the game object is gone
            if (level == UpdateLevel.Critical) ToMenu(); // stop a run or tutorial under the blocking screen
            ui.ShowUpdate(level, message);
        }

        T Child<T>(string childName) where T : Component
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            // A Light must be added, every other T is a script; AddComponent covers both.
            return go.AddComponent<T>();
        }

        void Update()
        {
            if (State == GameState.MissionResult)
            {
                if (KeyInput.BackPressed()) ToMenu();
                return;
            }
            if (State == GameState.FreeRoam)
            {
                cityTime += Time.deltaTime;
                if (KeyInput.BackPressed()) Pause();
                return;
            }
            if (KeyInput.BackPressed()) TogglePause();
            if (State != GameState.Run) return;

            float dt = Time.deltaTime;
            float moved = Player.Tick(dt, KeyInput.Steer(), KeyInput.Drift());
            if (TutorialStep > 0) { TickTutorial(dt); return; }
            Stats.DistanceM += moved;
            // Capped so a very long run still passes the server's duration check.
            Stats.DurationS = System.Math.Min(Stats.DurationS + dt, 3600);
            Wanted = WantedLevel.ForDuration(Stats.DurationS);
            Stats.MaxWanted = Mathf.Max(Stats.MaxWanted, Wanted);

            road.Recycle(Player.transform.position.z);
            Traffic.Tick(dt, Wanted, GraphicsPresets.MaxCars(Preset));
            coins.Tick(dt);
        }

        // Steer, then drift, then dodge. No score, coins or wanted level.
        void TickTutorial(float dt)
        {
            road.Recycle(Player.transform.position.z);
            if (TutorialStep == 1)
            {
                if (Mathf.Abs(Player.transform.position.x) > 1.5f) TutorialStep = 2;
            }
            else if (TutorialStep == 2)
            {
                if (KeyInput.Drift() || Player.ButtonDrift) stepTime += dt;
                if (stepTime >= 0.5f) { TutorialStep = 3; stepTime = 0; }
            }
            else
            {
                Traffic.Tick(dt, 1, 2);
                stepTime += dt;
                // A hit repairs the car and restarts the timer, so the tutorial cannot be lost.
                if (Player.Health < PlayerCar.MaxHealth) { Player.Repair(); stepTime = 0; }
                if (stepTime >= 12) FinishTutorial();
            }
        }

        public void SetAdConsent(bool allowed)
        {
            var save = SaveData.Load(SaveData.DefaultPath);
            bool first = save.adConsent == 0;
            save.adConsent = allowed ? 1 : -1;
            save.Save(SaveData.DefaultPath);
            realAds.SetConsent(allowed);
            ui.HideConsent();
            if (first && !save.tutorialDone && State == GameState.Menu) StartTutorial();
        }

        public void FinishTutorial()
        {
            var save = SaveData.Load(SaveData.DefaultPath);
            save.tutorialDone = true;
            save.Save(SaveData.DefaultPath);
            ToMenu();
        }

        public void StartRun() => Begin(0);
        public void StartTutorial() => Begin(1);
        public void Restart() => Begin(TutorialStep > 0 ? 1 : 0);

        void Begin(int tutorialStep)
        {
            StopAllCoroutines();
            SetFrozen(false);
            Stats.Reset();
            Wanted = 1;
            continued = false;
            ContinueLeft = 0;
            ApplySelectedCar();
            road.ResetRoad();
            Traffic.ResetTraffic();
            coins.ResetCoins();
            Cam.Snap();
            TutorialStep = tutorialStep;
            stepTime = 0;
            SetState(GameState.Run);
        }

        // Open-world mode: hides the endless road and shows the district. No score, coins or wanted level yet.
        public void StartFreeRoam() => EnterWorld(null);
        public void StartMission(Mission.Role side) => StartMission(Mission.Create(PrisonBreak.MissionId, side));
        public void StartMission(Mission mission) => EnterWorld(mission);
        public int LastReward { get; private set; }

        // Builds the open-world district once (the boot loading screen does it, so the first visit does not stall).
        public void PrepareWorld()
        {
            if (World != null) return;
            World = Child<OpenWorld>("OpenWorld");
            World.MissionEnded += EndMission;
            World.Counted += Count;
            World.gameObject.SetActive(State == GameState.FreeRoam);
        }

        void EnterWorld(Mission mission)
        {
            StopAllCoroutines();
            SetFrozen(false);
            ShowEndless(false);
            PrepareWorld();
            World.gameObject.SetActive(true);
            World.Begin(mission);
            World.SetCameraView(Settings.cameraView);
            SetState(GameState.FreeRoam);
        }

        // Freezes the world behind the result screen and saves the progress: a win pays coins and is remembered.
        // The mission's first win on either side: what opens the next mission (the result screen says so).
        public bool LastWasFirstWin { get; private set; }

        void EndMission(Mission m)
        {
            LastReward = 0;
            LastWasFirstWin = false;
            if (m.Won)
            {
                var save = SaveData.Load(SaveData.DefaultPath);
                LastWasFirstWin = !save.missionsWon.Exists(w => w.StartsWith(m.Id + "_"));
                LastReward = m.Reward;
                save.coins += LastReward;
                string id = m.Id + "_" + m.Side.ToString().ToLowerInvariant();
                if (!save.missionsWon.Contains(id)) save.missionsWon.Add(id);
                Award(save);
                save.Save(SaveData.DefaultPath);
                Cloud.MarkDirty();
            }
            SetFrozen(true);
            SetState(GameState.MissionResult);
        }

        void ShowEndless(bool on)
        {
            Player.gameObject.SetActive(on);
            road.gameObject.SetActive(on);
            Traffic.gameObject.SetActive(on);
            coins.gameObject.SetActive(on);
        }

        public void ToMenu()
        {
            // Quitting a run from pause keeps no score and no coins.
            StopAllCoroutines();
            SetFrozen(false);
            if (World != null) World.gameObject.SetActive(false);
            ShowEndless(true);
            ApplySelectedCar();
            road.ResetRoad();
            Traffic.ResetTraffic();
            coins.ResetCoins();
            Cam.Snap();
            TutorialStep = 0;
            ContinueLeft = 0;
            SetState(GameState.Menu);
        }

        // The endless run and the open world (free roam or a mission) both pause; Resume goes back to the one paused.
        public GameState PausedFrom { get; private set; } = GameState.Run;

        public void Pause()
        {
            if (State != GameState.Run && State != GameState.FreeRoam) return;
            PausedFrom = State;
            SetFrozen(true);
            SetState(GameState.Pause);
        }

        public void Resume()
        {
            if (State != GameState.Pause) return;
            SetFrozen(false);
            SetState(PausedFrom);
        }

        public void TogglePause()
        {
            if (State == GameState.Run || State == GameState.FreeRoam) Pause();
            else if (State == GameState.Pause) Resume();
        }

        // The pause menu's Restart: a fresh run, or a fresh attempt at the open world or mission that was paused.
        public void RestartFromPause()
        {
            if (State != GameState.Pause) return;
            if (PausedFrom != GameState.FreeRoam) { Restart(); return; }
            SetFrozen(false);
            World.Restart();
            SetState(GameState.FreeRoam);
        }

        public void CyclePreset()
        {
            Preset = (GfxPreset)(((int)Preset + 1) % (int)(GfxPreset.Ultra + 1));
            GraphicsPresets.Save(Preset);
            GraphicsPresets.Apply(Preset);
            PlayerPrefs.Save();
        }

        public static long BestScore => SaveData.Load(SaveData.DefaultPath).bestScore;

        public static int TotalCoins => SaveData.Load(SaveData.DefaultPath).coins;

        // Also repaints and resets the car, so the garage choice shows at once.
        // Your car with its upgrades and paint (G4).
        public void ApplySelectedCar()
        {
            var save = SaveData.Load(SaveData.DefaultPath);
            Player.Apply(save.Driven(CarList.Get(save.selectedCar)));
        }

        void OnNearMiss()
        {
            if (State != GameState.Run) return;
            Stats.NearMisses++;
            ui.ShowNearMiss();
            Buzz();
        }

        // "Sound" is the listener volume; the music sources ignore it and follow "Music" (see Sound).
        public void ApplySettings(SaveData s)
        {
            Settings = s;
            AudioListener.volume = s.soundVolume;
            UI.Style.ReducedMotion = s.reducedMotion;
            Gameplay.NightLook.SetMotionBlur(s.motionBlur);
        }

        void Buzz()
        {
            if (!Settings.haptics) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            Handheld.Vibrate(); // shortcut: fixed-length buzz; use VibrationEffect if it feels too long
#endif
        }

        void OnCoin()
        {
            if (State == GameState.Run) Stats.Coins++;
        }

        void QueueScore(string carId)
        {
            var queue = ScoreQueue.Load(ScoreQueue.DefaultPath);
            queue.Add(new QueuedRun
            {
                duration_s = (int)Math.Ceiling(Stats.DurationS), // up, so the server's distance check can't fail on rounding
                distance_m = (int)Stats.DistanceM,
                near_misses = Stats.NearMisses,
                max_wanted = Stats.MaxWanted,
                car_id = CarList.Get(carId).Id,
                engine_level = SaveData.Load(SaveData.DefaultPath).Level(CarList.Get(carId), Upgrade.Engine),
                played_at = DateTime.UtcNow.ToString("o", System.Globalization.CultureInfo.InvariantCulture),
            });
            queue.Save(ScoreQueue.DefaultPath);
        }

        void OnDestroyedCar()
        {
            if (State != GameState.Run) return;
            // A run that can still be continued is only banked once it really ends.
            bool offer = TutorialStep == 0 && !continued && Ads.RewardedReady;
            if (!offer) Bank();
            SetState(GameState.Busted);
            StartCoroutine(offer ? OfferContinue() : ShowResults());
        }

        void Bank()
        {
            var save = SaveData.Load(SaveData.DefaultPath);
            save.coins += Stats.Coins;
            if (TutorialStep == 0)
            {
                save.bestScore = Math.Max(save.bestScore, Stats.Score);
                Daily.Roll(save, Daily.Today); // before this run's totals, so they count today
                save.runs++;
                save.distanceM += Stats.DistanceM;
                save.nearMisses += Stats.NearMisses;
                Award(save);
            }
            save.Save(SaveData.DefaultPath);
            if (TutorialStep == 0) QueueScore(save.selectedCar);
            Cloud.MarkDirty();
        }

        IEnumerator ShowResults()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            ToResults();
        }

        // shortcut: closing the app during these 5 seconds loses that run's coins and score.
        IEnumerator OfferContinue()
        {
            for (ContinueLeft = 5; ContinueLeft > 0; ContinueLeft -= Time.unscaledDeltaTime) yield return null;
            Bank();
            ToResults();
        }

        // Rewarded ad, then the same run goes on, paused so the player can get ready.
        public void Continue()
        {
            if (State != GameState.Busted || ContinueLeft <= 0) return;
            StopAllCoroutines();
            ContinueLeft = 0;
            continued = true;
            Ads.ShowRewarded(earned =>
            {
                if (this == null || State != GameState.Busted) return;
                if (!earned)
                {
                    Bank();
                    ToResults();
                    return;
                }
                Player.Repair();
                Traffic.ResetTraffic();
                SetState(GameState.Run);
                Pause();
            });
        }

        // Interstitials: here only, at most once every 3 runs.
        void ToResults()
        {
            doubled = false;
            SetState(GameState.Results);
            var save = SaveData.Load(SaveData.DefaultPath);
            save.runsSinceAd++;
            if (!save.adsRemoved && Core.Ads.InterstitialDue(save.runsSinceAd) && Ads.InterstitialReady)
            {
                save.runsSinceAd = 0;
                Ads.ShowInterstitial();
            }
            save.Save(SaveData.DefaultPath);
        }

        public void DoubleCoins()
        {
            if (!CanDouble) return;
            doubled = true;
            int amount = Stats.Coins;
            Ads.ShowRewarded(earned =>
            {
                if (this == null) return;
                if (!earned) { doubled = false; return; }
                var save = SaveData.Load(SaveData.DefaultPath);
                save.coins += amount;
                save.Save(SaveData.DefaultPath);
                Cloud.MarkDirty();
            });
        }

        void SetState(GameState s)
        {
            if (State == GameState.FreeRoam && s != GameState.FreeRoam) SaveCityTime();
            State = s;
            ui.Show(s);
        }

        // City time is kept in memory while you play and saved when you leave the city, pause or the app goes away.
        float cityTime;

        void SaveCityTime()
        {
            if (cityTime <= 0) return;
            float t = cityTime;
            cityTime = 0;
            Record(save => save.cityTimeS += t);
        }

        void Count(OpenWorld.Tally tally) => Record(save =>
        {
            if (tally == OpenWorld.Tally.Arrest) save.arrests++;
            else if (tally == OpenWorld.Tally.Escape) save.escapes++;
            else save.busted++;
        });

        // Adds to the lifetime totals, pays any rank or achievement now reached (Core/Career.cs), saves, and announces it.
        void Record(Action<SaveData> change)
        {
            var save = SaveData.Load(SaveData.DefaultPath);
            Daily.Roll(save, Daily.Today); // a new day starts from the totals before this change, so it counts
            change(save);
            Award(save);
            save.Save(SaveData.DefaultPath);
            Cloud.MarkDirty();
        }

        void Award(SaveData save)
        {
            var news = Career.Award(save);
            if (news.Count > 0) ui.Announce(news);
        }

        static void SetFrozen(bool frozen)
        {
            Time.timeScale = frozen ? 0 : 1;
            AudioListener.pause = frozen;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) Pause();
        }

        void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            SetFrozen(false);
        }
    }
}
