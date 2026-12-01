using System.Collections;
using System.IO;
using NUnit.Framework;
using PolicePursuit.Core;
using UnityEngine;
using UnityEngine.TestTools;

public class FlowTests
{
    string save; // null = no save.json yet
    string queue;

    // The run writes the real save files; put them back afterwards.
    [SetUp]
    public void Save()
    {
        save = File.Exists(SaveData.DefaultPath) ? File.ReadAllText(SaveData.DefaultPath) : null;
        queue = File.Exists(ScoreQueue.DefaultPath) ? File.ReadAllText(ScoreQueue.DefaultPath) : null;
        File.Delete(ScoreQueue.DefaultPath);
    }

    [TearDown]
    public void Restore()
    {
        if (save == null) File.Delete(SaveData.DefaultPath);
        else File.WriteAllText(SaveData.DefaultPath, save);
        if (queue == null) File.Delete(ScoreQueue.DefaultPath);
        else File.WriteAllText(ScoreQueue.DefaultPath, queue);
        PolicePursuit.Gameplay.Pedestrian.CrossChance = 0.5f;
        if (GameManager.Instance.World != null) GameManager.Instance.World.Police.enabled = true; // some tests park it
        GameManager.Instance.ToMenu();
    }

    [UnityTest]
    public IEnumerator MenuRunPauseBustedResultsMenu()
    {
        yield return null;
        var game = GameManager.Instance;
        Assert.IsNotNull(game);
        game.ToMenu(); // a first launch starts in the tutorial
        Assert.AreEqual(GameState.Menu, game.State);

        game.StartRun();
        yield return null;
        yield return null;
        Assert.AreEqual(GameState.Run, game.State);
        Assert.Greater(game.Stats.DurationS, 0);

        game.Pause();
        Assert.AreEqual(GameState.Pause, game.State);
        Assert.AreEqual(0f, Time.timeScale);
        Assert.IsTrue(AudioListener.pause);
        var frozenAt = game.Stats.DurationS;
        yield return null;
        Assert.AreEqual(frozenAt, game.Stats.DurationS);

        game.Resume();
        Assert.AreEqual(1f, Time.timeScale);
        Assert.IsFalse(AudioListener.pause);

        game.Player.TakeDamage(1000);
        Assert.AreEqual(GameState.Busted, game.State);
        Assert.GreaterOrEqual(GameManager.BestScore, game.Stats.Score);
        Assert.AreEqual(1, ScoreQueue.Load(ScoreQueue.DefaultPath).runs.Count);

        yield return new WaitForSecondsRealtime(1.7f);
        Assert.AreEqual(GameState.Results, game.State);

        game.ToMenu();
        Assert.AreEqual(GameState.Menu, game.State);
    }

    [UnityTest]
    public IEnumerator CriticalUpdateStopsTheRun()
    {
        yield return null;
        var game = GameManager.Instance;
        game.StartRun();
        game.OnUpdate(UpdateLevel.Critical, "");
        Assert.AreEqual(GameState.Menu, game.State);
        Assert.IsNotNull(GameObject.Find("Update"));
        game.OnUpdate(UpdateLevel.None, ""); // leave the screen hidden for the other tests
        Assert.IsNull(GameObject.Find("Update"));
    }

    class FakeAds : IAds
    {
        public int Interstitials;
        public bool RewardedReady => true;
        public bool InterstitialReady => true;
        public void ShowRewarded(System.Action<bool> done) => done(true);
        public void ShowInterstitial() => Interstitials++;
    }

    [UnityTest]
    public IEnumerator ContinueOnceThenDoubleCoins()
    {
        yield return null;
        var game = GameManager.Instance;
        var real = game.Ads;
        var fake = new FakeAds();
        game.Ads = fake;
        new SaveData { tutorialDone = true, runsSinceAd = 2 }.Save(SaveData.DefaultPath);
        try
        {
            game.StartRun();
            yield return null;
            game.Stats.Coins = 5;
            game.Player.TakeDamage(1000);
            Assert.AreEqual(0, SaveData.Load(SaveData.DefaultPath).coins); // not banked while it can go on
            yield return null;
            game.Continue();
            Assert.AreEqual(GameState.Pause, game.State);
            Assert.Greater(game.Player.Health, 0);

            game.Resume();
            game.Player.TakeDamage(1000); // second time: no offer, banked at once
            Assert.AreEqual(5, SaveData.Load(SaveData.DefaultPath).coins);
            Assert.AreEqual(1, ScoreQueue.Load(ScoreQueue.DefaultPath).runs.Count);

            yield return new WaitForSecondsRealtime(1.7f);
            Assert.AreEqual(GameState.Results, game.State);
            Assert.AreEqual(1, fake.Interstitials);
            Assert.AreEqual(0, SaveData.Load(SaveData.DefaultPath).runsSinceAd);

            game.DoubleCoins();
            game.DoubleCoins();
            Assert.AreEqual(10, SaveData.Load(SaveData.DefaultPath).coins);
        }
        finally { game.Ads = real; }
    }

    // The phone build drew everything with the error shader; every shape must use the shader we ship.
    [UnityTest]
    public IEnumerator ShapesUseTheShippedShader()
    {
        yield return null;
        Assume.That(!PolicePursuit.Gameplay.Models.Available, "the models bring their own shaders");
        var renderers = GameManager.Instance.GetComponentsInChildren<Renderer>();
        Assert.IsNotEmpty(renderers);
        foreach (var r in renderers)
            Assert.AreEqual("PolicePursuit/Flat", r.sharedMaterial.shader.name, r.name);
    }

    [UnityTest]
    public IEnumerator UsesTheUniversalPipeline()
    {
        yield return null;
        var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
        Assert.IsNotNull(pipeline, "no render pipeline assigned");
        StringAssert.Contains("UniversalRenderPipelineAsset", pipeline.GetType().Name);
    }

    // Wide phones used to cut the Back buttons off.
    [UnityTest]
    public IEnumerator CanvasNeverShrinksBelowTheLayout()
    {
        yield return null;
        var scaler = GameManager.Instance.GetComponentInChildren<UnityEngine.UI.CanvasScaler>();
        Assert.AreEqual(UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand, scaler.screenMatchMode);
    }

    [UnityTest]
    public IEnumerator EngineIsHeardOnlyWhileDriving()
    {
        yield return null;
        var game = GameManager.Instance;
        var engine = System.Array.Find(game.Sound.GetComponents<AudioSource>(), s => s.clip != null && s.clip.name == "engine");
        game.StartRun();
        yield return null;
        yield return null;
        Assert.Greater(engine.volume, 0);
        game.ToMenu();
        yield return null;
        yield return null;
        Assert.AreEqual(0, engine.volume);
    }

    [UnityTest]
    public IEnumerator OpenWorldHasFootstepsAndWantedMusic()
    {
        yield return null;
        var game = GameManager.Instance;
        var before = game.Settings;
        game.ToMenu();
        game.ApplySettings(new SaveData { musicVolume = 1, soundVolume = 1 });
        game.StartFreeRoam();
        var world = game.World;
        var drums = System.Array.Find(game.Sound.GetComponents<AudioSource>(), s => s.clip != null && s.clip.name == "music-drums");
        yield return new WaitForSeconds(1); // settles
        Assert.IsTrue(world.ExitCar(), "room to get out");
        world.ChaseTime = 40; // two stars
        yield return null;
        yield return null;
        Assert.AreEqual(2, world.Wanted);
        Assert.Greater(drums.volume, 0, "the drums join at two stars, on foot too");

        int steps = game.Sound.Steps;
        for (float t = 0; t < 2; t += Time.deltaTime)
        {
            world.Walker.Move = Vector2.up;
            yield return null;
        }
        world.Walker.Move = Vector2.zero;
        Assert.Greater(game.Sound.Steps, steps + 2, "footsteps while walking");
        steps = game.Sound.Steps;
        for (float t = 0; t < 0.5f; t += Time.deltaTime) yield return null;
        Assert.AreEqual(steps, game.Sound.Steps, "silent standing still");
        game.ApplySettings(before);
    }

    [UnityTest]
    public IEnumerator CityAmbienceAndDispatchRadio()
    {
        yield return null;
        var game = GameManager.Instance;
        var ambience = System.Array.Find(game.Sound.GetComponents<AudioSource>(), s => s.clip != null && s.clip.name == "ambience");
        game.ToMenu();
        yield return null;
        Assert.AreEqual(0, ambience.volume, "quiet in the menu");
        int radios = game.Sound.Radios;
        game.StartMission(PolicePursuit.Gameplay.Mission.Role.Police);
        var m = game.World.Mission;
        for (float t = 0; t < 5 && string.IsNullOrEmpty(m.Message); t += Time.deltaTime) yield return null;
        yield return null;
        Assert.Greater(ambience.volume, 0, "the city hums");
        Assert.Greater(game.Sound.Radios, radios, "a radio blip with the dispatch line");
        game.ToMenu();
    }

    // The fuel station and Blackwater Prison stand in two blocks: the prison's gate is open, its walls are solid,
    // and the other buildings are where they were.
    [UnityTest]
    public IEnumerator FuelStationAndPrisonStandInTheDistrict()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        yield return null;
        foreach (var name in new[] { "Canopy", "Fuel pump", "Fuel shop", "Prison wall", "Cell block", "Guard tower", "Floodlight" })
            Assert.IsNotNull(world.transform.Find(name), name);
        var gate = world.transform.TransformPoint(PolicePursuit.Gameplay.OpenWorld.PrisonGateAt);
        Assert.IsFalse(Physics.CheckCapsule(gate + Vector3.up * 0.4f, gate + Vector3.up * 1.6f, 0.35f), "the gate is open");
        var wall = gate + Vector3.forward * 12;
        Assert.IsTrue(Physics.CheckCapsule(wall + Vector3.up * 0.4f, wall + Vector3.up * 1.6f, 0.35f), "the wall beside it is solid");
        var bay = world.transform.TransformPoint(PolicePursuit.Gameplay.OpenWorld.FuelCentre + new Vector3(4, 0, 0));
        Assert.IsFalse(Physics.CheckBox(bay + Vector3.up * 1.2f, new Vector3(1, 1, 2)), "room for a car beside the pumps");
        Assert.IsNotNull(GameObject.Find("MiniMap/Prison"), "the prison is on the mini-map");
        Assert.IsNotNull(GameObject.Find("MiniMap/Fuel station"));
        game.ToMenu();
    }

    // Mission 1's alarm: the prison's lights flash and a klaxon sounds near the prison; free roam is quiet.
    [UnityTest]
    public IEnumerator PrisonAlarmDuringMissionOne()
    {
        yield return null;
        var game = GameManager.Instance;
        var alarm = System.Array.Find(game.Sound.GetComponents<AudioSource>(), s => s.clip != null && s.clip.name == "alarm");
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        yield return null;
        yield return null;
        Assert.IsFalse(world.AlarmOn);
        Assert.AreEqual(0, alarm.volume, "no alarm in free roam");

        game.StartMission(PolicePursuit.Gameplay.Mission.Role.Prisoner); // in the prison yard
        world.Police.Target = null;
        int blinks = world.AlarmBlinks;
        for (float t = 0; t < 1.5f; t += Time.deltaTime) yield return null;
        Assert.IsTrue(world.AlarmOn);
        Assert.GreaterOrEqual(world.AlarmBlinks - blinks, 2, "the lights flash");
        Assert.Greater(alarm.volume, 0.2f, "loud in the yard");

        world.Car.Place(PolicePursuit.Gameplay.PrisonBreak.Garage + Vector3.up * 0.6f, 0); // 110 m away
        yield return null;
        yield return null;
        Assert.Less(alarm.volume, 0.15f, "fainter far away");
        game.ToMenu();
        yield return null;
        Assert.AreEqual(0, alarm.volume);
    }

    // The music and city ambience dip under a dispatch line and come back once it has gone.
    [UnityTest]
    public IEnumerator MusicDucksUnderDispatchLines()
    {
        yield return null;
        var game = GameManager.Instance;
        var before = game.Settings;
        game.ToMenu();
        game.ApplySettings(new SaveData { musicVolume = 1, soundVolume = 1 });
        var bass = System.Array.Find(game.Sound.GetComponents<AudioSource>(), s => s.clip != null && s.clip.name == "music-bass");
        game.StartFreeRoam();
        for (float t = 0; t < 0.5f; t += Time.deltaTime) yield return null;
        Assert.AreEqual(1, game.Sound.Ducking, "no line in free roam");
        float full = bass.volume;
        Assert.Greater(full, 0);

        game.StartMission(PolicePursuit.Gameplay.Mission.Role.Police); // opens with a dispatch line
        var m = game.World.Mission;
        for (float t = 0; t < 1; t += Time.deltaTime) yield return null;
        Assert.AreEqual(PolicePursuit.Gameplay.Sound.Duck, game.Sound.Ducking, 0.01f, "ducked under the line");
        Assert.Less(bass.volume, full * 0.5f);
        for (float t = 0; t < 10 && m.Elapsed < m.MessageUntil + 0.5f; t += Time.deltaTime) yield return null;
        Assert.AreEqual(1, game.Sound.Ducking, 0.01f, "back up once the line has gone");
        game.ToMenu();
        game.ApplySettings(before);
    }

    [UnityTest]
    public IEnumerator MusicFollowsItsOwnSlider()
    {
        yield return null;
        var game = GameManager.Instance;
        var bass = System.Array.Find(game.Sound.GetComponents<AudioSource>(),
            s => s.clip != null && s.clip.name == "music-bass");
        Assert.IsTrue(bass.ignoreListenerVolume);
        var before = game.Settings;
        game.ToMenu();
        game.ApplySettings(new SaveData { musicVolume = 1, soundVolume = 0 });
        yield return null;
        yield return null;
        Assert.Greater(bass.volume, 0);
        game.ApplySettings(new SaveData { musicVolume = 0 });
        yield return null;
        yield return null;
        Assert.AreEqual(0, bass.volume);
        game.ApplySettings(before);
    }

    [UnityTest]
    public IEnumerator TutorialCanBeStartedAndSkipped()
    {
        yield return null;
        var game = GameManager.Instance;
        File.Delete(SaveData.DefaultPath);

        game.StartTutorial();
        yield return null;
        Assert.AreEqual(GameState.Run, game.State);
        Assert.AreEqual(1, game.TutorialStep);
        Assert.AreEqual(0, game.Stats.DurationS);

        game.FinishTutorial();
        Assert.AreEqual(GameState.Menu, game.State);
        Assert.AreEqual(0, game.TutorialStep);
        Assert.IsTrue(SaveData.Load(SaveData.DefaultPath).tutorialDone);
    }

    // Sets the pedal every frame after the UI has written its own (zero) input.
    static IEnumerator Drive(PolicePursuit.Gameplay.VehicleController car, float pedal, float seconds)
    {
        for (float t = 0; t < seconds; t += Time.deltaTime)
        {
            car.Pedal = pedal;
            car.Steer = 0;
            yield return null;
        }
    }

    [UnityTest]
    public IEnumerator OpenWorldCarDrivesBrakesAndReturnsToMenu()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        Assert.AreEqual(GameState.FreeRoam, game.State);
        Assert.IsFalse(game.Player.gameObject.activeSelf);
        var car = game.World.Car;

        yield return new WaitForSeconds(1); // settles on its suspension
        Assert.That(car.transform.position.y, Is.InRange(-0.3f, 1f), "car fell through or floats");
        Assert.Greater(car.transform.up.y, 0.95f);

        var start = car.transform.position;
        yield return Drive(car, 1, 3);
        float top = car.Speed;
        Assert.Greater(top, 8, "accelerates");
        Assert.Greater(car.transform.position.z - start.z, 10, "moves forward");
        Assert.Less(Mathf.Abs(car.transform.position.x - start.x), 2, "drives straight");

        yield return Drive(car, -1, 2);
        Assert.Less(car.Speed, top * 0.5f, "brakes");
        Assert.Greater(car.transform.up.y, 0.9f, "stays on its wheels");

        game.ToMenu();
        Assert.AreEqual(GameState.Menu, game.State);
        Assert.IsTrue(game.Player.gameObject.activeSelf);
        Assert.IsFalse(game.World.gameObject.activeSelf);
        Assert.IsTrue(Camera.main.GetComponent<PolicePursuit.Gameplay.CarCamera>().enabled);
    }

    [UnityTest]
    public IEnumerator OpenWorldPoliceCatchAParkedCar()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        Assert.Greater(world.PoliceDistance, 100, "police start far away");
        Time.timeScale = 4; // physics steps stay the same size, there are just more per frame
        float closest = float.MaxValue;
        for (float t = 0; t < 150 && world.Busts == 0; t += Time.deltaTime) // ends at the bust; slow CI runners need the headroom
        {
            closest = Mathf.Min(closest, world.PoliceDistance);
            yield return null;
        }
        Time.timeScale = 1;
        Assert.Less(closest, PolicePursuit.Gameplay.OpenWorld.BustRange, "police reach the car");
        Assert.AreEqual(1, world.Busts, "a stopped car is busted");
        Assert.Greater(world.PoliceDistance, 100, "both cars start over after a bust");
    }

    [UnityTest]
    public IEnumerator OpenWorldLeaveTheCarWalkAndGetBackIn()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        yield return new WaitForSeconds(1); // settles

        Assert.IsTrue(world.ExitCar(), "room to get out at the crossroads");
        Assert.IsTrue(world.OnFoot);
        Assert.AreEqual(world.Walker.transform, world.Player);
        Assert.Less(Vector3.Distance(world.Walker.transform.position, world.Car.transform.position), 3.5f);
        Assert.IsTrue(world.Car.Handbrake, "the empty car stays parked");

        var start = world.Walker.transform.position;
        for (float t = 0; t < 1.5f; t += Time.deltaTime)
        {
            world.Walker.Move = Vector2.up; // forward, relative to the camera
            world.Walker.Sprint = false;
            yield return null;
        }
        float walked = Vector3.Distance(world.Walker.transform.position, start);
        Assert.That(walked, Is.InRange(3f, 9f), "runs about 4.5 m/s");
        Assert.That(world.Walker.transform.position.y, Is.InRange(-0.1f, 0.3f), "stays on the ground");

        world.Walker.Place(world.Car.transform.position - world.Car.transform.right * 2f, 0);
        yield return null;
        Assert.IsTrue(world.EnterCar());
        Assert.IsFalse(world.OnFoot);
        Assert.AreEqual(world.Car.transform, world.Player);
        Assert.IsFalse(world.Car.Handbrake);
        Assert.IsTrue(world.ExitCar());
        game.ToMenu();
        game.StartFreeRoam();
        Assert.IsFalse(world.OnFoot, "a new visit starts in the car");
    }

    [UnityTest]
    public IEnumerator OpenWorldShootReloadAndGetShotAt()
    {
        yield return null;
        Random.InitState(3); // the hit rolls repeat every run
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        yield return new WaitForSeconds(1);
        Assert.IsTrue(world.ExitCar());
        world.Police.Target = null; // keep the police out of this test

        var post = PolicePursuit.Gameplay.OpenWorld.SuspectPost;
        world.Walker.Place(post - Vector3.forward * 12, 0); // facing the suspect
        world.LookYaw = 10; // aim a little off: assist should still find it
        int magazine = world.Gun.Data.magazine;
        var armed = PolicePursuit.Gameplay.Suspect.State.Armed;
        for (float t = 0; t < 5 && world.Suspect.Now == armed; t += Time.deltaTime)
        {
            world.Shoot();
            yield return null;
        }
        Assert.AreEqual(PolicePursuit.Gameplay.Suspect.State.Surrendered, world.Suspect.Now, "low on health it gives up");
        Assert.Less(world.Gun.Ammo, magazine);

        while (world.Gun.Ammo > 0) { world.Shoot(); yield return null; }
        Assert.IsTrue(world.Gun.Reloading, "an empty gun reloads by itself");
        Assert.IsFalse(world.Shoot());
        yield return new WaitForSeconds(world.Gun.Data.reloadTime + 0.1f);
        Assert.AreEqual(magazine, world.Gun.Ammo);

        world.Suspect.ResetSuspect();
        // 50% hit chance and other systems also draw random numbers: allow a long run of misses.
        for (float t = 0; t < 12 && world.PlayerHealth.Current == world.PlayerHealth.Max; t += Time.deltaTime)
            yield return null;
        Assert.Less(world.PlayerHealth.Current, world.PlayerHealth.Max, "the suspect fires back");

        world.PlayerHealth.TakeDamage(1000);
        Assert.AreEqual(1, world.Downs);
        Assert.IsFalse(world.OnFoot, "incapacitated: back to the start in the car");
        Assert.AreEqual(world.PlayerHealth.Max, world.PlayerHealth.Current);
    }

    [UnityTest]
    public IEnumerator OnFootPlayerIsAnAnimatedCharacter()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        yield return new WaitForSeconds(1);
        var look = world.Walker.Look;
        Assert.IsNotNull(look, "the SWAT character is in the build");
        Assert.AreEqual(PolicePursuit.Gameplay.OpenWorld.PoliceCharacter, look.name, "free roam: you make the arrests");
        foreach (var clip in new[] { "Idle", "Walk", "Run", "Punch_Right", "Punch_Left", "Kick_Right", "Roll", "Death", "Interact", "Idle_Gun_Shoot" })
            Assert.IsTrue(look.Has(clip), clip);
        var parts = look.GetComponentsInChildren<Renderer>(); // a modular character: head, body, legs, hat...
        var bounds = parts[0].bounds;
        foreach (var r in parts) bounds.Encapsulate(r.bounds);
        Assert.AreEqual(PolicePursuit.Gameplay.Walker.Height, bounds.size.y, 0.25f, "scaled to the walker's height");
        Assert.AreEqual(world.Walker.transform.position.y, bounds.min.y, 0.15f, "feet on the ground");

        Assert.IsTrue(world.ExitCar());
        world.Police.Target = null;
        world.Walker.Place(PolicePursuit.Gameplay.OpenWorld.Spawn + Vector3.forward * 20, 0);
        yield return null;
        Assert.AreEqual("Interact", look.Playing, "shuts the car door");
        yield return new WaitForSeconds(PolicePursuit.Gameplay.OpenWorld.ExitGesture + 0.1f);
        Assert.AreEqual("Idle", look.Playing, "standing still");
        foreach (var r in world.Walker.GetComponentsInChildren<Renderer>())
            Assert.IsTrue(r.transform.IsChildOf(look.transform), r.name + ": no capsule, nose or fist box outside the character");

        for (float t = 0; t < 1; t += Time.deltaTime) { world.Walker.Move = Vector2.up; yield return null; }
        Assert.AreEqual("Run", look.Playing, "full stick runs");
        world.Walker.Move = Vector2.zero;
        for (int i = 0; i < 5; i++) yield return null;

        Assert.IsTrue(world.Melee.LightAttack());
        yield return null;
        Assert.AreEqual("Punch_Right", look.Playing);
        while (world.Melee.Busy) yield return null;
        yield return null;
        Assert.IsTrue(world.Melee.HeavyAttack());
        yield return null;
        Assert.AreEqual("Kick_Right", look.Playing);
        while (world.Melee.Busy) yield return null;
        for (float t = 0; t < 1; t += Time.deltaTime) yield return null; // dodge cooldown and stamina
        Assert.IsTrue(world.Melee.Dodge(Vector3.right));
        yield return null;
        Assert.AreEqual("Roll", look.Playing);

        // The escape side is the punk.
        game.StartMission(PolicePursuit.Gameplay.Mission.Role.Prisoner);
        yield return null;
        Assert.AreEqual(PolicePursuit.Gameplay.OpenWorld.RunnerCharacter, world.Walker.Look.name);
        game.ToMenu();
    }

    // Milestone 5 step 2: the suspect is the punk and the prison guard the SWAT character; its clip follows its state.
    [UnityTest]
    public IEnumerator SuspectAndGuardAreAnimatedCharacters()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.Target = null;
        var suspect = world.Suspect;
        yield return new WaitForSeconds(0.5f);
        Assert.IsNotNull(suspect.Look);
        Assert.AreEqual(PolicePursuit.Gameplay.OpenWorld.RunnerCharacter, suspect.Look.name);
        Assert.AreEqual("Idle_Gun", suspect.Look.Playing, "armed, waiting");
        foreach (var r in suspect.GetComponentsInChildren<Renderer>())
            Assert.IsTrue(!r.enabled || !r.gameObject.activeInHierarchy || r.transform.IsChildOf(suspect.Look.transform),
                r.name + ": no capsule shows under the character");

        suspect.Surrender();
        yield return null;
        Assert.AreEqual("Wave", suspect.Look.Playing, "giving up");
        Assert.IsTrue(suspect.Cuff(world.Walker.transform));
        yield return null;
        Assert.AreEqual("Idle", suspect.Look.Playing, "cuffed, standing");
        yield return null;
        Assert.Greater(suspect.Look.WristsBehind, 0.1f, "hands behind the back");
        Assert.Less(suspect.Look.WristGap, 0.3f, "wrists together");
        world.ExitCar();
        world.Walker.Place(suspect.transform.position + Vector3.forward * 6, 0);
        for (int i = 0; i < 5; i++) yield return null;
        Assert.AreEqual("Walk", suspect.Look.Playing, "led away");

        game.StartFreeRoam(); // a fresh suspect
        world.Police.Target = null;
        yield return null;
        world.Suspect.Health.TakeDamage(1000);
        yield return null;
        Assert.AreEqual(PolicePursuit.Gameplay.Suspect.State.Down, world.Suspect.Now);
        Assert.AreEqual("Death", world.Suspect.Look.Playing, "downed: lies down");
        Assert.AreEqual(0, world.Suspect.transform.eulerAngles.z, 0.1f, "the clip lays it down, not a tilted capsule");

        game.StartMission(PolicePursuit.Gameplay.Mission.Role.Prisoner);
        yield return null;
        Assert.AreEqual(PolicePursuit.Gameplay.OpenWorld.PoliceCharacter, world.Suspect.Look.name, "the prison guard");
        game.ToMenu();
    }

    // Milestone 5 step 3: pedestrians are the four CC0 townsfolk in turn, walking, standing at crossings and running
    // when panicked.
    [UnityTest]
    public IEnumerator PedestriansAreAnimatedCharacters()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.Target = null;
        yield return new WaitForSeconds(0.5f);
        var people = world.People.People;
        Assert.Greater(people.Count, 0);
        for (int i = 0; i < people.Count; i++)
        {
            Assert.IsNotNull(people[i].Look, "pedestrian " + i);
            Assert.AreEqual(PolicePursuit.Gameplay.Pedestrians.Characters[i % PolicePursuit.Gameplay.Pedestrians.Characters.Length],
                people[i].Look.name);
            Assert.IsFalse(people[i].GetComponentInChildren<CapsuleCollider>() == null, "still a trigger for cars");
        }
        var walker = people.Find(p => !p.WaitingToCross && !p.Crossing && !p.Panicking);
        Assert.IsNotNull(walker);
        Assert.AreEqual("Walk", walker.Look.Playing);
        walker.Panic();
        yield return null;
        Assert.AreEqual("Run", walker.Look.Playing, "panicked");
        game.ToMenu();
    }

    [UnityTest]
    public IEnumerator OpenWorldMeleeComboBlockAndDodge()
    {
        yield return null;
        Random.InitState(5);
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        yield return new WaitForSeconds(1);
        Assert.IsTrue(world.ExitCar());
        world.Police.Target = null;
        var melee = world.Melee;

        var post = PolicePursuit.Gameplay.OpenWorld.SuspectPost;
        world.Walker.Place(post - Vector3.forward * 1.3f, 0);
        yield return null;
        Assert.IsTrue(melee.LightAttack());
        Assert.IsFalse(melee.LightAttack(), "no new strike while one is under way");
        Assert.IsFalse(world.Shoot(), "no shooting mid-strike");
        for (int i = 1; i < 3; i++)
        {
            while (melee.Busy) yield return null;
            Assert.IsTrue(melee.LightAttack());
        }
        Assert.AreEqual(3, melee.Combo, "three quick lights chain");
        while (melee.Busy) yield return null;
        Assert.Less(world.Suspect.Health.Current, world.Suspect.Health.Max, "strikes land");
        Assert.Less(melee.Stamina, PolicePursuit.Gameplay.MeleeController.MaxStamina);

        melee.SetBlock(true);
        float before = world.PlayerHealth.Current;
        world.PlayerHealth.TakeDamage(10);
        Assert.AreEqual(before - 10 * PolicePursuit.Gameplay.MeleeController.BlockScale, world.PlayerHealth.Current, 0.01f);
        melee.SetBlock(false);

        var at = world.Walker.transform.position;
        Assert.IsTrue(melee.Dodge(-Vector3.forward));
        before = world.PlayerHealth.Current;
        world.PlayerHealth.TakeDamage(10);
        Assert.AreEqual(before, world.PlayerHealth.Current, "untouchable while dodging");
        yield return new WaitForSeconds(0.4f);
        Assert.Greater(Vector3.Distance(at, world.Walker.transform.position), 1.2f, "dodge moves");

        world.Suspect.Health.TakeDamage(1000);
        Assert.IsTrue(world.Suspect.Health.Down);
    }

    [UnityTest]
    public IEnumerator OpenWorldSurrenderCuffEscortAndDeliver()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        var suspect = world.Suspect;
        yield return new WaitForSeconds(1);
        Assert.AreEqual("Stop the armed suspect", world.Objective);
        Assert.IsTrue(world.ExitCar());
        world.Police.Target = null;

        suspect.Health.TakeDamage(70);
        Assert.AreEqual(PolicePursuit.Gameplay.Suspect.State.Surrendered, suspect.Now);
        suspect.Health.TakeDamage(50);
        Assert.AreEqual(30, suspect.Health.Current, 0.01f, "a surrendered suspect cannot be hurt");

        world.Walker.Place(suspect.transform.position - Vector3.forward * 1.5f, 0);
        yield return null;
        Assert.IsTrue(world.CanArrest);
        for (float t = 0; t < 1; t += Time.deltaTime) { world.ArrestHeld = true; yield return null; }
        Assert.Greater(world.ArrestProgress, 0.3f);
        yield return null; // released for a frame
        Assert.AreEqual(0, world.ArrestProgress, "letting go starts the cuffing over");
        for (float t = 0; t < 2.5f && suspect.Now != PolicePursuit.Gameplay.Suspect.State.Cuffed; t += Time.deltaTime)
        {
            world.ArrestHeld = true;
            yield return null;
        }
        Assert.AreEqual(PolicePursuit.Gameplay.Suspect.State.Cuffed, suspect.Now);
        Assert.AreEqual("Bring the suspect to your car", world.Objective);

        world.Walker.Place(world.Walker.transform.position + Vector3.forward * 8, 0);
        float gap = Vector3.Distance(suspect.transform.position, world.Walker.transform.position);
        yield return new WaitForSeconds(1);
        Assert.Less(Vector3.Distance(suspect.transform.position, world.Walker.transform.position), gap - 3, "follows the player");

        world.Walker.Place(world.Car.transform.position - world.Car.transform.right * 2, 0);
        suspect.transform.position = world.Walker.transform.position - Vector3.forward * 1.5f; // skip the long walk
        yield return null;
        Assert.IsTrue(world.EnterCar());
        Assert.AreEqual(PolicePursuit.Gameplay.Suspect.State.InCar, suspect.Now);
        Assert.AreEqual("Drive to the police station", world.Objective);

        int delivered = world.Deliveries; // earlier tests may have delivered some
        world.Car.Place(PolicePursuit.Gameplay.OpenWorld.Station + Vector3.up * 0.6f, 0);
        for (float t = 0; t < 3 && world.Deliveries == delivered; t += Time.deltaTime) yield return null;
        Assert.AreEqual(delivered + 1, world.Deliveries);
        Assert.AreEqual(PolicePursuit.Gameplay.Suspect.State.Armed, suspect.Now, "a new suspect waits at the post");
    }

    [UnityTest]
    public IEnumerator PrisonBreakAsPolice()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        var before = SaveData.Load(SaveData.DefaultPath); // the career may pay for arrests and escapes too
        int coins = GameManager.TotalCoins;
        game.StartMission(PolicePursuit.Gameplay.Mission.Role.Police);
        var world = game.World;
        var m = world.Mission;
        Assert.IsFalse(world.Police.gameObject.activeSelf, "no police chaser when you are the police");
        Assert.IsFalse(world.Suspect.gameObject.activeSelf);
        Assert.AreEqual("Chase the escaped prisoner's car", world.Objective);
        yield return new WaitForSeconds(2); // settles, then pulls away from a standstill
        var fleer = world.Fleer.transform;
        Assert.Greater(Vector3.Distance(fleer.position, PolicePursuit.Gameplay.PrisonBreak.FleeSpawn), 3, "the escapee drives off");

        for (float t = 0; t < 8 && m.Step == 0; t += Time.deltaTime)
        {
            world.Car.Place(fleer.position - fleer.forward * 12 + Vector3.up * 0.3f, fleer.eulerAngles.y); // tailing it
            yield return null;
        }
        Assert.AreEqual(1, m.Step, "staying close makes the escapee bail out");
        Assert.IsTrue(world.Suspect.gameObject.activeSelf);
        Assert.Less(Vector3.Distance(world.Suspect.transform.position, fleer.position), 4);
        Assert.AreEqual("Stop the armed suspect", world.Objective);

        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(world.ExitCar());
        world.Suspect.Health.TakeDamage(70);
        var away = Vector3.ProjectOnPlane(world.Suspect.transform.position - fleer.position, Vector3.up).normalized;
        world.Walker.Place(world.Suspect.transform.position + away * 1.5f, 0); // on the far side from the car
        for (float t = 0; t < 2.5f && world.Suspect.Now != PolicePursuit.Gameplay.Suspect.State.Cuffed; t += Time.deltaTime)
        {
            world.ArrestHeld = true;
            yield return null;
        }
        world.Walker.Place(world.Car.transform.position - world.Car.transform.right * 2, 0);
        world.Suspect.transform.position = world.Walker.transform.position - Vector3.forward * 1.5f;
        yield return null;
        Assert.IsTrue(world.EnterCar());
        world.Car.Place(PolicePursuit.Gameplay.OpenWorld.Station + Vector3.up * 0.6f, 0);
        for (float t = 0; t < 3 && game.State != GameState.MissionResult; t += Time.unscaledDeltaTime) yield return null;

        Assert.AreEqual(GameState.MissionResult, game.State);
        Assert.AreEqual(PolicePursuit.Gameplay.Mission.Outcome.Captured, m.Result);
        Assert.AreEqual(0f, Time.timeScale, "frozen behind the result screen");
        Assert.AreEqual(coins + PolicePursuit.Gameplay.PrisonBreak.Pay + CareerPaid(before), GameManager.TotalCoins);
        Assert.Contains("midnight_prison_break_police", SaveData.Load(SaveData.DefaultPath).missionsWon);
        Assert.IsNotNull(GameObject.Find("Mission result"));
    }

    [UnityTest]
    public IEnumerator PrisonBreakAsPrisonerEscapesAndCanFail()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartMission(PolicePursuit.Gameplay.Mission.Role.Prisoner);
        var world = game.World;
        var m = world.Mission;
        Assert.IsTrue(world.Police.gameObject.activeSelf);
        Assert.IsFalse(world.Fleer.gameObject.activeSelf);
        world.Police.Target = null;
        Assert.Less(Vector3.Distance(world.Car.transform.position, PolicePursuit.Gameplay.PrisonBreak.YardStart), 1, "starts in the prison yard");
        yield return new WaitForSeconds(1);
        yield return Drive(world.Car, 1, 2);
        Assert.Less(world.Car.transform.position.x, PolicePursuit.Gameplay.OpenWorld.PrisonGateAt.x - 1, "drives out through the gate");

        world.Car.Place(PolicePursuit.Gameplay.PrisonBreak.Garage + Vector3.up * 0.6f, 0);
        for (float t = 0; t < 2 && m.Step == 0; t += Time.deltaTime) yield return null;
        Assert.AreEqual(1, m.Step, "the car dies at the garage");
        Assert.IsTrue(world.OnFoot);
        Assert.IsFalse(world.CanEnter, "a broken-down car cannot be used again");
        world.Police.Target = null; // getting out pointed the police at you
        Assert.IsFalse(world.CanArrest, "the prisoner does not arrest the guard");

        world.Walker.Place(PolicePursuit.Gameplay.PrisonBreak.Safehouse, 0);
        for (float t = 0; t < 2 && game.State != GameState.MissionResult; t += Time.unscaledDeltaTime) yield return null;
        Assert.AreEqual(PolicePursuit.Gameplay.Mission.Outcome.Escaped, m.Result);
        Assert.IsTrue(m.Won);

        int coins = GameManager.TotalCoins;
        game.StartMission(PolicePursuit.Gameplay.Mission.Role.Prisoner); // Retry
        Assert.AreEqual(1f, Time.timeScale);
        Assert.AreNotSame(m, world.Mission, "a retry is a fresh attempt");
        Assert.IsFalse(world.CarLocked);
        yield return null;
        world.PlayerHealth.TakeDamage(1000); // on foot not needed: health is checked any time
        yield return null;
        Assert.AreEqual(GameState.MissionResult, game.State);
        Assert.AreEqual(PolicePursuit.Gameplay.Mission.Outcome.Incapacitated, world.Mission.Result);
        Assert.AreEqual(coins, GameManager.TotalCoins, "no reward for a failed attempt");
    }

    [UnityTest]
    public IEnumerator DowntownPursuitAsPolice()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        var before = SaveData.Load(SaveData.DefaultPath); // the career may pay for arrests and escapes too
        int coins = GameManager.TotalCoins;
        game.StartMission(PolicePursuit.Gameplay.Mission.Create(PolicePursuit.Gameplay.DowntownPursuit.MissionId,
            PolicePursuit.Gameplay.Mission.Role.Police));
        var world = game.World;
        var m = world.Mission;
        Assert.IsInstanceOf<PolicePursuit.Gameplay.DowntownPursuit>(m);
        Assert.AreEqual("Respond to the alarm (green)", world.Objective);
        StringAssert.StartsWith("Dispatch: silent alarm", m.Message);
        Assert.IsFalse(world.Police.gameObject.activeSelf);
        Assert.IsTrue(world.Fleer.gameObject.activeSelf && !world.Fleer.enabled, "the getaway car waits at the store");
        yield return new WaitForSeconds(1);
        var fleer = world.FleerCar.transform;
        Assert.Less(Vector3.Distance(fleer.position, PolicePursuit.Gameplay.DowntownPursuit.Store), 2, "still parked");

        world.Car.Place(PolicePursuit.Gameplay.DowntownPursuit.ApproachFrom + Vector3.up * 0.6f, 0);
        for (float t = 0; t < 2 && m.Step == 0; t += Time.deltaTime) yield return null;
        Assert.AreEqual(1, m.Step, "arriving sets the getaway car off");
        Assert.AreEqual(1, m.Checkpoint);
        Assert.AreEqual("Stay on the getaway car", world.Objective);
        yield return new WaitForSeconds(2);
        Assert.Greater(Vector3.Distance(fleer.position, PolicePursuit.Gameplay.DowntownPursuit.Store), 3, "it drives off");

        bool laid = false;
        for (float t = 0; t < 10 && m.Step == 1; t += Time.deltaTime)
        {
            world.Car.Place(fleer.position - fleer.forward * 12 + Vector3.up * 0.3f, fleer.eulerAngles.y); // tailing it
            if (!laid) laid = PolicePursuit.Gameplay.DowntownPursuit.LayStinger(world);
            yield return null;
        }
        Assert.IsTrue(laid, "a stinger goes down early on one of its roads");
        Assert.IsTrue(world.Fleer.Punctured, "it drives over the stinger");
        Assert.AreEqual(2, m.Step, "and limps to a stop");
        Assert.IsFalse(world.Fleer.enabled);
        Assert.AreEqual(PolicePursuit.Gameplay.Suspect.State.Surrendered, world.Suspect.Now);
        Assert.AreEqual("Arrest the suspect", world.Objective);

        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(world.ExitCar());
        world.Walker.Place(world.Suspect.transform.position + Vector3.forward * 1.2f, 0);
        for (float t = 0; t < 2.5f && world.Suspect.Now != PolicePursuit.Gameplay.Suspect.State.Cuffed; t += Time.deltaTime)
        {
            world.ArrestHeld = true;
            yield return null;
        }
        world.Walker.Place(world.Car.transform.position - world.Car.transform.right * 2, 0);
        world.Suspect.transform.position = world.Walker.transform.position - Vector3.forward * 1.5f;
        yield return null;
        Assert.IsTrue(world.EnterCar());
        world.Car.Place(PolicePursuit.Gameplay.OpenWorld.Station + Vector3.up * 0.6f, 0);
        for (float t = 0; t < 3 && game.State != GameState.MissionResult; t += Time.unscaledDeltaTime) yield return null;

        Assert.AreEqual(PolicePursuit.Gameplay.Mission.Outcome.Captured, m.Result);
        Assert.AreEqual(coins + PolicePursuit.Gameplay.DowntownPursuit.Pay + CareerPaid(before), GameManager.TotalCoins);
        Assert.Contains("downtown_pursuit_police", SaveData.Load(SaveData.DefaultPath).missionsWon);
        Assert.IsNull(GameObject.Find("Button From checkpoint"), "no checkpoint retry after a win");
    }

    [UnityTest]
    public IEnumerator DowntownPursuitAsRobberRetriesFromTheCheckpoint()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartMission(PolicePursuit.Gameplay.Mission.Create(PolicePursuit.Gameplay.DowntownPursuit.MissionId,
            PolicePursuit.Gameplay.Mission.Role.Prisoner));
        var world = game.World;
        var m = world.Mission;
        Assert.IsTrue(world.Police.gameObject.activeSelf);
        Assert.IsFalse(world.Fleer.gameObject.activeSelf);
        Assert.Less(Vector3.Distance(world.Car.transform.position, PolicePursuit.Gameplay.DowntownPursuit.Store), 2, "starts at the store");
        Assert.AreEqual("Drop the bag at the yard (green)", world.Objective);
        StringAssert.StartsWith("Crew: the alarm", m.Message);
        world.Police.Target = null;
        yield return new WaitForSeconds(PolicePursuit.Gameplay.Mission.LineFor + 0.5f);
        StringAssert.StartsWith("Crew: police are", m.Message, "the next line follows the first");

        world.Car.Place(PolicePursuit.Gameplay.DowntownPursuit.Yard + Vector3.up * 0.6f, 0);
        for (float t = 0; t < 2 && m.Step == 0; t += Time.deltaTime) yield return null;
        Assert.AreEqual(1, m.Step);
        Assert.AreEqual(1, m.Checkpoint);
        Assert.AreEqual("Lose the police", world.Objective);
        world.ShakeOff();
        yield return null;
        Assert.AreEqual(2, m.Step);
        Assert.AreEqual("Drive to the hideout (green)", world.Objective);

        m.End(PolicePursuit.Gameplay.Mission.Outcome.Busted);
        for (float t = 0; t < 2 && game.State != GameState.MissionResult; t += Time.unscaledDeltaTime) yield return null;
        Assert.AreEqual(GameState.MissionResult, game.State);
        Assert.IsNotNull(GameObject.Find("Button From checkpoint"), "a failed attempt past the yard can go on from there");

        var before = SaveData.Load(SaveData.DefaultPath); // the career may pay for arrests and escapes too
        int coins = GameManager.TotalCoins;
        game.StartMission(m.Again(true));
        var again = world.Mission;
        Assert.AreEqual(1, again.Step, "back at the yard, the bag dropped");
        Assert.AreEqual(m.CheckpointAt, again.Elapsed, 0.01f, "with the clock as it was there");
        Assert.Less(Vector3.Distance(world.Car.transform.position, PolicePursuit.Gameplay.DowntownPursuit.Yard), 2);
        world.Police.Target = null;
        yield return null;
        world.ShakeOff();
        yield return null;
        world.Car.Place(PolicePursuit.Gameplay.DowntownPursuit.Hideout + Vector3.up * 0.6f, 0);
        for (float t = 0; t < 2 && game.State != GameState.MissionResult; t += Time.unscaledDeltaTime) yield return null;
        Assert.AreEqual(PolicePursuit.Gameplay.Mission.Outcome.Escaped, again.Result);
        Assert.AreEqual(coins + PolicePursuit.Gameplay.DowntownPursuit.Pay + CareerPaid(before), GameManager.TotalCoins);
        Assert.Contains("downtown_pursuit_prisoner", SaveData.Load(SaveData.DefaultPath).missionsWon);
    }

    // Mission 3, police: a quiet stakeout sets the dealer off, the helicopter tracks their car, a held roadblock stops
    // it, the dealer comes out armed; arrest and book them. A siren near the meeting point sets them off early.
    [UnityTest]
    public IEnumerator HandoffAsPolice()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        var before = SaveData.Load(SaveData.DefaultPath); // the career may pay for the arrest too
        int coins = GameManager.TotalCoins;
        game.StartMission(PolicePursuit.Gameplay.Mission.Create(PolicePursuit.Gameplay.Handoff.MissionId,
            PolicePursuit.Gameplay.Mission.Role.Police));
        var world = game.World;
        var m = (PolicePursuit.Gameplay.Handoff)world.Mission;
        Assert.AreEqual("Stake out the handoff (green), siren off", world.Objective);
        StringAssert.StartsWith("Dispatch: a handoff by the canal", m.Message);
        Assert.IsFalse(world.Police.gameObject.activeSelf);
        Assert.IsTrue(world.Fleer.gameObject.activeSelf && !world.Fleer.enabled, "the dealer's car waits");

        world.Car.Place(PolicePursuit.Gameplay.Handoff.Stakeout + Vector3.up * 0.6f, 180);
        for (float t = 0; t < 3 && m.Step == 0; t += Time.deltaTime) yield return null;
        Assert.AreEqual(1, m.Step, "stopping quietly at the stakeout sets the dealer off");
        Assert.IsFalse(m.Spooked);
        Assert.AreEqual(1, m.Checkpoint);
        Assert.AreEqual("Stay on the dealer's car", world.Objective);
        Assert.AreSame(world.FleerCar, world.HeliTarget, "the helicopter tracks the dealer");
        yield return null;
        Assert.IsTrue(world.Heli.gameObject.activeSelf, "and flies in");
        yield return new WaitForSeconds(2);
        var fleer = world.FleerCar.transform;
        Assert.Greater(Vector3.Distance(fleer.position, PolicePursuit.Gameplay.Handoff.Meet), 3, "it drives off");

        bool held = false;
        for (float t = 0; t < 12 && m.Step == 1; t += Time.deltaTime)
        {
            world.Car.Place(fleer.position - fleer.forward * 12 + Vector3.up * 0.3f, fleer.eulerAngles.y); // tailing it
            if (!held) held = PolicePursuit.Gameplay.Handoff.HoldBlock(world);
            yield return null;
        }
        Assert.IsTrue(held, "a roadblock goes up early on one of its roads");
        Assert.AreEqual(2, m.Step, "it crashes into the roadblock");
        Assert.IsFalse(world.Fleer.enabled);
        Assert.IsNull(world.HeliTarget, "the helicopter's job is done");
        Assert.AreEqual(PolicePursuit.Gameplay.Suspect.State.Armed, world.Suspect.Now, "the dealer comes out fighting");
        Assert.IsTrue(world.Block.Held, "the roadblock stays while you deal with them");
        Assert.IsFalse(world.Spikes.Active, "a held roadblock lays no spikes for your own car");

        world.Suspect.Surrender(); // the fight itself is covered by Mission 1's tests
        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(world.ExitCar());
        world.Walker.Place(world.Suspect.transform.position + Vector3.forward * 1.2f, 0);
        for (float t = 0; t < 2.5f && world.Suspect.Now != PolicePursuit.Gameplay.Suspect.State.Cuffed; t += Time.deltaTime)
        {
            world.ArrestHeld = true;
            yield return null;
        }
        world.Walker.Place(world.Car.transform.position - world.Car.transform.right * 2, 0);
        world.Suspect.transform.position = world.Walker.transform.position - Vector3.forward * 1.5f;
        yield return null;
        Assert.IsTrue(world.EnterCar());
        world.Car.Place(PolicePursuit.Gameplay.OpenWorld.Station + Vector3.up * 0.6f, 0);
        for (float t = 0; t < 3 && game.State != GameState.MissionResult; t += Time.unscaledDeltaTime) yield return null;
        Assert.AreEqual(PolicePursuit.Gameplay.Mission.Outcome.Captured, m.Result);
        Assert.AreEqual(coins + PolicePursuit.Gameplay.Handoff.Pay + CareerPaid(before), GameManager.TotalCoins);
        Assert.Contains("the_handoff_police", SaveData.Load(SaveData.DefaultPath).missionsWon);

        // The siren gives you away: the dealer bolts before you reach the stakeout.
        game.StartMission(PolicePursuit.Gameplay.Mission.Create(PolicePursuit.Gameplay.Handoff.MissionId,
            PolicePursuit.Gameplay.Mission.Role.Police));
        var loud = (PolicePursuit.Gameplay.Handoff)world.Mission;
        world.Car.Place(PolicePursuit.Gameplay.Handoff.Meet + new Vector3(0, 0.6f, 60), 180); // 60 m off, still moving in
        Assert.IsTrue(world.ToggleSiren());
        for (float t = 0; t < 2 && loud.Step == 0; t += Time.deltaTime) yield return null;
        Assert.AreEqual(1, loud.Step);
        Assert.IsTrue(loud.Spooked);
        // Lines queue behind the briefing, a few seconds each.
        for (float t = 0; t < 3 * PolicePursuit.Gameplay.Mission.LineFor && !loud.Message.Contains("heard your siren"); t += Time.deltaTime) yield return null;
        StringAssert.Contains("heard your siren", loud.Message);
        game.StartFreeRoam();
        Assert.IsNull(world.HeliTarget, "a fresh start clears the helicopter's target");
        game.ToMenu();
    }

    // Mission 3, dealer: stop on the meeting point, the raid starts (checkpoint), lose the police, ditch the car at the
    // canal, then walk to the safehouse with a dog let out after you.
    [UnityTest]
    public IEnumerator HandoffAsDealerRetriesFromTheRaid()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartMission(PolicePursuit.Gameplay.Mission.Create(PolicePursuit.Gameplay.Handoff.MissionId,
            PolicePursuit.Gameplay.Mission.Role.Prisoner));
        var world = game.World;
        var m = (PolicePursuit.Gameplay.Handoff)world.Mission;
        Assert.AreEqual("Stop at the handoff (green)", world.Objective);
        Assert.IsFalse(world.Police.gameObject.activeSelf, "nobody is after you before the raid");

        world.Car.Place(PolicePursuit.Gameplay.Handoff.Meet + Vector3.up * 0.6f, 0);
        yield return new WaitForSeconds(2);
        Assert.AreEqual(0, m.Step, "the deal takes five seconds");
        Assert.Greater(m.HoldTime, 1);
        for (float t = 0; t < 6 && m.Step == 0; t += Time.deltaTime) yield return null;
        Assert.AreEqual(1, m.Step, "then the raid");
        Assert.AreEqual(1, m.Checkpoint);
        Assert.AreEqual("Lose the police", world.Objective);
        Assert.IsTrue(world.Police.gameObject.activeSelf && world.Police.Target == world.Car.transform, "the police are after you");

        m.End(PolicePursuit.Gameplay.Mission.Outcome.Busted);
        for (float t = 0; t < 2 && game.State != GameState.MissionResult; t += Time.unscaledDeltaTime) yield return null;
        Assert.IsNotNull(GameObject.Find("Button From checkpoint"), "a failed raid can go on from there");

        var before = SaveData.Load(SaveData.DefaultPath);
        int coins = GameManager.TotalCoins;
        game.StartMission(m.Again(true));
        var again = (PolicePursuit.Gameplay.Handoff)world.Mission;
        Assert.AreEqual(1, again.Step, "back at the raid");
        Assert.Less(Vector3.Distance(world.Car.transform.position, PolicePursuit.Gameplay.Handoff.Meet), 2);
        Assert.IsTrue(world.Police.gameObject.activeSelf);
        world.Police.Target = null;
        yield return null;
        world.ShakeOff();
        yield return null;
        Assert.AreEqual(2, again.Step);
        Assert.IsFalse(world.Police.gameObject.activeSelf, "they've lost you");
        Assert.AreEqual("Ditch the car at the canal (green)", world.Objective);

        world.Car.Place(PolicePursuit.Gameplay.Handoff.Ditch + Vector3.up * 0.6f, 0);
        for (float t = 0; t < 2 && !again.Ditched; t += Time.deltaTime) yield return null;
        Assert.IsTrue(again.Ditched);
        Assert.IsTrue(world.OnFoot && world.CarLocked, "the car is left behind");
        Assert.AreEqual("Walk to the safehouse (green)", world.Objective);
        for (float t = 0; t < 1 && !world.Dog.gameObject.activeSelf; t += Time.deltaTime) yield return null;
        Assert.IsTrue(world.Dog.gameObject.activeSelf, "a dog is let out after you, no chase needed");

        world.Walker.Place(PolicePursuit.Gameplay.Handoff.Safehouse, 0);
        for (float t = 0; t < 2 && game.State != GameState.MissionResult; t += Time.unscaledDeltaTime) yield return null;
        Assert.AreEqual(PolicePursuit.Gameplay.Mission.Outcome.Escaped, again.Result);
        Assert.AreEqual(coins + PolicePursuit.Gameplay.Handoff.Pay + CareerPaid(before), GameManager.TotalCoins);
        Assert.Contains("the_handoff_prisoner", SaveData.Load(SaveData.DefaultPath).missionsWon);
        game.StartFreeRoam();
        Assert.IsFalse(world.DogFrom.HasValue, "a fresh start clears the mission's dog");
        game.ToMenu();
    }

    [UnityTest]
    public IEnumerator MissionsListLocksMissionTwoUntilMissionOneIsWon()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        var save = SaveData.Load(SaveData.DefaultPath);
        save.missionsWon.Clear();
        save.Save(SaveData.DefaultPath);
        var ui = Object.FindFirstObjectByType<PolicePursuit.UI.GameUI>();
        ui.OpenMissions();
        var buttons = GameObject.Find("Missions").GetComponentsInChildren<UnityEngine.UI.Button>();
        var two = System.Array.Find(buttons, b => b.GetComponentInChildren<TMPro.TMP_Text>().text.StartsWith("2  DOWNTOWN PURSUIT"));
        Assert.IsNotNull(two);
        Assert.IsFalse(two.interactable, "locked before Mission 1 is won");

        save.missionsWon.Add("midnight_prison_break_police");
        save.Save(SaveData.DefaultPath);
        ui.OpenMissions();
        Assert.IsTrue(two.interactable);
        ui.OpenMission(PolicePursuit.Gameplay.DowntownPursuit.MissionId);
        var intro = GameObject.Find("Mission intro").GetComponentsInChildren<TMPro.TMP_Text>();
        Assert.IsTrue(System.Array.Exists(intro, x => x.text == "DOWNTOWN PURSUIT"));
        Assert.IsTrue(System.Array.Exists(intro, x => x.text == "Play as Robber"));
    }

    [UnityTest]
    public IEnumerator OpenWorldTrafficDrivesStopsAndCrashes()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.Target = null;
        var cars = world.Traffic.Cars;
        int active = cars.FindAll(c => c.gameObject.activeSelf).Count;
        Assert.AreEqual(GraphicsPresets.MaxCars(GraphicsPresets.Load()) / 2, active, "every car found a free road");

        var starts = cars.ConvertAll(c => c.transform.position);
        yield return new WaitForSeconds(3);
        float most = 0;
        for (int i = 0; i < cars.Count; i++)
        {
            var p = cars[i].transform.position;
            most = Mathf.Max(most, Vector3.Distance(p, starts[i]));
            // On a road: near a north-south or an east-west road centre line.
            float pitch = PolicePursuit.Gameplay.OpenWorld.Pitch;
            float offX = Mathf.Abs(p.x - Mathf.Round(p.x / pitch) * pitch), offZ = Mathf.Abs(p.z - Mathf.Round(p.z / pitch) * pitch);
            Assert.Less(Mathf.Min(offX, offZ), PolicePursuit.Gameplay.OpenWorld.Road / 2, cars[i].name + " left the road");
        }
        Assert.Greater(most, 10, "traffic moves");

        var civ = cars[0];
        world.Car.Place(civ.transform.position + civ.transform.forward * 7 + Vector3.up * 0.3f, civ.transform.eulerAngles.y);
        yield return new WaitForSeconds(1.5f);
        Assert.Less(civ.Speed, 1, "stops for a car in front");
        Assert.IsFalse(civ.Crashed);

        world.Car.Place(civ.transform.position + civ.transform.forward * 9 + Vector3.up * 0.3f, civ.transform.eulerAngles.y + 180);
        yield return new WaitForFixedUpdate();
        world.Car.Body.linearVelocity = -civ.transform.forward * 15;
        for (float t = 0; t < 2 && !civ.Crashed; t += Time.deltaTime) yield return null;
        Assert.IsTrue(civ.Crashed, "a hard hit knocks it loose");
        Assert.IsFalse(civ.Body.isKinematic);
    }

    [UnityTest]
    public IEnumerator OpenWorldPedestriansWalkPanicAndCannotBeHurt()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.Target = null;
        var people = world.People.People;
        Assert.AreEqual(GraphicsPresets.MaxCars(GraphicsPresets.Load()), people.Count);

        var starts = people.ConvertAll(p => p.transform.position);
        // Anyone who waited at a corner at any point may not have got far.
        var waited = people.ConvertAll(p => p.WaitingToCross);
        for (float t = 0; t < 2; t += Time.deltaTime)
        {
            yield return null;
            for (int i = 0; i < people.Count; i++) waited[i] |= people[i].WaitingToCross;
        }
        float half = PolicePursuit.Gameplay.Pedestrian.WalkHalf;
        for (int i = 0; i < people.Count; i++)
        {
            var p = people[i];
            if (!waited[i]) Assert.Greater(Vector3.Distance(p.transform.position, starts[i]), 1, "walks (unless waiting at a corner)");
            var off = p.transform.position - p.Block;
            float ring = Mathf.Max(Mathf.Abs(off.x), Mathf.Abs(off.z));
            if (!p.Crossing) Assert.AreEqual(half, ring, 0.8f, "stays on the pavement (or is on a crossing)");
        }

        // Shots pass through them and they are never a target (someone on the pavement: on a crossing cars can see them).
        // Someone on the pavement, well away from the police car (people near it panic anyway) and from your car.
        var policeAt = world.Police.transform.position;
        var carAt = world.Car.transform.position;
        var walker = people.Find(p => !p.Crossing && !p.WaitingToCross && !p.Panicking
            && Vector3.Distance(p.transform.position, policeAt) > PolicePursuit.Gameplay.Pedestrians.PoliceNear + 10
            && Vector3.Distance(p.transform.position, carAt) > PolicePursuit.Gameplay.Pedestrians.FastCarNear + 10);
        Assert.IsNotNull(walker, "someone suitable to watch");
        var off0 = walker.transform.position - walker.Block;
        var outward = Mathf.Abs(off0.x) > Mathf.Abs(off0.z) ? new Vector3(Mathf.Sign(off0.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(off0.z));
        var from = walker.transform.position + outward * 3 + Vector3.up * 1.2f; // from the road side
        var to = walker.transform.position + Vector3.up * 1.2f;
        Assert.IsFalse(Physics.Raycast(from, (to - from).normalized, out var hit, 3.2f) && hit.collider.GetComponentInParent<PolicePursuit.Gameplay.Pedestrian>() != null);
        Assert.IsNull(walker.GetComponentInParent<PolicePursuit.Gameplay.IDamageable>());

        Assert.IsTrue(world.ExitCar());
        world.Police.Target = null; // getting out points the police (and their dog) at you
        world.Walker.Place(walker.transform.position + outward * 3, 0);
        Assert.IsFalse(walker.Panicking);
        for (int i = 0; i < 3; i++) { world.Shoot(); yield return new WaitForSeconds(0.35f); }
        Assert.IsTrue(walker.Panicking, "gunfire nearby sends people running");
        Assert.Greater(walker.Speed, PolicePursuit.Gameplay.Pedestrian.WalkSpeed);

        var other = people.Find(p => p != walker && !p.Crossing && !p.WaitingToCross); // on the pavement, by a wall
        world.Car.Place(other.transform.position + Vector3.up * 0.6f, 0); // a car right on the pavement
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.IsTrue(other.Diving, "dives clear of a car");
    }

    [UnityTest]
    public IEnumerator OpenWorldTrafficWaitsForGreen()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.Target = null;
        Assert.AreEqual(80, world.Lights.LampCount, "one lamp per road into each crossroads");

        Time.timeScale = 4;
        PolicePursuit.Gameplay.CivilCar waiter = null;
        for (float t = 0; t < 60 && waiter == null; t += Time.deltaTime)
        {
            foreach (var c in world.Traffic.Cars)
                if (c.gameObject.activeSelf && !c.Crashed && c.WaitingAtLight && c.Speed == 0) { waiter = c; break; }
            yield return null;
        }
        Assert.IsNotNull(waiter, "some car stopped at a light");
        var light = PolicePursuit.Gameplay.TrafficLights.For(waiter.Heading, waiter.Coming, Time.time);
        Assert.AreNotEqual(PolicePursuit.Gameplay.TrafficLights.Light.Green, light, "it stopped for amber or red");
        float toCentre = Vector3.Distance(waiter.transform.position, PolicePursuit.Gameplay.PoliceChase.Centre(waiter.Heading));
        Assert.Greater(toCentre, PolicePursuit.Gameplay.CivilCar.NodeClear - 1.5f, "it waits behind the line");

        var heading = waiter.Heading;
        bool moved = false;
        for (float t = 0; t < PolicePursuit.Gameplay.TrafficLights.Cycle + 2 && !moved; t += Time.deltaTime)
        {
            moved = waiter.Speed > 2 || waiter.Heading != heading;
            yield return null;
        }
        Time.timeScale = 1;
        Assert.IsTrue(moved, "and goes on green");
    }

    [UnityTest]
    public IEnumerator OpenWorldPedestriansCrossOnRed()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.Target = null;
        PolicePursuit.Gameplay.Pedestrian.CrossChance = 1;
        Time.timeScale = 4;
        PolicePursuit.Gameplay.Pedestrian crossed = null;
        bool seenVisible = false;
        var before = world.People.People.ConvertAll(p => p.Crossings); // people carry over from earlier tests
        for (float t = 0; t < 120 && crossed == null; t += Time.deltaTime)
        {
            for (int i = 0; i < world.People.People.Count; i++)
            {
                var p = world.People.People[i];
                if (p.Crossing && p.gameObject.layer == 0) seenVisible = true;
                if (p.Crossings > before[i]) { crossed = p; break; }
            }
            yield return null;
        }
        Time.timeScale = 1;
        Assert.IsNotNull(crossed, "someone crossed");
        Assert.IsTrue(seenVisible, "cars can see people while they cross");
        Assert.AreEqual(PolicePursuit.Gameplay.TrafficLights.Light.Red, crossed.LightAtStart, "only on red for the road crossed");
        Assert.GreaterOrEqual(crossed.RedLeftAtStart, PolicePursuit.Gameplay.Pedestrian.CrossTime + 1, "with time to get over");
        Assert.AreEqual(2, crossed.gameObject.layer, "back on the pavement, out of the way of shots again");
        var off = crossed.transform.position - crossed.Block;
        Assert.AreEqual(PolicePursuit.Gameplay.Pedestrian.WalkHalf, Mathf.Max(Mathf.Abs(off.x), Mathf.Abs(off.z)), 0.8f, "on the next block's pavement");
    }

    // Walking anticlockwise round the district's outer corner, where there is no road to cross: they used to be put
    // back on the corner every frame and stood there for good.
    [UnityTest]
    public IEnumerator PedestrianWalksBackwardsPastAnOuterCorner()
    {
        yield return null;
        float chance = PolicePursuit.Gameplay.Pedestrian.CrossChance;
        var parent = new GameObject("Corner test");
        try
        {
            PolicePursuit.Gameplay.Pedestrian.CrossChance = 1; // tries to cross at every corner it reaches
            var block = new Vector3(-1.5f * PolicePursuit.Gameplay.OpenWorld.Pitch, 0, -1.5f * PolicePursuit.Gameplay.OpenWorld.Pitch); // south-west
            var p = PolicePursuit.Gameplay.Pedestrian.Create(parent.transform, block, 1, -1, Color.white); // 1 m before its outer corner
            var corner = PolicePursuit.Gameplay.Pedestrian.Loop(block, PolicePursuit.Gameplay.Pedestrian.WalkHalf, 0);
            for (float t = 0; t < 4; t += Time.deltaTime) yield return null;
            Assert.IsFalse(p.WaitingToCross || p.Crossing, "no road to cross out there");
            Assert.Greater(Vector3.Distance(p.transform.position, corner), 2, "walks on round the corner");
        }
        finally
        {
            PolicePursuit.Gameplay.Pedestrian.CrossChance = chance;
            Object.Destroy(parent);
        }
    }

    [UnityTest]
    public IEnumerator OpenWorldHornHurriesPeopleNearby()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.Target = null;
        var people = world.People.People;
        var near = people[0];
        world.Car.Place(near.transform.position + (near.Block - near.transform.position).normalized * -6 + Vector3.up * 0.6f, 0);
        yield return new WaitForFixedUpdate();
        PolicePursuit.Gameplay.Pedestrian far = null;
        foreach (var p in people)
            if (Vector3.Distance(p.transform.position, world.Car.transform.position) > 40) { far = p; break; }

        Assert.IsTrue(world.Honk());
        Assert.IsFalse(world.Honk(), "a short gap between honks");
        Assert.IsTrue(near.Hurried);
        if (!near.Panicking) Assert.AreEqual(PolicePursuit.Gameplay.Pedestrian.HurrySpeed, near.Speed);
        Assert.IsNotNull(far);
        Assert.IsFalse(far.Hurried, "out of earshot");

        yield return new WaitForSeconds(PolicePursuit.Gameplay.OpenWorld.HornEvery + 0.1f);
        world.Car.Place(world.Car.transform.position, 0);
        Assert.IsTrue(world.ExitCar());
        Assert.IsFalse(world.Honk(), "no horn on foot");
    }

    [UnityTest]
    public IEnumerator OpenWorldTrafficPullsOverForThePolice()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.Target = null;
        var police = world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        var civ = world.Traffic.Cars[1];
        civ.Place(new Vector2Int(4, 0), new Vector2Int(4, 1)); // northbound up the east edge, a long straight
        float laneX = PolicePursuit.Gameplay.CivilCar.LaneStart(new Vector2Int(4, 0), new Vector2Int(4, 1)).x;
        police.Place(civ.transform.position - civ.transform.forward * 12 + Vector3.up * 0.6f, 0);

        yield return new WaitForSeconds(0.5f);
        Assert.IsFalse(civ.PullingOver, "a parked police car has no siren going");
        for (float t = 0; t < 2; t += Time.deltaTime)
        {
            // keep the police car rolling just behind it
            police.Place(civ.transform.position - civ.transform.forward * 10 + Vector3.up * 0.6f, 0);
            police.Body.linearVelocity = Vector3.forward * 6;
            yield return null;
        }
        Assert.IsTrue(civ.PullingOver);
        Assert.LessOrEqual(civ.Speed, PolicePursuit.Gameplay.CivilCar.PullOverSpeed + 0.01f, "slows right down");
        Assert.Greater(civ.transform.position.x - laneX, 0.6f, "eases towards the kerb on its right");

        police.Place(PolicePursuit.Gameplay.OpenWorld.PoliceSpawn, 0);
        yield return new WaitForSeconds(1); // past CivilTraffic.SirenGrace
        Assert.IsFalse(civ.PullingOver, "carries on once the police have gone");
    }

    [UnityTest]
    public IEnumerator PoliceSideHasASirenThatClearsTraffic()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        Assert.IsFalse(game.World.ToggleSiren(), "no siren outside the police side");

        game.StartMission(PolicePursuit.Gameplay.Mission.Role.Police);
        var world = game.World;
        Assert.IsTrue(world.Car.HasLightBar);
        Assert.IsFalse(world.SirenOn, "starts off");
        yield return null;
        Assert.IsFalse(world.Car.LightsShowing);
        Assert.IsTrue(world.ToggleSiren());
        yield return null;
        Assert.IsTrue(world.Car.LightsShowing, "lights flash");

        var civ = world.Traffic.Cars[1];
        civ.Place(new Vector2Int(4, 0), new Vector2Int(4, 1));
        for (float t = 0; t < 2; t += Time.deltaTime)
        {
            world.Car.Place(civ.transform.position - civ.transform.forward * 10 + Vector3.up * 0.6f, 0);
            world.Car.Body.linearVelocity = Vector3.forward * 6;
            yield return null;
        }
        Assert.IsTrue(civ.PullingOver, "traffic makes way for your siren");

        // A moment's stop (braking, a bump) does not wave them back out.
        for (float t = 0; t < 0.15f; t += Time.deltaTime)
        {
            world.Car.Place(civ.transform.position - civ.transform.forward * 10 + Vector3.up * 0.6f, 0);
            yield return null;
        }
        Assert.IsTrue(civ.PullingOver, "still pulled over after a moment's stop");

        world.ToggleSiren();
        for (float t = 0; t < 1; t += Time.deltaTime) // the grace runs out first
        {
            world.Car.Place(civ.transform.position - civ.transform.forward * 10 + Vector3.up * 0.6f, 0);
            world.Car.Body.linearVelocity = Vector3.forward * 6;
            yield return null;
        }
        Assert.IsFalse(civ.PullingOver, "siren off: no reason to pull over");
        Assert.IsFalse(world.Car.LightsShowing);
    }

    [UnityTest]
    public IEnumerator SirenHoldsPedestriansAtTheKerb()
    {
        yield return null;
        var game = GameManager.Instance;
        game.StartMission(PolicePursuit.Gameplay.Mission.Role.Police);
        var world = game.World;
        PolicePursuit.Gameplay.Pedestrian.CrossChance = 1;
        Time.timeScale = 4;
        world.ToggleSiren(); // only heard once the car moves
        PolicePursuit.Gameplay.Pedestrian waiting = null;
        Vector3 road = default;
        for (float t = 0; t < 60 && waiting == null; t += Time.deltaTime)
        {
            var p = world.People.People.Find(x => x.WaitingToCross);
            if (p != null)
            {
                var off = p.transform.position - p.Block;
                road = Mathf.Abs(off.x) > Mathf.Abs(off.z) ? new Vector3(Mathf.Sign(off.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(off.z));
                // Siren beside them until the hold (set 4 times a second) is in place; one long frame
                // can let them step out first, so then try someone else.
                for (float h = 0; h < 2 && !p.HoldForSiren; h += Time.deltaTime)
                {
                    world.Car.Place(p.transform.position + road * 8 + Vector3.up * 0.6f, 0);
                    world.Car.Body.linearVelocity = Vector3.forward * 6;
                    yield return null;
                }
                if (p.HoldForSiren && p.WaitingToCross && !p.Crossing) waiting = p;
            }
            yield return null;
        }
        Assert.IsNotNull(waiting, "someone waits at a corner, held by the siren");

        bool started = false;
        // A whole light cycle with your siren going just beside them: they never step out.
        for (float t = 0; t < PolicePursuit.Gameplay.TrafficLights.Cycle + 1; t += Time.deltaTime)
        {
            world.Car.Place(waiting.transform.position + road * 8 + Vector3.up * 0.6f, 0);
            world.Car.Body.linearVelocity = Vector3.forward * 6;
            started |= waiting.Crossing;
            yield return null;
        }
        Assert.IsTrue(waiting.HoldForSiren);
        Assert.IsFalse(started, "no crossing while a siren is close");
        Assert.IsTrue(waiting.WaitingToCross, "still waiting, not wandered off");

        // The siren car stops dead for a moment (a bump, braking at the junction): still held.
        for (float t = 0; t < 0.2f; t += Time.deltaTime)
        {
            world.Car.Place(waiting.transform.position + road * 8 + Vector3.up * 0.6f, 0);
            yield return null;
        }
        Assert.IsTrue(waiting.HoldForSiren, "a moment's stop does not release them");
        Assert.IsFalse(waiting.Crossing);

        world.ToggleSiren();
        for (float t = 0; t < 1; t += Time.deltaTime) yield return null;
        Time.timeScale = 1;
        Assert.IsFalse(waiting.HoldForSiren, "siren off: free to cross on the next red");
    }

    [UnityTest]
    public IEnumerator SirenSpooksTheEscapee()
    {
        yield return null;
        var game = GameManager.Instance;
        game.StartMission(PolicePursuit.Gameplay.Mission.Role.Police);
        var world = game.World;
        var flee = world.Fleer.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        float top = PolicePursuit.Gameplay.VehicleController.TopSpeed;
        yield return null;
        Assert.AreEqual(top * PolicePursuit.Gameplay.FleeDriver.Calm, flee.SpeedLimit, 0.01f);

        world.ToggleSiren(); // the escapee starts 30 m ahead: in earshot
        yield return null;
        yield return new WaitForFixedUpdate(); // the speed cap follows in the driver's physics step
        Assert.IsTrue(world.Fleer.Scared);
        Assert.AreEqual(top * PolicePursuit.Gameplay.FleeDriver.Spooked, flee.SpeedLimit, 0.01f, "drives harder");
        Assert.Less(flee.SpeedLimit, world.Car.SpeedLimit, "still slower than you");

        world.Car.Place(PolicePursuit.Gameplay.OpenWorld.PoliceSpawn, 0); // the far corner, well over 40 m away
        yield return null;
        yield return null;
        Assert.IsFalse(world.Fleer.Scared, "out of earshot");
        world.Car.Place(PolicePursuit.Gameplay.OpenWorld.Spawn, 0);
        yield return null;
        world.ToggleSiren();
        yield return null;
        yield return new WaitForFixedUpdate();
        Assert.AreEqual(top * PolicePursuit.Gameplay.FleeDriver.Calm, flee.SpeedLimit, 0.01f, "siren off: calms down");
    }

    [UnityTest]
    public IEnumerator AiCarsSwerveAndBrakeForPeopleOnACrossing()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.Target = null;
        var car = world.Car; // any car can be driven by the shared AI steering
        car.Place(new Vector3(0, 0.6f, -30), 0);
        yield return new WaitForFixedUpdate();
        car.Body.linearVelocity = Vector3.forward * 10;
        float stuck = 0, reverse = 0;
        var goal = new Vector3(0, 0, 40); // dead ahead: with nothing in the way, no steering at all

        PolicePursuit.Gameplay.PoliceChase.Steer(car, goal, false, 0.02f, ref stuck, ref reverse);
        Assert.AreEqual(0, car.Steer, 0.05f);
        Assert.AreEqual(1, car.Pedal);

        var person = PolicePursuit.Gameplay.Pedestrian.Create(world.transform, Vector3.zero, 0, 1, Color.white);
        person.enabled = false; // stands still where it is put
        person.transform.position = new Vector3(0.6f, 0, -20); // just right of the car's path
        person.gameObject.layer = 0; // as while crossing
        Physics.SyncTransforms();
        PolicePursuit.Gameplay.PoliceChase.Steer(car, goal, false, 0.02f, ref stuck, ref reverse);
        Object.Destroy(person.gameObject);
        Assert.Less(car.Steer, -0.5f, "swerves away, to the left");
        Assert.AreEqual(-1, car.Pedal, "and brakes hard");
    }

    [UnityTest]
    public IEnumerator CivilCarsStopForPeopleOnACrossing()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.Target = null;
        var civ = world.Traffic.Cars[2];
        civ.Place(new Vector2Int(4, 0), new Vector2Int(4, 1)); // northbound up the east edge
        yield return new WaitForSeconds(0.5f);

        var person = PolicePursuit.Gameplay.Pedestrian.Create(world.transform, Vector3.zero, 0, 1, Color.white);
        person.enabled = false; // stands where it is put
        person.transform.position = civ.transform.position + civ.transform.forward * 9;
        person.gameObject.layer = 0; // as while crossing
        Physics.SyncTransforms();
        // Longer than the 4 s after which a car stuck behind another car creeps on.
        for (float t = 0; t < 6; t += Time.deltaTime) yield return null;
        float gap = Vector3.Distance(civ.transform.position, person.transform.position);
        Assert.Less(civ.Speed, 0.5f, "stopped");
        Assert.Greater(gap, 3, "short of the person, and never creeps into them");
        Assert.IsFalse(person.Diving, "never reached them");

        Object.Destroy(person.gameObject);
        for (float t = 0; t < 2; t += Time.deltaTime) yield return null;
        Assert.Greater(civ.Speed, 1, "drives on once they have crossed");
    }

    [UnityTest]
    public IEnumerator RoadblockLeavesAGapAndClears()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        var block = world.Block;
        Assert.IsFalse(block.Active);

        block.Tick(world.Car, false, PolicePursuit.Gameplay.RoadBlock.FirstAfter + 1);
        Assert.IsFalse(block.Active, "not chased: none, however long you drive");

        // The police chase the car from the far corner for the rest of this test, which keeps the roadblock up.
        block.Spawn(new Vector2Int(2, 3), new Vector2Int(2, 4)); // north of the centre: x = 0, z 54..108
        yield return new WaitForFixedUpdate();
        yield return null;
        Assert.IsTrue(block.Active);
        Assert.IsTrue(block[0].LightsShowing, "lights flashing");
        for (int i = 0; i < 2; i++)
        {
            var p = block[i].transform.position;
            Assert.Less(Mathf.Abs(p.x), PolicePursuit.Gameplay.OpenWorld.Road / 2, "on the road");
            Assert.That(p.z, Is.InRange(70f, 92f), "between the two crossroads");
        }
        Physics.SyncTransforms();
        Assert.IsTrue(Physics.CheckBox(new Vector3(-4.5f, 0.8f, 81), new Vector3(0.85f, 0.4f, 1.5f)), "the left lane is blocked");
        Assert.IsFalse(Physics.CheckBox(new Vector3(5.5f, 0.8f, 81), new Vector3(0.85f, 0.4f, 2f)), "a car-wide gap on the right");

        block.Tick(world.Car, true, PolicePursuit.Gameplay.RoadBlock.Lasts + 1);
        Assert.IsFalse(block.Active, "packs up after a while");

        world.Restart();
        world.Car.Place(new Vector3(0, 0.6f, -30), 0);
        yield return new WaitForFixedUpdate();
        world.Car.Body.linearVelocity = Vector3.forward * 12;
        block.Tick(world.Car, true, PolicePursuit.Gameplay.RoadBlock.FirstAfter + 1);
        Assert.IsTrue(block.Active, "set up ahead while you are chased at speed");
        Assert.AreEqual(new Vector2Int(2, 2), block.From);
        block.Tick(world.Car, false, 0.02f);
        Assert.IsFalse(block.Active, "gone when the chase is off");
    }

    [UnityTest]
    public IEnumerator RoadblockCarsChaseOnceYouAreThrough()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        var block = world.Block;
        block.Spawn(new Vector2Int(2, 3), new Vector2Int(2, 4)); // x = 0, cars around z = 81
        yield return new WaitForFixedUpdate();
        Assert.IsFalse(block.Chasing, "waits while you are still on the way");

        world.Car.Place(new Vector3(0, 0.6f, 95), 0); // just through, heading on north
        yield return new WaitForFixedUpdate();
        block.Tick(world.Car, true, 0.02f);
        Assert.IsTrue(block.Chasing, "joins the chase once you are past");
        Assert.LessOrEqual(world.PoliceDistance, block.ChaserDistance(world.Car.transform.position) + 0.01f, "they count for being busted");

        var start = new[] { block[0].transform.position, block[1].transform.position };
        float closest = block.ChaserDistance(world.Car.transform.position);
        yield return new WaitForSeconds(1.5f); // short of the 2 s it takes to be busted
        Assert.IsTrue(block.Active);
        Assert.Greater(Vector3.Distance(block[0].transform.position, start[0]) + Vector3.Distance(block[1].transform.position, start[1]), 3, "they drive off after you");
        Assert.Less(block.ChaserDistance(world.Car.transform.position), closest, "and close in");

        block.Tick(world.Car, true, PolicePursuit.Gameplay.RoadBlock.Lasts + 1);
        Assert.IsTrue(block.Active, "a chasing roadblock does not pack up on a timer");
        block.Tick(world.Car, false, 0.02f);
        Assert.IsFalse(block.Active);
        Assert.IsFalse(block.Chasing, "off when the chase is off");
    }

    [UnityTest]
    public IEnumerator TrafficPullsOverForRoadblockCarsOnTheMove()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.Target = world.Car.transform;
        var block = world.Block;
        block.Spawn(new Vector2Int(2, 3), new Vector2Int(2, 4));
        var rb = block[0];
        var civ = world.Traffic.Cars[1];
        civ.Place(new Vector2Int(4, 0), new Vector2Int(4, 1)); // away from the main chaser and the player
        rb.Place(civ.transform.position - civ.transform.forward * 12 + Vector3.up * 0.6f, 0);
        yield return new WaitForSeconds(0.5f);
        Assert.IsFalse(civ.PullingOver, "a parked roadblock car is silent");

        for (float t = 0; t < 1.5f; t += Time.deltaTime)
        {
            rb.Place(civ.transform.position - civ.transform.forward * 10 + Vector3.up * 0.6f, 0);
            rb.Body.linearVelocity = Vector3.forward * 6;
            yield return null;
        }
        Assert.IsTrue(civ.PullingOver, "makes way for a roadblock car on the move");
    }

    [UnityTest]
    public IEnumerator HelicopterSearchlightAtWantedFour()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        var heli = world.Heli;
        yield return null;
        Assert.AreEqual(1, world.Wanted, "a chase starts at one star");
        Assert.IsFalse(heli.gameObject.activeSelf);

        world.ChaseTime = 95; // 90 s in: four stars
        yield return null;
        Assert.AreEqual(4, world.Wanted);
        Assert.IsTrue(heli.gameObject.activeSelf, "the helicopter joins");
        Assert.IsFalse(heli.Overhead, "it has to fly in first");

        Time.timeScale = 4;
        for (float t = 0; t < 20 && !heli.Overhead; t += Time.deltaTime) yield return null;
        Time.timeScale = 1;
        Assert.IsTrue(heli.Overhead);
        Assert.IsTrue(heli.Beam.enabled, "searchlight on");
        Assert.IsTrue(heli.InBeam(world.Player.position), "it has found the parked car");
        Assert.Greater(heli.transform.position.y, 25, "high up");

        world.Car.Place(world.Car.transform.position + Vector3.forward * 60, 0); // a fast getaway
        yield return null;
        Assert.IsFalse(heli.InBeam(world.Player.position), "a fast car leaves the beam behind");
        for (float t = 0; t < 6 && !heli.InBeam(world.Player.position); t += Time.deltaTime) yield return null;
        Assert.IsTrue(heli.InBeam(world.Player.position), "and it catches up with a car that stops");

        world.ChaseTime = 10;
        yield return null;
        Assert.AreEqual(1, world.Wanted);
        Assert.IsFalse(heli.gameObject.activeSelf, "below four stars it goes");
    }

    [UnityTest]
    public IEnumerator LosingThePoliceDropsTheWantedLevel()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        var police = world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        world.Car.Place(new Vector3(108, 0.6f, 108), 0); // the far corner from the police
        world.ChaseTime = 70; // three stars
        yield return new WaitForFixedUpdate();
        yield return null; // the police check their sight line once: buildings in the way
        Assert.IsFalse(world.Police.InSight);
        world.Police.enabled = false; // and then sit still where they are
        police.Pedal = police.Steer = 0;
        police.Place(PolicePursuit.Gameplay.OpenWorld.PoliceSpawn, 0);
        Assert.AreEqual(3, world.Wanted);

        Time.timeScale = 4;
        for (float t = 0; t < PolicePursuit.Gameplay.OpenWorld.LoseAfter + 2 && world.Wanted > 1; t += Time.deltaTime) yield return null;
        Time.timeScale = 1;
        world.Police.enabled = true;
        Assert.AreEqual(1, world.Wanted, "out of sight and far away long enough: lost them");
    }

    [UnityTest]
    public IEnumerator SearchlightLeadsAMovingCar()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        var heli = world.Heli;
        world.Police.Target = world.Car.transform; // still a chase...
        world.Police.enabled = false; // ...but the police car stays parked in its corner, so no bust
        var police = world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        police.Pedal = police.Steer = 0;
        world.ChaseTime = 95;
        world.Car.Place(new Vector3(0, 0.6f, -100), 0); // a long straight north ahead
        Time.timeScale = 4;
        for (float t = 0; t < 20 && !heli.Overhead; t += Time.deltaTime) yield return null;
        Time.timeScale = 1;
        Assert.IsTrue(heli.Overhead);
        for (float t = 0; t < 3; t += Time.deltaTime)
        {
            world.Car.Body.linearVelocity = Vector3.forward * 10;
            yield return null;
        }
        Assert.Greater(heli.Watching.z, world.Car.transform.position.z + 3, "the beam is on the road ahead of you");
        Assert.Less(heli.Watching.z - world.Car.transform.position.z, PolicePursuit.Gameplay.Helicopter.MaxLead + 1, "close ahead, not far off");
        world.Police.enabled = true;
    }

    [UnityTest]
    public IEnumerator HelicopterLosesYouInTheTunnel()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        var heli = world.Heli;
        world.Police.enabled = false; // parked in its corner: still a chase, no bust
        var police = world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        police.Pedal = police.Steer = 0;
        var entrance = PolicePursuit.Gameplay.PoliceChase.Centre(PolicePursuit.Gameplay.OpenWorld.TunnelFrom);
        world.Car.Place(entrance + Vector3.up * 0.6f, 0); // just outside the tunnel mouth
        world.ChaseTime = 95;
        Time.timeScale = 4;
        for (float t = 0; t < 20 && !heli.InBeam(world.Player.position); t += Time.deltaTime) yield return null;
        Time.timeScale = 1;
        Assert.IsTrue(heli.InBeam(world.Player.position), "found you outside");

        var inside = (entrance + PolicePursuit.Gameplay.PoliceChase.Centre(PolicePursuit.Gameplay.OpenWorld.TunnelTo)) / 2;
        world.Car.Place(inside + Vector3.up * 0.6f, 0);
        yield return null;
        yield return null;
        var lastSeen = heli.Watching;
        yield return new WaitForSeconds(1.5f);
        Assert.IsFalse(heli.CanSee);
        Assert.IsFalse(heli.InBeam(world.Player.position), "no searchlight in the tunnel");
        Assert.Less(Vector3.Distance(heli.Watching, lastSeen), 0.01f, "the beam waits where it last saw you");

        world.Car.Place(PolicePursuit.Gameplay.PoliceChase.Centre(PolicePursuit.Gameplay.OpenWorld.TunnelTo) + Vector3.up * 0.6f, 0);
        yield return null;
        Assert.IsTrue(heli.CanSee, "out the other end: seen again");
        world.Police.enabled = true;
    }

    [UnityTest]
    public IEnumerator PoliceDogChasesYouOnFoot()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        var dog = world.Dog;
        var police = world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(world.ExitCar());
        world.Police.enabled = false; // the police car stops 20 m off and lets the dog out
        police.Pedal = police.Steer = 0;
        police.Place(world.Walker.transform.position - Vector3.forward * 20 + Vector3.up * 0.6f, 0);
        yield return null;
        yield return null;
        Assert.IsTrue(dog.gameObject.activeSelf, "a dog comes out when you are on foot close by");
        Assert.IsNull(dog.GetComponentInParent<PolicePursuit.Gameplay.IDamageable>(), "it cannot be hurt");

        // Sprinting away: it falls behind, slowly.
        float gapBefore = Vector3.Distance(dog.transform.position, world.Walker.transform.position);
        for (float t = 0; t < 1.5f; t += Time.deltaTime) { yield return null; }
        float caughtUp = Vector3.Distance(dog.transform.position, world.Walker.transform.position);
        Assert.Less(caughtUp, gapBefore, "it runs at you");
        for (float t = 0; t < 2; t += Time.deltaTime)
        {
            world.Walker.Move = Vector2.up;
            world.Walker.Sprint = true;
            yield return null;
        }
        Assert.Greater(Vector3.Distance(dog.transform.position, world.Walker.transform.position), caughtUp, "a sprint outruns it");
        int busts = world.Busts;
        // Standing still: it holds you, which is a bust.
        for (float t = 0; t < 8 && world.Busts == busts; t += Time.deltaTime) yield return null;
        Assert.AreEqual(busts + 1, world.Busts, "held by the dog");
        Assert.IsFalse(dog.gameObject.activeSelf, "and it goes back after");
        world.Police.enabled = true;
    }

    [UnityTest]
    public IEnumerator PoliceDogLosesYourScentInWater()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        var dog = world.Dog;
        var police = world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(world.ExitCar());
        var shore = PolicePursuit.Gameplay.OpenWorld.ParkCentre + new Vector3(PolicePursuit.Gameplay.OpenWorld.PondHalf + 3, 0, 0);
        world.Walker.Place(shore, 0);
        world.Police.enabled = false; // parks 20 m off and lets the dog out
        police.Pedal = police.Steer = 0;
        police.Place(shore - Vector3.forward * 20 + Vector3.up * 0.6f, 0);
        yield return null;
        yield return null;
        Assert.IsTrue(dog.gameObject.activeSelf);
        int busts = world.Busts;

        // Into the pond, with the park's north fence between you and the dog: in the water and out of its sight.
        var pond = PolicePursuit.Gameplay.OpenWorld.ParkCentre;
        dog.Release(pond + new Vector3(0, 0.1f, PolicePursuit.Gameplay.OpenWorld.FenceHalf + 3), world.Walker.transform, world.Melee);
        world.Walker.Place(pond, 0);
        yield return null;
        yield return null;
        Assert.IsTrue(dog.LostScent, "in the water and out of sight: the trail is broken");
        Assert.AreEqual(0.5f, world.Walker.SpeedScale, "wading is slow");

        Time.timeScale = 4;
        for (float t = 0; t < 40 && dog.gameObject.activeSelf; t += Time.deltaTime) yield return null;
        Assert.IsFalse(dog.gameObject.activeSelf, "gives up after a sniff around");
        Assert.AreEqual(busts, world.Busts, "and never held you");

        world.Walker.Place(shore, 0); // back on the grass, still near the police car
        for (float t = 0; t < 2; t += Time.deltaTime) yield return null;
        Time.timeScale = 1;
        Assert.IsFalse(dog.gameObject.activeSelf, "no fresh dog straight away");
        Assert.AreEqual(1f, world.Walker.SpeedScale, "full speed out of the water");
        world.Police.enabled = true;
    }

    [UnityTest]
    public IEnumerator PoliceDogBarksWhenItSeesYou()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        var dog = world.Dog;
        var police = world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        int barks = 0;
        System.Action count = () => barks++;
        dog.Barked += count;
        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(world.ExitCar());
        var shore = PolicePursuit.Gameplay.OpenWorld.ParkCentre + new Vector3(PolicePursuit.Gameplay.OpenWorld.PondHalf + 3, 0, 0);
        world.Walker.Place(shore, 0);
        world.Police.enabled = false;
        police.Pedal = police.Steer = 0;
        police.Place(shore - Vector3.forward * 20 + Vector3.up * 0.6f, 0);
        for (float t = 0; t < 1.5f; t += Time.deltaTime) yield return null; // running in, not yet at you
        Assert.IsTrue(dog.Barking, "barks at you in plain sight");
        Assert.GreaterOrEqual(barks, 1);

        world.Walker.Place(PolicePursuit.Gameplay.OpenWorld.ParkCentre, 0); // into the pond, in plain view
        yield return null;
        yield return null;
        Assert.IsFalse(dog.LostScent, "it can see you: no losing it in the water");
        Assert.IsTrue(dog.Barking, "and it keeps barking");
        dog.Barked -= count;
        world.Police.enabled = true;
    }

    [UnityTest]
    public IEnumerator YouCanJumpTheParkFenceAndTheDogCannot()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        var dog = world.Dog;
        var police = world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        var park = PolicePursuit.Gameplay.OpenWorld.ParkCentre;
        float fence = PolicePursuit.Gameplay.OpenWorld.FenceHalf;
        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(world.ExitCar());
        // Inside the park, 1.5 m short of the north fence, facing it: a running jump clears 0.7 m from there.
        world.Walker.Place(park + new Vector3(0, 0, fence - 1.5f), 0);
        world.LookYaw = 0;
        world.Police.enabled = false; // drives into the park through its open south side and lets the dog out
        police.Pedal = police.Steer = 0;
        police.Place(park + new Vector3(0, 0.6f, -5), 0); // within the dog's 40 m release range
        yield return null;
        yield return null;
        Assert.IsTrue(dog.gameObject.activeSelf);

        world.Walker.Jump = true;
        for (float t = 0; t < 0.8f; t += Time.deltaTime)
        {
            world.Walker.Move = Vector2.up;
            yield return null;
        }
        Assert.Greater(world.Walker.transform.position.z, park.z + fence + 0.2f, "over the fence");

        // Stand still on the far side: the dog runs up to the fence and cannot get over it.
        for (float t = 0; t < 4; t += Time.deltaTime) yield return null;
        Assert.Less(dog.transform.position.z, park.z + fence, "still on the park side");
        Assert.AreEqual(0, dog.HoldProgress, "cannot reach you");
        world.Police.enabled = true;
    }

    [UnityTest]
    public IEnumerator PoliceDogFindsItsWayRoundTheFence()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        var dog = world.Dog;
        var police = world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        var park = PolicePursuit.Gameplay.OpenWorld.ParkCentre;
        float fence = PolicePursuit.Gameplay.OpenWorld.FenceHalf;
        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(world.ExitCar());
        // You stand just over the north fence; the dog starts inside the park, right behind it.
        world.Walker.Place(park + new Vector3(0, 0, fence + 1.5f), 0);
        world.Police.enabled = false;
        police.Pedal = police.Steer = 0;
        police.Place(park + new Vector3(0, 0.6f, -5), 0); // within the dog's 40 m release range
        yield return null;
        yield return null;
        Assert.IsTrue(dog.gameObject.activeSelf);
        dog.Release(park + new Vector3(0, 0.1f, fence - 2), world.Walker.transform, world.Melee);

        int busts = world.Busts;
        float closest = float.MaxValue;
        for (float t = 0; t < 20 && world.Busts == busts; t += Time.deltaTime)
        {
            if (dog.gameObject.activeSelf) closest = Mathf.Min(closest, Vector3.Distance(dog.transform.position, world.Walker.transform.position));
            yield return null;
        }
        Assert.Less(closest, PolicePursuit.Gameplay.PoliceDog.HoldRange, "it ran round the open end of the fence to you");
        world.Police.enabled = true;
    }

    [UnityTest]
    public IEnumerator PoliceDogSwimsAfterYouInSight()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        var dog = world.Dog;
        var police = world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        var pond = PolicePursuit.Gameplay.OpenWorld.ParkCentre;
        float half = PolicePursuit.Gameplay.OpenWorld.PondHalf;
        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(world.ExitCar());
        world.Police.enabled = false;
        police.Pedal = police.Steer = 0;
        police.Place(pond + new Vector3(half + 3, 0.6f, -25), 0); // by the park's open east side
        world.Walker.Place(pond + new Vector3(-half + 2, 0, 0), 0); // in the water, near the west bank
        yield return null;
        yield return null;
        Assert.IsTrue(dog.gameObject.activeSelf);
        dog.Release(pond + new Vector3(half - 1, 0.1f, 0), world.Walker.transform, world.Melee); // in the water, east side
        yield return null;
        Assert.IsTrue(dog.Swimming);
        Assert.AreEqual(PolicePursuit.Gameplay.PoliceDog.Speed * PolicePursuit.Gameplay.PoliceDog.SwimScale, dog.CurrentSpeed, 1e-4f);

        var start = dog.transform.position;
        yield return new WaitForSeconds(1);
        float swum = Vector3.Distance(dog.transform.position, start);
        Assert.IsFalse(dog.LostScent, "it can see you across the water");
        Assert.That(swum, Is.InRange(1.5f, PolicePursuit.Gameplay.PoliceDog.Speed * 0.75f), "swims after you, at half speed");
        world.Police.enabled = true;
    }

    [UnityTest]
    public IEnumerator PoliceDogShakesOffAfterSwimming()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        var dog = world.Dog;
        var police = world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        var pond = PolicePursuit.Gameplay.OpenWorld.ParkCentre;
        float half = PolicePursuit.Gameplay.OpenWorld.PondHalf;
        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(world.ExitCar());
        world.Police.enabled = false;
        police.Pedal = police.Steer = 0;
        police.Place(pond + new Vector3(half + 3, 0.6f, -25), 0);
        world.Walker.Place(pond + new Vector3(-half - 4, 0, 0), 0); // on the dry grass west of the pond
        yield return null;
        dog.Release(pond + new Vector3(-half + 1.5f, 0.1f, 0), world.Walker.transform, world.Melee); // swimming, 1.5 m from the bank
        yield return null;
        Assert.IsTrue(dog.Swimming);

        for (float t = 0; t < 3 && !dog.Shaking; t += Time.deltaTime) yield return null;
        Assert.IsTrue(dog.Shaking, "out of the water: a shake");
        Assert.IsFalse(dog.Swimming);
        var at = dog.transform.position;
        yield return new WaitForSeconds(PolicePursuit.Gameplay.PoliceDog.ShakeFor * 0.6f);
        Assert.Less(Vector3.Distance(at, dog.transform.position), 0.2f, "stands still while it shakes");
        Assert.AreEqual(0, dog.HoldProgress);
        yield return new WaitForSeconds(PolicePursuit.Gameplay.PoliceDog.ShakeFor * 0.6f);
        Assert.IsFalse(dog.Shaking, "then back on your trail");
        world.Police.enabled = true;
    }

    [UnityTest]
    public IEnumerator PoliceDogLeavesWetPawPrints()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        var dog = world.Dog;
        var police = world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        var pond = PolicePursuit.Gameplay.OpenWorld.ParkCentre;
        float half = PolicePursuit.Gameplay.OpenWorld.PondHalf;
        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(world.ExitCar());
        world.Police.enabled = false;
        police.Pedal = police.Steer = 0;
        police.Place(pond + new Vector3(half + 3, 0.6f, 10), 0); // north-east of the pond, clear of the road you run along
        world.Walker.Place(pond + new Vector3(-half - 5, 0, 0), 0); // dry grass west of the pond
        yield return null;
        dog.Release(pond + new Vector3(-half + 1.5f, 0.1f, 0), world.Walker.transform, world.Melee);
        Assert.AreEqual(0, dog.PrintsShowing, "dry dog: no prints");

        for (float t = 0; t < 4 && dog.PrintsShowing == 0; t += Time.deltaTime) yield return null;
        Assert.IsTrue(dog.Wet);
        Assert.Greater(dog.PrintsShowing, 0, "out of the water and running: wet prints");
        Assert.LessOrEqual(dog.PrintsShowing, PolicePursuit.Gameplay.PoliceDog.PrintPool);

        // Just over the north fence: the dog has a long run round, so it is still out and about when the prints fade.
        // You sprint off west along the road south of the park, away from the pond: the dog follows on dry ground
        // and never quite catches you (7 m/s against its 6.5), so it is still out when the prints fade.
        world.Walker.Place(pond + new Vector3(-15, 0, -((PolicePursuit.Gameplay.OpenWorld.Pitch - PolicePursuit.Gameplay.OpenWorld.Road) / 2 + 3)), 0);
        world.LookYaw = 0;
        int busts = world.Busts;
        Time.timeScale = 4;
        float until = PolicePursuit.Gameplay.PoliceDog.WetFor + PolicePursuit.Gameplay.PoliceDog.PrintLife + 0.5f;
        for (float t = 0; t < until; t += Time.deltaTime)
        {
            world.Walker.Move = Vector2.left;
            world.Walker.Sprint = true;
            yield return null;
        }
        Time.timeScale = 1;
        Assert.AreEqual(busts, world.Busts, "not caught yet, so the dog is still out");
        Assert.IsTrue(dog.gameObject.activeSelf);
        Assert.IsFalse(dog.Wet, "dries off");
        Assert.AreEqual(0, dog.PrintsShowing, "and the prints fade by themselves");
        world.Police.enabled = true;
    }

    [UnityTest]
    public IEnumerator PoliceDogFollowsYourWetFootprints()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        var dog = world.Dog;
        var police = world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        var pond = PolicePursuit.Gameplay.OpenWorld.ParkCentre;
        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(world.ExitCar());
        world.Police.enabled = false;
        police.Pedal = police.Steer = 0;
        // You in the pond, the police car parked between you and the dog on the east bank: out of its sight.
        // 8 m from you, just outside the 7 m bust range, so wading slowly past it is not a bust.
        world.Walker.Place(pond + new Vector3(0, 0, 11), 0);
        police.Place(pond + new Vector3(8, 0.6f, 11), 90);
        yield return new WaitForSeconds(0.8f); // settles onto its wheels, low enough to block the dog's view
        dog.Release(pond + new Vector3(16, 0.1f, 11), world.Walker.transform, world.Melee, world.Footprints);
        yield return null;
        yield return null;
        Assert.IsTrue(dog.LostScent, "in the water and out of sight");
        Assert.AreEqual(0, world.Footprints.Showing, "no footprints yet");
        // The car only had to hide you at the start; now it moves off so it cannot block the dog's view of the prints.
        police.Place(PolicePursuit.Gameplay.OpenWorld.PoliceSpawn, 0);

        // Wade out north and walk on: wet footprints, which the dog spots.
        world.LookYaw = 0;
        bool pickedUp = false;
        for (float t = 0; t < 5 && !pickedUp; t += Time.deltaTime)
        {
            world.Walker.Move = Vector2.up;
            yield return null;
            pickedUp = !dog.LostScent;
        }
        world.Footprints.Newest(out var print);
        bool blocked = Physics.Linecast(dog.transform.position + Vector3.up * 0.6f, print + Vector3.up * 0.3f, out var block);
        string seen = $"dog at {dog.transform.position} (active {dog.gameObject.activeSelf}, shaking {dog.Shaking}), newest print {print}, "
            + $"{Vector3.Distance(dog.transform.position, print):F1} m away, view blocked by {(blocked ? block.collider.name : "nothing")}";
        Assert.IsTrue(world.Footprints.Wet, "out of the water: still wet");
        Assert.Greater(world.Footprints.Showing, 0, "leaving footprints");
        Assert.IsTrue(pickedUp, "the dog picks the trail up again from them; " + seen);
        world.Police.enabled = true;
    }

    [UnityTest]
    public IEnumerator RainWashesYourFootprintsAway()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.Target = null;
        float dryFog = RenderSettings.fogEndDistance;
        var pond = PolicePursuit.Gameplay.OpenWorld.ParkCentre;
        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(world.ExitCar());
        world.Police.Target = null;

        world.Sky.Forced = true;
        yield return null;
        Assert.IsTrue(world.Sky.Raining);
        Assert.IsTrue(world.Sky.Rain.isPlaying, "rain falls");
        Assert.Less(RenderSettings.fogEndDistance, dryFog, "the fog closes in");

        world.Walker.Place(pond + new Vector3(5, 0, 12), 0); // wade out north in the rain
        world.LookYaw = 0;
        for (float t = 0; t < 2.5f; t += Time.deltaTime) { world.Walker.Move = Vector2.up; yield return null; }
        Assert.Greater(world.Walker.transform.position.z, pond.z + PolicePursuit.Gameplay.OpenWorld.PondHalf + 1, "out of the water");
        Assert.AreEqual(0, world.Footprints.Showing, "no footprints in the rain");
        Assert.IsFalse(world.Footprints.Wet);

        world.Sky.Forced = false;
        yield return null;
        Assert.IsFalse(world.Sky.Raining);
        Assert.AreEqual(dryFog, RenderSettings.fogEndDistance, 0.01f, "clear again");
    }

    [UnityTest]
    public IEnumerator PuddlesPickUpPoliceLightsInTheRain()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        var puddles = world.Puddles;
        world.Police.Target = null; // stays put: its lights still flash
        var police = world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        yield return null;
        Assert.AreEqual(0, puddles.Showing, "dry: no puddles");

        world.Sky.Forced = true;
        yield return null;
        yield return null; // the weather turns in Update, the puddles follow in the open world's LateUpdate
        Assert.AreEqual(PolicePursuit.Gameplay.Puddles.Count, puddles.Showing, "rain: puddles on the roads");

        police.Place(puddles.Position(0) + new Vector3(2, 0.6f, 0), 0); // right beside puddle 0
        int far = -1;
        for (int i = 1; i < PolicePursuit.Gameplay.Puddles.Count && far < 0; i++)
            if (Vector3.Distance(puddles.Position(i), puddles.Position(0)) > 40
                && Vector3.Distance(puddles.Position(i), world.Car.transform.position) > 20) far = i;
        Assert.GreaterOrEqual(far, 0);
        yield return new WaitForSeconds(0.3f);
        Assert.Greater(puddles.Reflecting(0), 0.5f, "a puddle next to flashing lights glows with them");
        Assert.AreEqual(0, puddles.Reflecting(far), "one far away stays plain water");

        world.Sky.Forced = false;
        yield return null;
        yield return null;
        Assert.AreEqual(0, puddles.Showing, "they dry up with the rain");
    }

    [UnityTest]
    public IEnumerator DrivingThroughAPuddleSplashes()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        var puddles = world.Puddles;
        world.Police.Target = null;
        world.Sky.Forced = true;
        int mine = 0;
        System.Action count = () => mine++;
        puddles.PlayerSplashed += count;
        yield return null;

        // Slowly through one puddle: no spray.
        int before = puddles.Splashes;
        var slow = puddles.Position(1);
        for (float t = 0; t < 0.5f; t += Time.deltaTime)
        {
            world.Car.Place(slow + Vector3.up * 0.6f, 0);
            world.Car.Body.linearVelocity = Vector3.forward * 2;
            yield return null;
        }
        Assert.AreEqual(0, mine, "a crawl through a puddle makes no splash");

        // Fast through another: spray and a splash sound.
        var fast = puddles.Position(0);
        // Held over it for just under the 0.5 s gap: exactly one splash, not one per frame.
        for (float t = 0; t < 0.4f; t += Time.deltaTime)
        {
            world.Car.Place(fast + Vector3.up * 0.6f, 0);
            world.Car.Body.linearVelocity = Vector3.forward * 12;
            yield return null;
        }
        puddles.PlayerSplashed -= count;
        Assert.AreEqual(1, mine, "one splash per pass, not one per frame");
        Assert.Greater(puddles.Splashes, before);
    }

    [UnityTest]
    public IEnumerator HelicopterLosesYouInTraffic()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        var heli = world.Heli;
        world.Police.enabled = false; // parked in its corner: still a chase, no bust
        var police = world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        police.Pedal = police.Steer = 0;
        var lane = new Vector3(PolicePursuit.Gameplay.CivilCar.Lane, 0.6f, 20); // northbound lane north of the centre
        world.Car.Place(lane, 0);
        world.ChaseTime = 95;
        Time.timeScale = 4;
        for (float t = 0; t < 20 && !heli.InBeam(world.Player.position); t += Time.deltaTime) yield return null;
        Time.timeScale = 1;
        Assert.IsTrue(heli.InBeam(world.Player.position), "found you first");

        // Crawl along with one civilian car just in front and one just behind.
        var front = world.Traffic.Cars[0];
        var back = world.Traffic.Cars[1];
        float z = lane.z;
        for (float t = 0; t < PolicePursuit.Gameplay.OpenWorld.TrafficHideAfter + 0.5f; t += Time.deltaTime)
        {
            z += 4 * Time.deltaTime;
            world.Car.Place(new Vector3(lane.x, 0.6f, z), 0);
            front.Body.position = new Vector3(lane.x, 0, z + 7);
            back.Body.position = new Vector3(lane.x, 0, z - 7);
            front.Body.rotation = back.Body.rotation = Quaternion.identity;
            yield return null;
        }
        Assert.IsTrue(world.HiddenInTraffic);
        Assert.IsFalse(heli.CanSee, "lost you among the cars");
        Assert.IsFalse(heli.InBeam(world.Player.position));

        front.Body.position = new Vector3(lane.x, 0, z + 60); // the car in front drives off
        yield return null;
        yield return null;
        Assert.IsFalse(world.HiddenInTraffic, "out of cover");
        Assert.IsTrue(heli.CanSee, "and seen again");
        world.Police.enabled = true;
    }

    [UnityTest]
    public IEnumerator SpikeStripBlowsYourTyresButLeavesALaneClear()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.enabled = false; // parked in its corner: still a chase, no bust
        var police = world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        police.Pedal = police.Steer = 0;
        var spikes = world.Spikes;
        spikes.Spawn(new Vector2Int(2, 2), new Vector2Int(2, 3)); // north of the centre, x = 0, at z = 18
        yield return null;
        Assert.IsTrue(spikes.Active);
        var centre = spikes.Centre;
        Assert.Greater(centre.x, 0, "on the right-hand lane");

        // Down the clear left lane, straight past it.
        for (float z = centre.z - 10; z < centre.z + 10; z += 0.5f)
        {
            world.Car.Place(new Vector3(-PolicePursuit.Gameplay.CivilCar.Lane, 0.6f, z), 0);
            yield return null;
        }
        Assert.IsFalse(world.Punctured, "the other lane is always clear");

        // Over it in the right lane.
        for (float z = centre.z - 6; z < centre.z + 6; z += 0.5f)
        {
            world.Car.Place(new Vector3(PolicePursuit.Gameplay.CivilCar.Lane, 0.6f, z), 0);
            yield return null;
        }
        Assert.IsTrue(world.Punctured, "tyres blown");
        Assert.AreEqual(PolicePursuit.Gameplay.VehicleController.TopSpeed * PolicePursuit.Gameplay.SpikeStrip.PuncturedScale, world.Car.SpeedLimit, 0.01f, "half speed");

        world.Restart();
        Assert.IsFalse(world.Punctured, "a fresh start comes with new tyres");
        Assert.AreEqual(PolicePursuit.Gameplay.VehicleController.TopSpeed, world.Car.SpeedLimit, 0.01f);
        Assert.IsFalse(spikes.Active);
        world.Police.enabled = true;
    }

    [UnityTest]
    public IEnumerator RoadblockComesWithSpikesButStaysBeatable()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.enabled = false; // parked in its corner: still a chase, no bust
        var police = world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        police.Pedal = police.Steer = 0;
        world.Block.Spawn(new Vector2Int(2, 3), new Vector2Int(2, 4)); // cars around z = 81
        yield return null;
        var spikes = world.Spikes;
        Assert.IsTrue(spikes.Active, "a roadblock brings a spike strip");
        Assert.AreEqual(81 - PolicePursuit.Gameplay.RoadBlock.SpikesBefore, spikes.Centre.z, 0.5f, "laid before the cars");
        Assert.IsTrue(spikes.Over(new Vector3(PolicePursuit.Gameplay.CivilCar.Lane, 0, spikes.Centre.z)), "across the gap's side");

        // The way through: the left lane past the strip, then swerve right through the gap.
        var path = new[] { new Vector3(-3.5f, 0.6f, 50), new Vector3(-3.5f, 0.6f, spikes.Centre.z + 3), new Vector3(5.3f, 0.6f, 78), new Vector3(5.3f, 0.6f, 92) };
        for (int leg = 0; leg < path.Length - 1; leg++)
            for (float k = 0; k <= 1; k += 0.05f)
            {
                world.Car.Place(Vector3.Lerp(path[leg], path[leg + 1], k), 0);
                yield return null;
            }
        Assert.IsFalse(world.Punctured, "there is always a line through without blowing your tyres");
        world.Police.enabled = true;
    }

    [UnityTest]
    public IEnumerator CrossroadSpikesForceATurn()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.enabled = false; // parked in its corner: still a chase, no bust
        var police = world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        police.Pedal = police.Steer = 0;
        var spikes = world.JunctionSpikes;
        Assert.IsTrue(spikes.Spawn(new Vector2Int(2, 2), Vector2Int.up)); // the centre crossroads, arriving northbound
        yield return null;
        Assert.IsTrue(spikes.Active);
        float lane = PolicePursuit.Gameplay.CivilCar.Lane;

        // Out by the open turning: no puncture.
        var exit = PolicePursuit.Gameplay.PoliceChase.Centre(spikes.Open);
        var turnDir = exit.normalized; // from the centre (0,0) towards the open exit
        var right = Vector3.Cross(Vector3.up, turnDir);
        var path = new[] { new Vector3(lane, 0.6f, -20), new Vector3(lane, 0.6f, -3), turnDir * 3 + right * lane + Vector3.up * 0.6f, turnDir * 25 + right * lane + Vector3.up * 0.6f };
        for (int leg = 0; leg < path.Length - 1; leg++)
            for (float k = 0; k <= 1; k += 0.05f)
            {
                world.Car.Place(Vector3.Lerp(path[leg], path[leg + 1], k), 0);
                yield return null;
            }
        Assert.IsFalse(world.Punctured, "the open turning is clear");

        // Straight on: the strip.
        for (float z = -5; z < 20; z += 0.5f)
        {
            world.Car.Place(new Vector3(lane, 0.6f, z), 0);
            yield return null;
        }
        Assert.IsTrue(world.Punctured, "straight on is spiked");
        world.Police.enabled = true;
    }

    [UnityTest]
    public IEnumerator HelicopterDropsASpikeStripAhead()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.enabled = false; // parked in its corner: still a chase, no bust
        var police = world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        police.Pedal = police.Steer = 0;
        world.Car.Place(new Vector3(PolicePursuit.Gameplay.CivilCar.Lane, 0.6f, -40), 0);
        world.ChaseTime = 95;
        Time.timeScale = 4;
        for (float t = 0; t < 20 && !world.Heli.Overhead; t += Time.deltaTime) yield return null;
        Time.timeScale = 1;
        Assert.IsTrue(world.Heli.Overhead);

        world.Car.Place(new Vector3(PolicePursuit.Gameplay.CivilCar.Lane, 0.6f, -40), 0);
        yield return new WaitForFixedUpdate();
        world.Car.Body.linearVelocity = Vector3.forward * 12; // heading north up the centre road
        Assert.IsTrue(world.DropFromHelicopter());
        var strip = world.HeliSpikes;
        Assert.IsTrue(strip.Falling, "it falls from the helicopter first");
        Assert.IsFalse(strip.Over(strip.Centre), "and does nothing until it lands");
        Assert.Greater(strip.Centre.z, 0, "beyond the next crossroads ahead");
        Assert.Greater(strip.Centre.x, 0, "on the right-hand lane: the other stays clear");

        yield return new WaitForSeconds(PolicePursuit.Gameplay.SpikeStrip.FallFor + 0.2f);
        Assert.IsFalse(strip.Falling);
        Assert.IsTrue(strip.Over(strip.Centre), "down on the road");
        Assert.IsFalse(strip.Over(new Vector3(-PolicePursuit.Gameplay.CivilCar.Lane, 0, strip.Centre.z)), "left lane clear");

        world.Heli.Leave(); // chase over or you shook it off
        yield return null;
        yield return null;
        Assert.IsFalse(strip.Active, "its strip goes with it");
        world.Police.enabled = true;
    }

    [UnityTest]
    public IEnumerator PoliceSpikeTheFarEndOfTheTunnel()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.enabled = false; // parked in its corner: still a chase, no bust
        var police = world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        police.Pedal = police.Steer = 0;
        var a = PolicePursuit.Gameplay.PoliceChase.Centre(PolicePursuit.Gameplay.OpenWorld.TunnelFrom); // south end, (-54, 0)
        var b = PolicePursuit.Gameplay.PoliceChase.Centre(PolicePursuit.Gameplay.OpenWorld.TunnelTo);   // north end, (-54, 54)
        float lane = PolicePursuit.Gameplay.CivilCar.Lane;

        // Northbound into the tunnel.
        for (float z = a.z - 5; z < a.z + 15; z += 0.5f)
        {
            world.Car.Place(new Vector3(a.x + lane, 0.6f, z), 0);
            yield return null;
        }
        var strip = world.TunnelSpikes;
        Assert.IsTrue(strip.Active, "spikes at the tunnel's far end");
        Assert.Greater(strip.Centre.z, b.z - 10, "at the north end, the way you are going");
        Assert.Greater(strip.Centre.x, a.x, "right-hand lane");
        Assert.IsFalse(strip.Over(new Vector3(a.x - lane, 0, strip.Centre.z)), "the left lane out is clear");
        Assert.IsFalse(world.Punctured);

        // Southbound from the other end, after the rest: the strip goes at the south end instead.
        world.Restart();
        world.Police.enabled = false;
        police.Pedal = police.Steer = 0;
        for (float z = b.z + 5; z > b.z - 15; z -= 0.5f)
        {
            world.Car.Place(new Vector3(b.x - lane, 0.6f, z), 180);
            yield return null;
        }
        Assert.IsTrue(world.TunnelSpikes.Active);
        Assert.Less(world.TunnelSpikes.Centre.z, a.z + 10, "southbound: at the south end");
        Assert.Less(world.TunnelSpikes.Centre.x, a.x, "your right-hand lane going south");
        world.Police.enabled = true;
    }

    [UnityTest]
    public IEnumerator PoliceSpikeTheBridgeYouAreHeadingFor()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.enabled = false; // parked in its corner: still a chase, no bust
        var police = world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>();
        police.Pedal = police.Steer = 0;
        float canal = PolicePursuit.Gameplay.OpenWorld.CanalZ;
        float lane = PolicePursuit.Gameplay.CivilCar.Lane;

        // The railings keep cars out of the water.
        Physics.SyncTransforms();
        Assert.IsTrue(Physics.CheckBox(new Vector3(27, 0.35f, canal + PolicePursuit.Gameplay.OpenWorld.CanalHalf), new Vector3(1, 0.2f, 0.2f)), "railing along the bank");

        // Southbound on the centre road towards the bridge (your right-hand lane going south is x < 0).
        for (float z = canal + 50; z > canal + 25; z -= 0.5f)
        {
            world.Car.Place(new Vector3(-lane, 0.6f, z), 180);
            yield return null;
        }
        var strip = world.BridgeSpikes;
        Assert.IsTrue(strip.Active, "spikes on the bridge ahead");
        Assert.AreEqual(canal, strip.Centre.z, 1, "on the bridge itself");
        Assert.IsTrue(strip.Over(new Vector3(-lane, 0, canal)), "your lane");
        Assert.IsFalse(strip.Over(new Vector3(lane, 0, canal)), "the other lane over the bridge is clear");

        // Drive the clear lane over the bridge: no puncture.
        for (float z = canal + 20; z > canal - 15; z -= 0.5f)
        {
            world.Car.Place(new Vector3(lane, 0.6f, z), 180);
            yield return null;
        }
        Assert.IsFalse(world.Punctured);
        world.Police.enabled = true;
    }

    [UnityTest]
    public IEnumerator OnFootButtonsKeepAThumbsWidthApart()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        Assert.IsTrue(game.World.ExitCar());
        yield return null;

        // Every bottom-right button showing on foot (pivot = anchor, so the rect follows from position and size).
        var rects = new System.Collections.Generic.List<(string, Rect)>();
        foreach (var r in GameObject.Find("RoamHud").GetComponentsInChildren<RectTransform>())
            if (r.name.StartsWith("Button ") && r.anchorMin == new Vector2(1, 0))
                rects.Add((r.name, new Rect(r.anchoredPosition.x - r.sizeDelta.x, r.anchoredPosition.y, r.sizeDelta.x, r.sizeDelta.y)));
        Assert.Greater(rects.Count, 8, "the on-foot buttons are showing");
        for (int i = 0; i < rects.Count; i++)
            for (int j = i + 1; j < rects.Count; j++)
            {
                var (an, a) = rects[i];
                var (bn, b) = rects[j];
                float gap = Mathf.Max(Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax), Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax));
                Assert.GreaterOrEqual(gap, 19.9f, $"{an} and {bn} are too close");
            }
    }

    [UnityTest]
    public IEnumerator ParkedPoliceCarsSitOffEveryRoad()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        yield return null;
        var world = game.World;
        var cars = new System.Collections.Generic.List<Transform>();
        foreach (Transform t in world.transform)
            if (t.name == PolicePursuit.Gameplay.OpenWorld.ParkedCarName) cars.Add(t);
        Assert.AreEqual(8, cars.Count, "eight parked police cars");

        const float road = PolicePursuit.Gameplay.OpenWorld.Road, pitch = PolicePursuit.Gameplay.OpenWorld.Pitch;
        float wall = PolicePursuit.Gameplay.OpenWorld.Edge - 0.5f;
        foreach (var car in cars)
        {
            var r = car.GetComponentInChildren<Renderer>();
            Assert.IsNotNull(r.sharedMaterial.mainTexture, "textured");
            var b = car.GetComponentInChildren<Collider>().bounds; // the player bumps into them
            b.center -= world.transform.position;
            Assert.Less(Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x), Mathf.Abs(b.min.z), Mathf.Abs(b.max.z)), wall, "inside the walls");
            for (int i = 0; i <= PolicePursuit.Gameplay.OpenWorld.Blocks; i++)
            {
                float at = (i - PolicePursuit.Gameplay.OpenWorld.Blocks / 2f) * pitch;
                bool onX = b.min.x < at + road / 2 && b.max.x > at - road / 2; // the roads run from wall to wall
                bool onZ = b.min.z < at + road / 2 && b.max.z > at - road / 2;
                Assert.IsFalse(onX || onZ, $"{car.name} at {b.center} is off every road");
            }
        }
    }

    [UnityTest]
    public IEnumerator CarLightsBrakeLightsAndCrashDamage()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.Target = null;
        var car = world.Car;
        int headlights = 0;
        foreach (Transform t in car.transform.GetChild(0)) if (t.name == "Headlight") headlights++;
        Assert.AreEqual(2, headlights);
        Assert.IsFalse(car.BrakeLightsOn, "dark at rest");

        yield return Drive(car, 1, 2);
        Assert.IsFalse(car.BrakeLightsOn, "dark on the gas");
        yield return Drive(car, -1, 0.3f);
        Assert.IsTrue(car.BrakeLightsOn, "lit while braking");
        yield return Drive(car, 0, 0.2f);
        Assert.IsFalse(car.BrakeLightsOn, "dark again off the brake");

        // Into the north wall at 20 m/s (x = 0 is a road running up to the wall, clear of the parked cars).
        Assert.IsFalse(world.Police.GetComponent<PolicePursuit.Gameplay.VehicleController>().TakesDamage, "AI cars never break down");
        Assert.AreEqual(PolicePursuit.Gameplay.VehicleController.MaxCondition, car.Condition);
        int crashesHeard = game.Sound.Crashes;
        for (int crash = 0; crash < 4 && !car.Wrecked; crash++)
        {
            car.Place(new Vector3(0, 0.6f, PolicePursuit.Gameplay.OpenWorld.Edge - 12), 0);
            yield return new WaitForFixedUpdate();
            car.Body.linearVelocity = car.transform.forward * 20;
            for (float t = 0; t < 1.5f; t += Time.deltaTime) { car.Pedal = 0; yield return null; }
            if (crash == 0) Assert.Less(car.Condition, PolicePursuit.Gameplay.VehicleController.MaxCondition, "a hard hit costs condition");
        }
        Assert.IsTrue(car.Wrecked, "enough hard hits wreck it");
        Assert.Greater(game.Sound.Crashes, crashesHeard, "each hard hit is heard");

        car.Place(new Vector3(0, 0.6f, 20), 0);
        yield return new WaitForFixedUpdate();
        yield return Drive(car, 1, 2);
        Assert.Less(Mathf.Abs(car.Speed), 1, "a wrecked car does not drive");
        for (float t = 0; t < 0.5f; t += Time.deltaTime) yield return null;
        Assert.Greater(world.Tyres.SmokePuffs, 0, "smoke from under the bonnet");

        // The fuel station: stopped under its canopy, the car is repaired.
        car.Place(PolicePursuit.Gameplay.OpenWorld.FuelCentre + new Vector3(4, 0.6f, 0), 0); // beside the pump island
        yield return new WaitForFixedUpdate();
        Assert.IsTrue(PolicePursuit.Gameplay.OpenWorld.UnderCanopy(car.transform.position));
        int refuels = world.Refuels;
        var hud = Object.FindFirstObjectByType<PolicePursuit.UI.GameUI>();
        Assert.IsNotNull(GameObject.Find("MiniMap/Fuel station"), "the fuel station is on the mini-map");
        bool shown = false;
        for (float t = 0; t < PolicePursuit.Gameplay.OpenWorld.FuelFor + 1 && world.Refuels == refuels; t += Time.deltaTime)
        {
            yield return null;
            shown |= hud.AlertLine.StartsWith("REPAIRING");
        }
        Assert.IsTrue(shown, "REPAIRING n% while stopped at the pumps");
        Assert.AreEqual(refuels + 1, world.Refuels, "a stop at the pumps");
        Assert.AreEqual(PolicePursuit.Gameplay.VehicleController.MaxCondition, car.Condition, "repaired at the fuel station");
        Assert.IsFalse(car.Wrecked);

        world.ResetCar();
        Assert.AreEqual(PolicePursuit.Gameplay.VehicleController.MaxCondition, car.Condition, "a fresh start repairs it");
    }

    [UnityTest]
    public IEnumerator HandbrakeSlideLeavesSkidMarksAndSmoke()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.Target = null;
        var car = world.Car;
        Assert.AreEqual(0, world.Tyres.Showing);
        yield return Drive(car, 1, 3); // north along the road from the centre
        Assert.Greater(car.Speed, 8, "up to speed");
        Assert.AreEqual(0, world.Tyres.Showing, "a full-throttle start leaves no marks");
        Assert.Less(car.RearSpin, 0.7f, "traction control keeps the driven wheels from spinning flat out");
        int puffs = world.Tyres.SmokePuffs;
        for (float t = 0; t < 1.2f; t += Time.deltaTime)
        {
            car.Pedal = 0;
            car.Steer = 1;
            car.Handbrake = true;
            yield return null;
        }
        car.Handbrake = false;
        car.Steer = 0;
        Assert.Greater(world.Tyres.Showing, 2, "skid marks on the road");
        Assert.Greater(world.Tyres.SmokePuffs, puffs, "tyre smoke");
        var smoke = world.transform.Find("Tyre smoke").GetComponent<ParticleSystemRenderer>().sharedMaterial;
        Assert.AreEqual("Smoke", smoke.shader.name, "soft see-through puffs, not the opaque Flat shader");
        Assert.GreaterOrEqual(smoke.renderQueue, 3000, "drawn as transparent");

        world.ResetCar();
        Assert.AreEqual(0, world.Tyres.Showing, "a fresh start clears the road");
    }

    [UnityTest]
    public IEnumerator DeviceAutoTestPassesInTheEditor()
    {
        yield return null;
        GameManager.Instance.ToMenu();
        // This test plays the runner: it answers every SHOT with the ack file, as tools/android_autotest.py does.
        var ack = Path.Combine(Application.temporaryCachePath, "autotest-ack");
        int shots = 0, missed = 0;
        void Answer(string message, string stack, LogType type)
        {
            if (message.StartsWith("AUTOTEST SHOT")) { shots++; File.WriteAllText(ack, "taken"); }
            if (message.StartsWith("AUTOTEST NOACK")) missed++;
        }
        Application.logMessageReceived += Answer;
        // The autotest's own "no-errors" check counts every error; the editor-only URP message from the garage
        // showroom's first render would also fail this test by itself, so leave the counting to the autotest.
        LogAssert.ignoreFailingMessages = true;
        var test = PolicePursuit.Core.AutoTest.Run(quitWhenDone: false);
        test.AckFile = ack;
        for (float t = 0; t < 180 && !test.Done; t += Time.unscaledDeltaTime) yield return null;
        Application.logMessageReceived -= Answer;
        LogAssert.ignoreFailingMessages = false;
        Assert.IsTrue(test.Done, "finishes");
        Assert.AreEqual(0, test.Failed, "every device check passes (see the AUTOTEST lines in the log)");
        Assert.Greater(test.Passed, 10);
        Assert.Greater(shots, 5, "screenshots asked for");
        Assert.AreEqual(0, missed, "every screenshot answered");
        Assert.AreEqual(1f, Time.timeScale, "time runs again after each screenshot");
        Object.Destroy(test.gameObject);
    }

    [UnityTest]
    public IEnumerator StreetPropsStayOffRoadsWalkwaysAndThePond()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        yield return null;
        var world = game.World;
        const float road = PolicePursuit.Gameplay.OpenWorld.Road, pitch = PolicePursuit.Gameplay.OpenWorld.Pitch;
        const int blocks = PolicePursuit.Gameplay.OpenWorld.Blocks;
        float wall = PolicePursuit.Gameplay.OpenWorld.Edge - 0.5f, walk = PolicePursuit.Gameplay.Pedestrian.WalkHalf;
        var park = PolicePursuit.Gameplay.OpenWorld.ParkCentre;
        int strip = 0, benches = 0, hydrants = 0;
        foreach (Transform t in world.transform)
        {
            if (t.name != PolicePursuit.Gameplay.OpenWorld.PropName) continue;
            Assert.IsNotNull(t.GetComponentInChildren<Renderer>().sharedMaterial.mainTexture, "textured");
            var b = t.GetComponentInChildren<Collider>().bounds;
            b.center -= world.transform.position;
            Assert.Less(Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x), Mathf.Abs(b.min.z), Mathf.Abs(b.max.z)), wall, "inside the walls");

            // Off every road band, except the hydrants, which stand at the wall beyond the spike-strip zone.
            float nearestEW = float.MaxValue, nearestNS = float.MaxValue;
            for (int i = 0; i <= blocks; i++)
            {
                float at = (i - blocks / 2f) * pitch;
                nearestEW = Mathf.Min(nearestEW, Mathf.Max(0, Mathf.Abs(b.center.z - at) - b.extents.z));
                nearestNS = Mathf.Min(nearestNS, Mathf.Max(0, Mathf.Abs(b.center.x - at) - b.extents.x));
            }
            bool inPark = Mathf.Abs(b.center.x - park.x) < pitch / 2 && Mathf.Abs(b.center.z - park.z) < pitch / 2;
            if (inPark)
            {
                benches++;
                Assert.Less(Mathf.Max(Mathf.Abs(b.max.x - park.x), Mathf.Abs(b.min.x - park.x), Mathf.Abs(b.max.z - park.z),
                    Mathf.Abs(b.min.z - park.z)), PolicePursuit.Gameplay.OpenWorld.FenceHalf, "inside the park fence");
                Assert.IsFalse(PolicePursuit.Gameplay.OpenWorld.InWater(b.center), "not in the pond");
            }
            else if (nearestEW < road / 2 || nearestNS < road / 2)
            {
                hydrants++;
                Assert.GreaterOrEqual(Mathf.Min(nearestEW, nearestNS), 6f, "beyond the lane spike strips (6 m out)");
                float midBlock = Mathf.Abs(Mathf.Repeat(b.center.x, pitch) - pitch / 2);
                Assert.Greater(midBlock, 4, "clear of a roadblock at mid-block");
            }
            else strip++;

            // Not on the pedestrians' walking ring round the nearest block.
            var block = new Vector3((Mathf.Floor(b.center.x / pitch) + 0.5f) * pitch, 0, (Mathf.Floor(b.center.z / pitch) + 0.5f) * pitch);
            float near = float.MaxValue, far = 0;
            foreach (var c in new[] { new Vector2(b.min.x, b.min.z), new Vector2(b.min.x, b.max.z), new Vector2(b.max.x, b.min.z), new Vector2(b.max.x, b.max.z) })
            {
                float d = Mathf.Max(Mathf.Abs(c.x - block.x), Mathf.Abs(c.y - block.z));
                near = Mathf.Min(near, d);
                far = Mathf.Max(far, d);
            }
            Assert.IsTrue(far < walk - 0.25f || near > walk + 0.25f, $"{t.name} at {b.center} is off the walkway");
        }
        Assert.AreEqual(8, strip, "a dumpster or barrier in each free spot by the wall");
        Assert.AreEqual(4, benches, "benches in the park");
        Assert.AreEqual(4, hydrants, "hydrants by the buildings");
    }

    // GUI G1: nitro is real gameplay (master prompt: no fake HUD values).
    [UnityTest]
    public IEnumerator NitroBoostsDrainsAndRefills()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.Target = null;
        var car = world.Car;
        float top = PolicePursuit.Gameplay.VehicleController.TopSpeed;
        Assert.AreEqual(1f, world.Nitro, "a fresh start has a full bottle");

        for (float t = 0; t < 1; t += Time.deltaTime) { car.Pedal = 1; world.NitroHeld = true; yield return null; }
        Assert.IsTrue(world.Boosting, "gas and NITRO held: boosting");
        Assert.AreEqual(PolicePursuit.Gameplay.OpenWorld.NitroTorque, car.TorqueScale);
        Assert.AreEqual(top * PolicePursuit.Gameplay.OpenWorld.NitroTop, car.SpeedLimit, 0.01f, "a higher top speed while it burns");
        Assert.Less(world.Nitro, 0.9f, "the bottle drains");

        for (float t = 0; t < PolicePursuit.Gameplay.OpenWorld.NitroFor + 1 && world.Nitro > 0; t += Time.deltaTime)
        { car.Pedal = 1; world.NitroHeld = true; yield return null; }
        car.Pedal = 1;
        world.NitroHeld = true;
        yield return null;
        Assert.AreEqual(0f, world.Nitro, "empty after NitroFor seconds, and no refill while still held");
        Assert.IsFalse(world.Boosting, "no boost on an empty bottle");
        Assert.AreEqual(top, car.SpeedLimit, 0.01f);

        car.Pedal = 0;
        world.NitroHeld = false;
        yield return new WaitForSeconds(1);
        Assert.Greater(world.Nitro, 0.02f, "refills when not in use");
        Assert.AreEqual(1f, car.TorqueScale);

        world.Restart();
        yield return null;
        Assert.AreEqual(1f, world.Nitro, "a restart fills it again");
        car.Pedal = 0;
        world.NitroHeld = true;
        yield return null;
        Assert.IsFalse(world.Boosting, "no boost without the gas");
    }

    // GUI G1: the dashboard shows the car's own speed, gear and engine speed, and only while driving.
    [UnityTest]
    public IEnumerator DashboardFollowsTheCar()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.Target = null;
        var ui = Object.FindFirstObjectByType<PolicePursuit.UI.GameUI>();
        yield return null;
        Assert.IsTrue(ui.Dashboard.gameObject.activeInHierarchy, "dashboard while driving");
        Assert.AreEqual("N", ui.DashGear.text, "standing, no gas: neutral");

        yield return Drive(world.Car, 1, 3);
        world.Car.Pedal = 1;
        yield return null;
        Assert.AreEqual(Mathf.RoundToInt(world.Car.SpeedKmh).ToString(), ui.DashSpeed.text);
        Assert.AreEqual(PolicePursuit.UI.GameUI.GearLabel(world.Car.Speed, 1), ui.DashGear.text);
        Assert.AreNotEqual("N", ui.DashGear.text);
        Assert.Greater(ui.RpmLit, 0, "engine speed lamps light up");

        for (float t = 0; t < 6 && world.Car.Speed > 0.5f; t += Time.deltaTime) { world.Car.Pedal = -1; yield return null; }
        world.Car.Pedal = 0;
        for (int i = 0; i < 10; i++) yield return null;
        Assert.IsTrue(world.ExitCar());
        yield return null;
        Assert.IsFalse(ui.Dashboard.gameObject.activeInHierarchy, "no dashboard on foot");
    }

    // GUI G1: the open world pauses like the endless run, and Restart in the pause menu restarts the mission.
    [UnityTest]
    public IEnumerator OpenWorldPausesResumesAndRestarts()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartMission(PolicePursuit.Gameplay.Mission.Role.Police);
        var world = game.World;
        var first = world.Mission;
        yield return new WaitForSeconds(0.5f);

        game.Pause();
        Assert.AreEqual(GameState.Pause, game.State);
        Assert.AreEqual(GameState.FreeRoam, game.PausedFrom);
        Assert.AreEqual(0f, Time.timeScale);
        Assert.IsNotNull(GameObject.Find("Pause"));
        yield return null; // the frame it was paused in had already measured its time
        float clock = first.Elapsed;
        yield return null;
        Assert.AreEqual(clock, first.Elapsed, "the mission clock stops");

        game.Resume();
        Assert.AreEqual(GameState.FreeRoam, game.State);
        Assert.AreEqual(1f, Time.timeScale);
        Assert.AreSame(first, world.Mission, "resume carries on the same attempt");

        game.Pause();
        game.RestartFromPause();
        Assert.AreEqual(GameState.FreeRoam, game.State);
        Assert.AreEqual(1f, Time.timeScale);
        Assert.AreNotSame(first, world.Mission, "restart is a fresh attempt");
        Assert.AreEqual(0f, world.Mission.Elapsed);
    }

    [UnityTest]
    public IEnumerator CameraSwitchCyclesChaseFarAndBonnet()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.Target = null;
        Assert.AreEqual(PolicePursuit.Gameplay.OpenWorld.View.Chase, world.CameraView);
        world.CycleCamera();
        Assert.AreEqual(PolicePursuit.Gameplay.OpenWorld.View.Far, world.CameraView);
        world.CycleCamera();
        Assert.AreEqual(PolicePursuit.Gameplay.OpenWorld.View.Bonnet, world.CameraView);
        world.SnapCamera();
        yield return null;
        Assert.Less(Vector3.Distance(Camera.main.transform.position, world.Car.transform.position), 2, "the bonnet view sits on the car");
        world.CycleCamera();
        Assert.AreEqual(PolicePursuit.Gameplay.OpenWorld.View.Chase, world.CameraView, "and back round to the chase view");
    }

    [UnityTest]
    public IEnumerator PoliceAndEscapeModesOfferOneSide()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        var ui = Object.FindFirstObjectByType<PolicePursuit.UI.GameUI>();
        ui.OpenMissions(PolicePursuit.Gameplay.Mission.Role.Police);
        ui.OpenMission(PolicePursuit.Gameplay.PrisonBreak.MissionId);
        Assert.IsNotNull(GameObject.Find("Button Play as Police"));
        var intro = GameObject.Find("Mission intro").GetComponentsInChildren<TMPro.TMP_Text>();
        Assert.IsFalse(System.Array.Exists(intro, x => x.text == "Play as Prisoner"), "police mode offers the police side only");

        ui.OpenMissions(PolicePursuit.Gameplay.Mission.Role.Prisoner);
        ui.OpenMission(PolicePursuit.Gameplay.PrisonBreak.MissionId);
        Assert.IsNull(GameObject.Find("Button Play as Police"), "escape mode hides the police side");
        intro = GameObject.Find("Mission intro").GetComponentsInChildren<TMPro.TMP_Text>();
        Assert.IsTrue(System.Array.Exists(intro, x => x.text == "Play as Prisoner"));
        game.ToMenu();
    }

    // GUI G2: the police pursuit HUD shows the mission's own values.
    [UnityTest]
    public IEnumerator PoliceHudShowsTargetRadioProgressAndGoal()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartMission(PolicePursuit.Gameplay.Mission.Create(PolicePursuit.Gameplay.DowntownPursuit.MissionId,
            PolicePursuit.Gameplay.Mission.Role.Police));
        var world = game.World;
        var m = world.Mission;
        var ui = Object.FindFirstObjectByType<PolicePursuit.UI.GameUI>();
        yield return null;
        yield return null;
        Assert.AreSame(PolicePursuit.UI.UITheme.Police, ui.Theme);
        Assert.AreEqual("Respond to the alarm (green)", ui.ObjectiveText.text);
        Assert.That(ui.TimerText.text, Is.EqualTo("4:00").Or.EqualTo("3:59"), "the mission clock");
        Assert.IsTrue(ui.RadioPanel.activeSelf, "dispatch is talking");
        Assert.AreEqual("DISPATCH", ui.RadioWho.text);
        StringAssert.StartsWith("silent alarm", ui.RadioLine.text);
        Assert.AreEqual(1, ui.MapPadCount, "the store's pad is on the map");
        StringAssert.StartsWith("TARGET", ui.StatusText.text);
        StringAssert.Contains("STOPPED", ui.StatusText.text, "the getaway car waits");
        Assert.AreEqual(0, ui.StarsLit, "no wanted level when you are the police");
        Assert.AreEqual(0f, ui.ProgressFill.anchorMax.x, 0.01f);

        world.Car.Place(PolicePursuit.Gameplay.DowntownPursuit.ApproachFrom + Vector3.up * 0.6f, 0);
        for (float t = 0; t < 2 && m.Step == 0; t += Time.deltaTime) yield return null;
        yield return null;
        Assert.AreEqual(1f / 3, ui.ProgressFill.anchorMax.x, 0.02f, "one of three stages done");
        Assert.AreEqual(0, ui.MapPadCount, "no goal pad while chasing");
    }

    // GUI G2: running from the police shows them, the wanted stars and what is ahead.
    [UnityTest]
    public IEnumerator EscapeHudShowsPoliceStarsAndRoadblocks()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartMission(PolicePursuit.Gameplay.Mission.Create(PolicePursuit.Gameplay.DowntownPursuit.MissionId,
            PolicePursuit.Gameplay.Mission.Role.Prisoner));
        var world = game.World;
        var ui = Object.FindFirstObjectByType<PolicePursuit.UI.GameUI>();
        yield return null;
        Assert.AreSame(PolicePursuit.UI.UITheme.Escape, ui.Theme);
        StringAssert.StartsWith("POLICE", ui.StatusText.text);

        world.ChaseTime = 65;
        yield return null;
        Assert.AreEqual(world.Wanted, ui.StarsLit);
        Assert.AreEqual(3, ui.StarsLit, "65 s of chase: three stars");

        world.Car.Place(PolicePursuit.Gameplay.OpenWorld.Spawn, 0); // centre crossroads, facing north
        world.Block.Spawn(new Vector2Int(2, 3), new Vector2Int(2, 4)); // across the road ahead
        yield return null;
        yield return null;
        StringAssert.StartsWith("ROADBLOCK AHEAD", ui.AlertText.text);
        StringAssert.EndsWith("+ SPIKES", ui.AlertText.text, "with the strip it lays in front of it");
        Assert.IsTrue(ui.MapBlock.gameObject.activeSelf, "and on the map");

        world.Car.Place(PolicePursuit.Gameplay.DowntownPursuit.Yard + Vector3.up * 0.6f, 0);
        for (float t = 0; t < 2 && world.Mission.Step == 0; t += Time.deltaTime) yield return null;
        yield return null;
        Assert.GreaterOrEqual(ui.ProgressFill.anchorMax.x, 1f / 3 - 0.02f, "the bag is dropped: a third of the escape");
        game.StartFreeRoam();
        yield return null;
        Assert.AreSame(PolicePursuit.UI.UITheme.Roam, ui.Theme);
        Assert.IsFalse(ui.ProgressFill.parent.gameObject.activeSelf, "no mission progress in free roam");
    }

    // GUI G3: the on-foot HUD shows the weapon, the opponent near you, the punch chain and the guard.
    [UnityTest]
    public IEnumerator OnFootHudShowsWeaponOpponentComboAndGuard()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        var world = game.World;
        world.Police.Target = null;
        var ui = Object.FindFirstObjectByType<PolicePursuit.UI.GameUI>();
        Assert.IsTrue(world.ExitCar());
        yield return null;
        yield return null;
        Assert.AreEqual("PULSE PISTOL", ui.WeaponName.text);
        Assert.AreEqual("12 / 12", ui.WeaponAmmo.text);
        Assert.IsFalse(ui.OpponentCard.activeSelf, "nobody near the start");

        Assert.IsTrue(world.Shoot());
        yield return null;
        Assert.AreEqual("11 / 12", ui.WeaponAmmo.text);
        world.Gun.Reload();
        yield return null;
        yield return null;
        Assert.Greater(ui.ReloadFill.anchorMax.x, 0, "the reload bar fills");

        var suspect = world.Suspect;
        world.Walker.Place(suspect.transform.position - Vector3.forward * 4, 0);
        yield return null;
        yield return null;
        Assert.IsTrue(ui.OpponentCard.activeSelf, "the card shows for someone close");
        Assert.AreEqual("SUSPECT", ui.OpponentName.text);
        Assert.AreEqual("ARMED", ui.OpponentState.text);
        Assert.AreEqual(1f, ui.OpponentHealth.anchorMax.x, 0.01f);
        suspect.Health.TakeDamage(70);
        yield return null;
        Assert.AreEqual("HANDS UP", ui.OpponentState.text, "70 damage: they give up");
        Assert.AreEqual(suspect.Health.Current / suspect.Health.Max, ui.OpponentHealth.anchorMax.x, 0.01f);

        Assert.IsTrue(world.Melee.LightAttack());
        yield return null;
        Assert.AreEqual(1, ui.ComboLit, "first punch of a chain");
        for (float t = 0; t < 2 && world.Melee.Busy; t += Time.deltaTime) yield return null;
        // Hold the real BLOCK button (the HUD sets the block from it every frame).
        var blockButton = GameObject.Find("Button BLOCK");
        var touch = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        UnityEngine.EventSystems.ExecuteEvents.Execute(blockButton, touch, UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
        yield return null;
        yield return null;
        Assert.IsTrue(world.Melee.Blocking);
        Assert.IsTrue(ui.GuardLabel.activeSelf, "GUARD while blocking");
        UnityEngine.EventSystems.ExecuteEvents.Execute(blockButton, touch, UnityEngine.EventSystems.ExecuteEvents.pointerUpHandler);
        yield return null;
        yield return null;
        Assert.IsFalse(ui.GuardLabel.activeSelf, "and gone when let go");

        world.Walker.Place(world.Car.transform.position - world.Car.transform.right * 2, 0);
        yield return null;
        Assert.IsTrue(world.EnterCar());
        yield return null;
        Assert.IsFalse(ui.OpponentCard.activeSelf, "no opponent card while driving");
    }

    // GUI G3: the result screen shows the outcome, rewards and progression, and what a first win opened.
    [UnityTest]
    public IEnumerator ResultScreenShowsRewardsAndUnlock()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        var save = SaveData.Load(SaveData.DefaultPath);
        save.missionsWon.Clear();
        save.Save(SaveData.DefaultPath);
        var ui = Object.FindFirstObjectByType<PolicePursuit.UI.GameUI>();

        game.StartMission(PolicePursuit.Gameplay.Mission.Role.Prisoner);
        var world = game.World;
        world.Police.Target = null;
        yield return null;
        world.Car.Place(PolicePursuit.Gameplay.PrisonBreak.Garage + Vector3.up * 0.6f, 0);
        for (float t = 0; t < 2 && world.Mission.Step == 0; t += Time.deltaTime) yield return null;
        world.Police.Target = null;
        world.Walker.Place(PolicePursuit.Gameplay.PrisonBreak.Safehouse, 0);
        for (float t = 0; t < 2 && game.State != GameState.MissionResult; t += Time.unscaledDeltaTime) yield return null;
        Assert.AreEqual(GameState.MissionResult, game.State);
        Assert.AreEqual("MISSION COMPLETE", ui.ResultTitle.text);
        Assert.AreEqual("+500", ui.ResultReward.text);
        Assert.AreEqual("NEW MISSION UNLOCKED: DOWNTOWN PURSUIT", ui.ResultUnlock.text, "the first win opens Mission 2");
        Assert.IsNotNull(GameObject.Find("Button NEXT MISSION"));
        Assert.IsNull(GameObject.Find("Button From checkpoint"));

        game.StartMission(PolicePursuit.Gameplay.Mission.Role.Prisoner); // win it again: nothing new opens
        world.Police.Target = null;
        yield return null;
        world.Mission.End(PolicePursuit.Gameplay.Mission.Outcome.Busted);
        for (float t = 0; t < 2 && game.State != GameState.MissionResult; t += Time.unscaledDeltaTime) yield return null;
        Assert.AreEqual("MISSION FAILED", ui.ResultTitle.text);
        Assert.AreEqual("-", ui.ResultReward.text, "no reward for a failed attempt");
        Assert.AreEqual("", ui.ResultUnlock.text);
        Assert.IsNull(GameObject.Find("Button NEXT MISSION"));
        game.ToMenu();
    }

    // GUI G4: the garage shows the car in the 3D showroom, and upgrades and paint change the car you drive.
    [UnityTest]
    public IEnumerator GarageShowroomUpgradesAndPaint()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        var save = SaveData.Load(SaveData.DefaultPath);
        save.coins = 1000;
        save.selectedCar = "starter";
        save.upgrades.Clear();
        save.paints.Clear();
        save.Save(SaveData.DefaultPath);
        game.ApplySelectedCar();
        var ui = Object.FindFirstObjectByType<PolicePursuit.UI.GameUI>();
        // The showroom's camera is the first extra camera; newer editors' URP logs an editor-only shader error the first
        // time one renders (never in a build). Let that one through, fail on any other error.
        LogAssert.ignoreFailingMessages = true;
        var errors = new System.Collections.Generic.List<string>();
        Application.LogCallback watch = (message, stack, type) =>
        {
            if ((type == LogType.Error || type == LogType.Exception) && !message.Contains(".urtshader")) errors.Add(message);
        };
        Application.logMessageReceived += watch;
        try
        {
            GameObject.Find("Button GARAGE").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;
            Assert.IsTrue(ui.Showroom.gameObject.activeSelf, "the showroom runs while the garage is open");
            Assert.AreSame(ui.Showroom.Texture, GameObject.Find("Showroom view").GetComponent<UnityEngine.UI.RawImage>().texture);
            Assert.AreEqual("NEON RUNNER", ui.GarageName.text);
            Assert.AreEqual("SELECTED", ui.GarageStatus.text);
            Assert.AreEqual("108 km/h", ui.StatValues[0].text);
            Assert.AreEqual("+300", ui.UpgradeLabels[0].text);

            float yaw = ui.Showroom.Yaw;
            ui.Showroom.Turn(40);
            yield return null;
            Assert.AreEqual(yaw + 40, ui.Showroom.Yaw, 1, "dragging turns the car");

            ui.BuyUpgrade(Upgrade.Engine);
            Assert.AreEqual(700, SaveData.Load(SaveData.DefaultPath).coins);
            Assert.AreEqual("111 km/h", ui.StatValues[0].text, "30 m/s +3%");
            Assert.AreEqual(30 * 1.03f, game.Player.TopSpeed, 0.001f, "the car you drive is upgraded");
            Assert.AreEqual("+700", ui.UpgradeLabels[0].text);

            ui.SetPaint(1);
            Assert.AreEqual(PolicePursuit.Gameplay.Shapes.Hex(Upgrades.Paints[0]), ui.Showroom.Paint);
            Assert.AreEqual(Upgrades.Paints[0], game.Player.Spec.Color, "and repainted");

            ui.ShowCar(1); // Alley Cat, locked
            StringAssert.StartsWith("LOCKED", ui.GarageStatus.text);
            Assert.IsFalse(ui.UpgradeButtons[0].interactable, "no upgrades on a locked car");
            Assert.IsFalse(ui.PaintChips[1].interactable, "no paint either");
            Assert.AreEqual(PolicePursuit.Gameplay.Shapes.Hex(CarList.Get("hatch").Color), ui.Showroom.Paint);

            game.ToMenu();
            Assert.IsFalse(ui.Showroom.gameObject.activeSelf, "and switched off with the garage");
            CollectionAssert.IsEmpty(errors, "no other errors");
        }
        finally
        {
            Application.logMessageReceived -= watch;
            LogAssert.ignoreFailingMessages = false;
            var clean = SaveData.Load(SaveData.DefaultPath);
            clean.upgrades.Clear();
            clean.paints.Clear();
            clean.Save(SaveData.DefaultPath);
            game.ApplySelectedCar();
        }
    }

    // GUI G5: the splash, logo and loading screens play over a paused game, build the city, then hand over; a tap skips.
    [UnityTest]
    public IEnumerator IntroPlaysBuildsTheCityAndHandsOver()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        var ui = Object.FindFirstObjectByType<PolicePursuit.UI.GameUI>();
        ui.PlayIntro();
        Assert.AreEqual(PolicePursuit.UI.GameUI.IntroPhase.Splash, ui.Intro);
        Assert.IsNotNull(GameObject.Find("Intro"));
        yield return null;
        Assert.AreEqual(1f, GameObject.Find("Intro").GetComponent<CanvasGroup>().alpha, "the intro is visible, not see-through");
        // What the device autotest waits for before its splash screenshot: the splash has faded in.
        while (ui.Intro == PolicePursuit.UI.GameUI.IntroPhase.Splash && ui.PhaseTime < PolicePursuit.UI.GameUI.FadeFor + 0.1f) yield return null;
        Assert.AreEqual(PolicePursuit.UI.GameUI.IntroPhase.Splash, ui.Intro);
        Assert.AreEqual(1f, GameObject.Find("Splash").GetComponent<CanvasGroup>().alpha, 0.01f, "the splash has faded in");
        var seen = new System.Collections.Generic.HashSet<PolicePursuit.UI.GameUI.IntroPhase>();
        for (float t = 0; t < 10 && ui.Intro != PolicePursuit.UI.GameUI.IntroPhase.Done; t += Time.unscaledDeltaTime)
        {
            seen.Add(ui.Intro);
            yield return null;
        }
        Assert.AreEqual(PolicePursuit.UI.GameUI.IntroPhase.Done, ui.Intro);
        Assert.IsTrue(seen.Contains(PolicePursuit.UI.GameUI.IntroPhase.Logo), "the logo shows between the splash and loading");
        Assert.AreEqual(1f, ui.LoadProgress);
        Assert.AreEqual("READY", ui.LoadStage.text);
        Assert.IsNotNull(game.World, "the city is built during loading");
        Assert.IsNull(GameObject.Find("Intro"), "and the intro is gone");
        Assert.AreEqual(GameState.Menu, game.State, "it does not change what the game shows");
        Assert.AreEqual(1f, Time.timeScale);

        ui.PlayIntro();
        yield return null;
        GameObject.Find("Intro").GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); // a tap
        for (float t = 0; t < 2 && ui.Intro != PolicePursuit.UI.GameUI.IntroPhase.Done; t += Time.unscaledDeltaTime) yield return null;
        Assert.AreEqual(PolicePursuit.UI.GameUI.IntroPhase.Done, ui.Intro, "a tap skips ahead");
    }

    // Coins the career paid since `before`: ranks and achievements reached during the test.
    static int CareerPaid(SaveData before)
    {
        var now = SaveData.Load(SaveData.DefaultPath);
        int paid = 0;
        foreach (var a in Career.All)
            if (now.achievements.Contains(a.Id) && !before.achievements.Contains(a.Id)) paid += a.Coins;
        for (int r = before.rankPaid + 1; r <= now.rankPaid; r++) paid += Career.RankReward(r);
        if (now.daily != null)
            foreach (var id in now.daily.paid)
                if (before.daily == null || before.daily.day != now.daily.day || !before.daily.paid.Contains(id))
                    paid += Daily.Find(id).Coins;
        return paid;
    }

    // Career, profile and achievements: the menu opens them, they show the saved progress, and play in the city is
    // counted, paid (rank and achievements, once) and announced.
    [UnityTest]
    public IEnumerator CareerProfileAndAchievementsFollowPlay()
    {
        yield return null;
        var game = GameManager.Instance;
        var start = new SaveData { tutorialDone = true, adConsent = -1, arrests = 3, distanceM = 12345, runs = 4, nearMisses = 7 };
        start.missionsWon.Add("midnight_prison_break_police");
        Daily.Roll(start, Daily.Today); // today's challenges already paid, so the sums below do not depend on the date
        foreach (var c in Daily.Pool) start.daily.paid.Add(c.Id);
        start.Save(SaveData.DefaultPath);
        game.ToMenu();
        var ui = Object.FindFirstObjectByType<PolicePursuit.UI.GameUI>();

        GameObject.Find("Button CAREER").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        Assert.AreEqual("RANK 2   CADET", ui.RankText.text, "123 + 35 + 150 + 200 = 508 XP");
        StringAssert.Contains("508 / 1,500 XP", ui.XpText.text);
        StringAssert.Contains("NEXT: PATROL OFFICER, 300 COINS", ui.XpText.text);
        StringAssert.Contains("POLICE  WON", ui.CareerMissions[0].text);
        StringAssert.Contains("PRISONER  -", ui.CareerMissions[0].text);
        StringAssert.Contains("POLICE  -", ui.CareerMissions[1].text, "mission 2 is open after mission 1's win");
        game.ToMenu();
        Assert.IsNull(GameObject.Find("Career"), "screens close when the game changes screen");

        GameObject.Find("Button PROFILE").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        Assert.AreEqual("GUEST", ui.ProfileName.text);
        StringAssert.Contains("Distance 12.3 km", ui.ProfileColumns[0].text);
        StringAssert.Contains("Runs 4", ui.ProfileColumns[0].text);
        StringAssert.Contains("Arrests 3", ui.ProfileColumns[1].text);
        StringAssert.Contains("Cars 1 of " + CarList.All.Length, ui.ProfileColumns[2].text);
        GameObject.Find("Button Achievements").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        Assert.AreEqual(12, ui.AchievementStates.Count);
        Assert.AreEqual("1 / 1", ui.AchievementStates[0].text, "First arrest: reached, not paid until the game pays it");
        Assert.AreEqual("10 / 10", ui.AchievementStates[2].text, "Road Warrior: 12.3 km shown capped at the goal");
        Assert.AreEqual("12 / 100", ui.AchievementStates[3].text, "Long Haul: whole km only");

        // Losing the police in the city counts an escape, then pays what is due: Cadet, First Arrest, Road Warrior,
        // Clean Getaway.
        game.StartFreeRoam();
        yield return null;
        game.World.ShakeOff();
        var save = SaveData.Load(SaveData.DefaultPath);
        Assert.AreEqual(1, save.escapes);
        Assert.AreEqual(1, save.rankPaid);
        CollectionAssert.AreEquivalent(new[] { "first_arrest", "road_warrior", "clean_getaway" }, save.achievements);
        Assert.AreEqual(200 + 100 + 200 + 100, save.coins);
        Assert.IsTrue(ui.ToastText.gameObject.activeInHierarchy, "announced");
        StringAssert.StartsWith("RANK UP: CADET", ui.ToastText.text);
        game.World.ShakeOff();
        Assert.AreEqual(600, SaveData.Load(SaveData.DefaultPath).coins, "nothing is paid twice");

        // Time in the city is saved when you leave it (here: pause).
        yield return new WaitForSeconds(0.5f);
        game.Pause();
        Assert.Greater(SaveData.Load(SaveData.DefaultPath).cityTimeS, 0.3);
        game.ToMenu();
        GameObject.Find("Button CAREER").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        StringAssert.Contains("608 / 1,500 XP", ui.XpText.text, "+50 for each of the two escapes");
        StringAssert.Contains("ROBBER  -", ui.CareerMissions[1].text, "each mission names its own sides");

        GameObject.Find("Button Daily").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        Assert.IsNotNull(GameObject.Find("Daily challenges"));
        var today = Daily.For(Daily.Today);
        for (int i = 0; i < Daily.PerDay; i++)
        {
            Assert.AreEqual(today[i].Goal.ToUpperInvariant(), ui.DailyGoals[2 * i].text);
            Assert.AreEqual("DONE", ui.DailyStates[i].text, "marked paid at the start of this test");
        }
        StringAssert.StartsWith("NEW CHALLENGES IN ", ui.DailyRenews.text);
        game.ToMenu();
        Assert.IsNull(GameObject.Find("Daily challenges"), "closes with the other career screens");
    }

    // GUI G5: the tabbed settings save at once and change the game: driving view, look sensitivity, reduced motion.
    [UnityTest]
    public IEnumerator SettingsTabsSaveAndApply()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        var ui = Object.FindFirstObjectByType<PolicePursuit.UI.GameUI>();
        var before = SaveData.Load(SaveData.DefaultPath);
        try
        {
            GameObject.Find("Button SETTINGS").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.IsNotNull(GameObject.Find("Settings"));
            Assert.AreEqual(6, PolicePursuit.UI.GameUI.TabNames.Length);
            ui.ShowTab(3); // camera
            Assert.IsNotNull(GameObject.Find("CAMERA page"));
            Assert.IsNull(GameObject.Find("GRAPHICS page"), "one tab at a time");
            StringAssert.StartsWith("Driving view: Chase", ui.CameraViewButton.text);
            ui.CameraViewButton.transform.parent.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            StringAssert.StartsWith("Driving view: Far", ui.CameraViewButton.text);
            Assert.AreEqual(1, SaveData.Load(SaveData.DefaultPath).cameraView, "saved at once");
            ui.LookSlider.value = 1.8f;
            Assert.AreEqual(1.8f, SaveData.Load(SaveData.DefaultPath).lookSensitivity, 0.001f);

            ui.ShowTab(4); // accessibility
            ui.ReducedMotionButton.transform.parent.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.IsTrue(PolicePursuit.UI.Style.ReducedMotion);
            StringAssert.EndsWith("On", ui.ReducedMotionButton.text);

            game.StartFreeRoam();
            yield return null;
            Assert.AreEqual(PolicePursuit.Gameplay.OpenWorld.View.Far, game.World.CameraView, "a drive starts in the chosen view");
            game.Pause();
            yield return null;
            Assert.AreEqual(1f, GameObject.Find("Pause").GetComponent<CanvasGroup>().alpha, "no fade with reduced motion");
            game.Resume();
        }
        finally
        {
            before.Save(SaveData.DefaultPath);
            game.ApplySettings(before);
            game.ToMenu();
        }
    }

    [UnityTest]
    public IEnumerator HudBarsAndMiniMapFollowTheGame()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        yield return null;
        yield return null;
        var world = game.World;
        world.Police.Target = null;
        var ui = Object.FindFirstObjectByType<PolicePursuit.UI.GameUI>();

        // Driving: the car's condition shows; health and stamina do not.
        Assert.IsTrue(ui.CarFill.parent.gameObject.activeInHierarchy, "car bar while driving");
        Assert.IsFalse(ui.HealthFill.parent.gameObject.activeInHierarchy);
        Assert.AreEqual(1f, ui.CarFill.anchorMax.x, 0.01f, "a fresh car is full");

        // The map dots follow you and the police; no escapee outside a mission.
        Assert.AreEqual(PolicePursuit.UI.GameUI.MapPoint(world, world.Car.transform.position), ui.MapPlayer.anchoredPosition);
        Assert.Less(ui.MapPlayer.anchoredPosition.magnitude, PolicePursuit.UI.GameUI.MapSize, "on the map");
        Assert.IsTrue(ui.MapPolice.gameObject.activeSelf);
        Assert.AreEqual(PolicePursuit.UI.GameUI.MapPoint(world, world.Police.transform.position).x, ui.MapPolice.anchoredPosition.x, 0.01f);
        Assert.IsFalse(ui.MapFleer.gameObject.activeSelf, "no escapee in free roam");
        var before = ui.MapPlayer.anchoredPosition;
        yield return Drive(world.Car, 1, 1.5f);
        Assert.Greater(Vector2.Distance(before, ui.MapPlayer.anchoredPosition), 1, "your dot moves as you drive");

        // On foot: health and stamina show, and drop when hurt or tired.
        for (float t = 0; t < 6 && world.Car.Speed > 0.5f; t += Time.deltaTime) { world.Car.Pedal = -1; yield return null; }
        world.Car.Pedal = 0; // held longer, the brake would reverse
        for (int i = 0; i < 10; i++) yield return null;
        Assert.IsTrue(world.ExitCar());
        yield return null;
        Assert.IsTrue(ui.HealthFill.parent.gameObject.activeInHierarchy, "health bar on foot");
        Assert.IsFalse(ui.CarFill.parent.gameObject.activeInHierarchy);
        world.PlayerHealth.TakeDamage(world.PlayerHealth.Max / 2);
        yield return null;
        Assert.AreEqual(0.5f, ui.HealthFill.anchorMax.x, 0.02f, "half health, half a bar");

        game.StartMission(PolicePursuit.Gameplay.Mission.Role.Police);
        yield return null;
        yield return null;
        Assert.IsTrue(ui.MapFleer.gameObject.activeSelf, "the escapee shows on the map in the mission");
    }

    [UnityTest]
    public IEnumerator LeftHandedAndLargerButtonsKeepTheirGaps()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        yield return null;
        void SetLayout(bool left, float scale)
        {
            var s = SaveData.Load(SaveData.DefaultPath);
            s.leftHanded = left;
            s.buttonScale = scale;
            s.Save(SaveData.DefaultPath);
            game.ApplySettings(s);
        }
        RectTransform Find(string name)
        {
            foreach (var r in GameObject.Find("RoamHud").GetComponentsInChildren<RectTransform>(true)) if (r.name == name) return r;
            return null;
        }
        var fire = Find("Button FIRE");
        var stick = Find("Stick");
        try
        {
            SetLayout(true, 1.25f);
            yield return null;
            yield return null;
            Assert.AreEqual(0f, fire.anchorMin.x, "FIRE moves to the left side");
            Assert.Greater(fire.anchoredPosition.x, 0, "measured in from the left edge");
            Assert.AreEqual(1f, stick.anchorMin.x, "the stick moves to the right side");
            Assert.AreEqual(1.25f, fire.localScale.x, 0.001f, "buttons 25% bigger");

            // Gaps scale with the buttons: every on-foot button still at least 20 x 1.25 apart.
            var rects = new System.Collections.Generic.List<(string, Rect)>();
            foreach (var r in Find("Foot").GetComponentsInChildren<RectTransform>(true))
                if (r.name.StartsWith("Button ") && r.anchorMin == Vector2.zero)
                    rects.Add((r.name, new Rect(r.anchoredPosition, r.sizeDelta * r.localScale.x)));
            Assert.AreEqual(8, rects.Count, "all eight on-foot buttons are bottom-left now");
            for (int i = 0; i < rects.Count; i++)
                for (int j = i + 1; j < rects.Count; j++)
                {
                    var (an, a) = rects[i];
                    var (bn, b) = rects[j];
                    float gap = Mathf.Max(Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax), Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax));
                    Assert.GreaterOrEqual(gap, 24.9f, $"{an} and {bn} are too close");
                }
        }
        finally { SetLayout(false, 1); }
        yield return null;
        yield return null;
        Assert.AreEqual(1f, fire.anchorMin.x, "back on the right");
        Assert.AreEqual(1f, fire.localScale.x, 0.001f);
    }

    [UnityTest]
    public IEnumerator PlayerStateMachineFollowsThePlay()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        yield return null;
        var world = game.World;
        world.Police.Target = null;
        var states = world.States;
        var seen = new System.Collections.Generic.List<PolicePursuit.Gameplay.PlayerState>();
        states.Changed += (from, to) => seen.Add(to);
        Assert.AreEqual(PolicePursuit.Gameplay.PlayerState.Driving, states.State);

        Assert.IsTrue(world.ExitCar());
        Assert.AreEqual(PolicePursuit.Gameplay.PlayerState.OnFoot, states.State);
        Assert.Contains(PolicePursuit.Gameplay.PlayerState.ExitingVehicle, seen, "got out through ExitingVehicle");
        Assert.IsTrue(world.OnFoot && world.Walker.gameObject.activeSelf, "the walker and the state agree");

        Assert.IsTrue(world.Shoot());
        yield return null;
        Assert.AreEqual(PolicePursuit.Gameplay.PlayerState.RangedCombat, states.State, "a shot is ranged combat");
        for (float t = 0; t < PolicePursuit.Gameplay.OpenWorld.ShootingFor + 0.5f && world.Gun.Reloading == false && states.State != PolicePursuit.Gameplay.PlayerState.OnFoot; t += Time.deltaTime) yield return null;
        for (float t = 0; t < 5 && states.State != PolicePursuit.Gameplay.PlayerState.OnFoot; t += Time.deltaTime) yield return null;
        Assert.AreEqual(PolicePursuit.Gameplay.PlayerState.OnFoot, states.State, "back to on foot after a moment");

        Assert.IsTrue(world.Melee.LightAttack());
        yield return null;
        Assert.AreEqual(PolicePursuit.Gameplay.PlayerState.MeleeCombat, states.State, "a punch is melee combat");
        Assert.IsFalse(world.CanEnter, "no getting in mid-strike");
        for (float t = 0; t < 5 && states.State != PolicePursuit.Gameplay.PlayerState.OnFoot; t += Time.deltaTime) yield return null;
        world.Walker.Place(world.Car.transform.position - world.Car.transform.right * 2f, 0);
        yield return null;
        Assert.IsTrue(world.EnterCar());
        Assert.AreEqual(PolicePursuit.Gameplay.PlayerState.Driving, states.State);
        Assert.Contains(PolicePursuit.Gameplay.PlayerState.EnteringVehicle, seen, "got in through EnteringVehicle");
        Assert.IsFalse(world.Walker.gameObject.activeSelf);

        // A mission bust is an end: nothing moves on until a retry.
        game.StartMission(PolicePursuit.Gameplay.Mission.Role.Prisoner);
        yield return null;
        world = game.World;
        Assert.AreEqual(PolicePursuit.Gameplay.PlayerState.Driving, world.States.State, "a mission starts in the car");
        world.Mission.End(PolicePursuit.Gameplay.Mission.Outcome.Busted);
        for (int i = 0; i < 3; i++) yield return null;
        Assert.AreEqual(PolicePursuit.Gameplay.PlayerState.Captured, world.States.State);
        Assert.IsFalse(world.ExitCar(), "no getting out once captured");
        world.ResetCar();
        Assert.AreEqual(PolicePursuit.Gameplay.PlayerState.Driving, world.States.State, "a fresh start");
    }

    [UnityTest]
    public IEnumerator PropsAndParkedCarsDropDetailWithDistance()
    {
        yield return null;
        var game = GameManager.Instance;
        game.ToMenu();
        game.StartFreeRoam();
        yield return null;
        int groups = 0;
        foreach (Transform t in game.World.transform)
        {
            if (t.name != PolicePursuit.Gameplay.OpenWorld.PropName && t.name != PolicePursuit.Gameplay.OpenWorld.ParkedCarName) continue;
            var group = t.GetComponent<LODGroup>();
            Assert.IsNotNull(group, $"{t.name} has a LOD group");
            var lods = group.GetLODs();
            Assert.AreEqual(2, lods.Length, "full model, then the low copy, then nothing");
            Assert.AreEqual(PolicePursuit.Gameplay.OpenWorld.LodCull, lods[1].screenRelativeTransitionHeight, 1e-4f, "culled when tiny");
            int Triangles(LOD lod)
            {
                int n = 0;
                foreach (var r in lod.renderers)
                {
                    var mesh = r.GetComponent<MeshFilter>().sharedMesh; // not readable: count indices, not triangles
                    for (int s = 0; s < mesh.subMeshCount; s++) n += (int)mesh.GetIndexCount(s) / 3;
                }
                return n;
            }
            Assert.Less(Triangles(lods[1]), Triangles(lods[0]) / 2, "the far copy is much lighter");
            groups++;
        }
        Assert.AreEqual(24, groups, "16 props and 8 parked cars");
    }

    [UnityTest]
    public IEnumerator MotionBlurOnlyWhenTurnedOn()
    {
        yield return null;
        var game = GameManager.Instance;
        void SetBlur(bool on)
        {
            var s = SaveData.Load(SaveData.DefaultPath);
            s.motionBlur = on;
            s.Save(SaveData.DefaultPath);
            game.ApplySettings(s);
        }
        var preset = game.Preset;
        try
        {
            GraphicsPresets.Apply(GfxPreset.High);
            SetBlur(false);
            Assert.IsFalse(PolicePursuit.Gameplay.NightLook.MotionBlurOn, "off by default, even on High");
            SetBlur(true);
            Assert.IsTrue(PolicePursuit.Gameplay.NightLook.MotionBlurOn, "on when the player wants it");
            GraphicsPresets.Apply(GfxPreset.Medium);
            Assert.IsFalse(PolicePursuit.Gameplay.NightLook.MotionBlurOn, "never below High");
        }
        finally
        {
            SetBlur(false);
            GraphicsPresets.Apply(preset);
        }
        yield return null;
    }
}
