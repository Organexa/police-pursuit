using System;
using System.IO;
using NUnit.Framework;
using PolicePursuit.Core;
using PolicePursuit.Gameplay;
using UnityEngine;

public class CoreTests
{
    [Serializable]
    class ScoreCase
    {
        public double distance_m;
        public int near_misses;
        public double duration_s;
        public int max_wanted;
        public long expected;
    }

    [Serializable]
    class ScoreCases { public ScoreCase[] cases; }

    [Test]
    public void ScoreMatchesSharedCases()
    {
        // The same file the server tests read, outside the Unity project.
        var path = Path.Combine(Application.dataPath, "../../shared/score_cases.json");
        var data = JsonUtility.FromJson<ScoreCases>(File.ReadAllText(path));
        Assert.IsNotEmpty(data.cases);
        foreach (var c in data.cases)
            Assert.AreEqual(c.expected,
                ScoreFormula.Compute(c.distance_m, c.near_misses, c.duration_s, c.max_wanted),
                $"distance {c.distance_m}, near {c.near_misses}, duration {c.duration_s}, wanted {c.max_wanted}");
    }

    [TestCase(0, 1)]
    [TestCase(29.9, 1)]
    [TestCase(30, 2)]
    [TestCase(120, 5)]
    [TestCase(3600, 5)]
    public void WantedRisesEvery30Seconds(double seconds, int expected) =>
        Assert.AreEqual(expected, WantedLevel.ForDuration(seconds));

    // Motion blur is off unless the player turns it on, and then only on High and Ultra (master prompt section 5).
    [TestCase(GfxPreset.Low, false, false, false)]
    [TestCase(GfxPreset.Low, true, false, false)]
    [TestCase(GfxPreset.Medium, true, true, false)]
    [TestCase(GfxPreset.High, false, true, false)]
    [TestCase(GfxPreset.High, true, true, true)]
    [TestCase(GfxPreset.Ultra, false, true, false)]
    [TestCase(GfxPreset.Ultra, true, true, true)]
    public void EffectsFollowThePresetAndTheBlurSetting(GfxPreset preset, bool blurWanted, bool bloom, bool blur) =>
        Assert.AreEqual((bloom, blur), PolicePursuit.Gameplay.NightLook.Effects(preset, blurWanted));

    [Test]
    public void UltraAddsCarsAndSmoothingAndIsNeverPickedForYou()
    {
        Assert.Greater(GraphicsPresets.MaxCars(GfxPreset.Ultra), GraphicsPresets.MaxCars(GfxPreset.High));
        Assert.Greater(GraphicsPresets.Msaa(GfxPreset.Ultra), GraphicsPresets.Msaa(GfxPreset.High));
        Assert.AreEqual(GraphicsPresets.Msaa(GfxPreset.High), 2, "the other presets keep the old smoothing");
        Assert.AreEqual(GfxPreset.High, GraphicsPresets.Pick(65536, 16384), "even a huge phone gets High until measured");
    }

    [TestCase(2048, 2048, GfxPreset.Low)]
    [TestCase(8192, 512, GfxPreset.Low)]
    [TestCase(4096, 2048, GfxPreset.Medium)]
    [TestCase(8192, 4096, GfxPreset.High)]
    public void PresetFollowsMemory(int systemMb, int graphicsMb, GfxPreset expected) =>
        Assert.AreEqual(expected, GraphicsPresets.Pick(systemMb, graphicsMb));

    [Test]
    public void TutorialFlagSavesAndLoads()
    {
        var path = Path.Combine(Application.temporaryCachePath, "save_test.json");
        File.Delete(path);
        Assert.IsFalse(SaveData.Load(path).tutorialDone);

        new SaveData { tutorialDone = true }.Save(path);
        Assert.IsTrue(SaveData.Load(path).tutorialDone);

        new SaveData().Save(path); // overwrite path
        Assert.IsFalse(SaveData.Load(path).tutorialDone);
        File.Delete(path);
    }

    [Test]
    public void CarUnlockNeedsEnoughCoins()
    {
        var car = CarList.Get("hatch");
        var save = new SaveData { coins = car.Price - 1 };
        Assert.IsFalse(save.TryUnlock(car));
        Assert.IsFalse(save.Select(car));
        Assert.AreEqual(car.Price - 1, save.coins);

        save.coins = car.Price;
        Assert.IsTrue(save.TryUnlock(car));
        Assert.AreEqual(0, save.coins);
        Assert.IsTrue(save.Select(car));
        Assert.IsFalse(save.TryUnlock(car)); // never charged twice

        var premium = CarList.Get("phantom");
        save.coins = 1000000;
        Assert.IsFalse(save.TryUnlock(premium));
    }

    [System.Serializable]
    class CarRow { public string id, name, color; public float top_speed_mps, handling, armor; public int price; public bool premium; }

    [System.Serializable]
    class CarFile { public CarRow[] cars; public UpgradeRow upgrades; }

    [System.Serializable]
    class UpgradeRow { public int max_level; public int[] prices; public float engine_step, handling_step, armor_step, armor_max; }

    [Test]
    public void UpgradesMatchSharedFile()
    {
        var path = Path.Combine(Application.dataPath, "../../shared/cars.json");
        var u = JsonUtility.FromJson<CarFile>(File.ReadAllText(path)).upgrades;
        Assert.AreEqual(Upgrades.MaxLevel, u.max_level);
        CollectionAssert.AreEqual(Upgrades.Prices, u.prices);
        Assert.AreEqual(Upgrades.EngineStep, u.engine_step);
        Assert.AreEqual(Upgrades.HandlingStep, u.handling_step);
        Assert.AreEqual(Upgrades.ArmorStep, u.armor_step);
        Assert.AreEqual(Upgrades.ArmorMax, u.armor_max);
    }

    [Test]
    public void UpgradesCostCoinsStopAtTheTopAndChangeTheCar()
    {
        var starter = CarList.All[0];
        var hatch = CarList.Get("hatch");
        var save = new SaveData { coins = 3000 };
        Assert.IsFalse(save.TryUpgrade(hatch, Upgrade.Engine), "not on a car you do not own");
        for (int i = 0; i < Upgrades.MaxLevel; i++) Assert.IsTrue(save.TryUpgrade(starter, Upgrade.Engine));
        Assert.AreEqual(3000 - 300 - 700 - 1500, save.coins);
        Assert.AreEqual(3, save.Level(starter, Upgrade.Engine));
        Assert.IsFalse(save.TryUpgrade(starter, Upgrade.Engine), "never past the top");
        save.coins = 299;
        Assert.IsFalse(save.TryUpgrade(starter, Upgrade.Handling), "299 coins: one short of the first level");
        Assert.AreEqual(299, save.coins, "and nothing taken");
        save.coins = 1000;
        Assert.IsTrue(save.TryUpgrade(starter, Upgrade.Armor));
        var driven = save.Driven(starter);
        Assert.AreEqual(30 * 1.09f, driven.TopSpeed, 0.001f);
        Assert.AreEqual(starter.Handling, driven.Handling, 0.001f);
        Assert.AreEqual(0.05f, driven.Armor, 0.001f);
        Assert.AreEqual(30f, starter.TopSpeed, "the list's car is untouched");
        var heavy = Upgrades.Apply(CarList.Get("tank"), new CarUpgrades { armor = 3 }, 0);
        Assert.AreEqual(Upgrades.ArmorMax, heavy.Armor, 0.001f, "armour is capped");
        Assert.AreEqual(0, Upgrades.NextPrice(3));
    }

    [Test]
    public void PaintIsFreeOnOwnedCarsAndSavesMergeTheHigherLevel()
    {
        var starter = CarList.All[0];
        var save = new SaveData();
        Assert.AreEqual(starter.Color, save.PaintFor(starter));
        Assert.IsFalse(save.SetPaint(starter, 0x123456), "only the paint list");
        Assert.IsFalse(save.SetPaint(CarList.Get("hatch"), Upgrades.Paints[0]), "only owned cars");
        Assert.IsTrue(save.SetPaint(starter, Upgrades.Paints[0]));
        Assert.AreEqual(Upgrades.Paints[0], save.Driven(starter).Color);
        Assert.IsTrue(save.SetPaint(starter, starter.Color));
        Assert.AreEqual(0, save.paints.Count, "back to its own colour: nothing stored");

        save.upgrades.Add(new CarUpgrades { car = "starter", engine = 2, handling = 0, armor = 1 });
        save.paints.Add(new CarPaint { car = "starter", color = Upgrades.Paints[1] });
        var cloud = new SaveData();
        cloud.upgrades.Add(new CarUpgrades { car = "starter", engine = 1, handling = 3, armor = 1 });
        cloud.upgrades.Add(new CarUpgrades { car = "hatch", engine = 1 });
        cloud.paints.Add(new CarPaint { car = "starter", color = Upgrades.Paints[2] });
        cloud.paints.Add(new CarPaint { car = "hatch", color = Upgrades.Paints[3] });
        save.Merge(cloud);
        Assert.AreEqual(2, save.Level(starter, Upgrade.Engine));
        Assert.AreEqual(3, save.Level(starter, Upgrade.Handling));
        Assert.AreEqual(1, save.Level(CarList.Get("hatch"), Upgrade.Engine));
        Assert.AreEqual(Upgrades.Paints[1], save.PaintFor(starter), "this phone's paint stays");
        Assert.AreEqual(Upgrades.Paints[3], save.PaintFor(CarList.Get("hatch")), "the cloud's fills a gap");
        save.Merge(new SaveData { upgrades = null, paints = null });
        StringAssert.Contains("\"engine_level\":2", JsonUtility.ToJson(new QueuedRun { engine_level = 2 }), "runs tell the server the engine level");
    }

    [Test]
    public void CarListMatchesSharedFile()
    {
        var path = Path.Combine(Application.dataPath, "../../shared/cars.json");
        var rows = JsonUtility.FromJson<CarFile>(File.ReadAllText(path)).cars;
        Assert.AreEqual(CarList.All.Length, rows.Length);
        for (int i = 0; i < rows.Length; i++)
        {
            var car = CarList.All[i];
            Assert.AreEqual(rows[i].id, car.Id);
            Assert.AreEqual(rows[i].name, car.Name);
            Assert.AreEqual(rows[i].top_speed_mps, car.TopSpeed);
            Assert.AreEqual(rows[i].handling, car.Handling);
            Assert.AreEqual(rows[i].armor, car.Armor);
            Assert.AreEqual(rows[i].price, car.Price);
            Assert.AreEqual(rows[i].premium, car.Premium);
            Assert.AreEqual(System.Convert.ToInt32(rows[i].color, 16), car.Color);
        }
    }

    [Test]
    public void SettingsSaveAndLoad()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            File.WriteAllText(path, "{\"coins\":5}"); // save from before settings existed
            var data = SaveData.Load(path);
            Assert.AreEqual(1f, data.soundVolume);
            Assert.AreEqual(1f, data.tiltSensitivity);
            Assert.IsTrue(data.haptics);
            Assert.IsFalse(data.tiltControls);

            data.soundVolume = 0.25f;
            data.musicVolume = 0;
            data.tiltControls = true;
            data.haptics = false;
            Assert.IsTrue(data.Save(path));
            var loaded = SaveData.Load(path);
            Assert.AreEqual(0.25f, loaded.soundVolume);
            Assert.AreEqual(0f, loaded.musicVolume);
            Assert.IsTrue(loaded.tiltControls);
            Assert.IsFalse(loaded.haptics);
            Assert.AreEqual(5, loaded.coins);
        }
        finally { File.Delete(path); }

        Assert.AreEqual(0f, KeyInput.TiltSteer(0, 1));
        Assert.AreEqual(1f, KeyInput.TiltSteer(0.9f, 1));
        Assert.AreEqual(-1f, KeyInput.TiltSteer(-0.9f, 2));
    }

    [Test]
    public void CloudSaveMergeRules()
    {
        var local = new SaveData { coins = 10, bestScore = 900, soundVolume = 0.5f, selectedCar = "hatch" };
        local.unlockedCars.Add("hatch");
        var cloud = new SaveData { coins = 70, bestScore = 100, soundVolume = 1, selectedCar = "sport" };
        cloud.unlockedCars.AddRange(new[] { "hatch", "sport" });

        local.Merge(cloud);
        Assert.AreEqual(70, local.coins);
        Assert.AreEqual(900, local.bestScore);
        CollectionAssert.AreEquivalent(new[] { "hatch", "sport" }, local.unlockedCars);
        Assert.AreEqual(0.5f, local.soundVolume);
        Assert.AreEqual("hatch", local.selectedCar);

        Assert.IsTrue(CloudSave.TryParseRows("[]", out var none));
        Assert.IsNull(none);
        Assert.IsTrue(CloudSave.TryParseRows("[{\"data\":{\"coins\":5,\"bestScore\":6}}]", out var row));
        Assert.AreEqual(5, row.coins);
        Assert.AreEqual(6, row.bestScore);
        Assert.IsFalse(CloudSave.TryParseRows("{\"message\":\"error\"}", out _));
        Assert.IsFalse(CloudSave.TryParseRows("[oops", out _));
    }

    [Test]
    public void ScoreUploadAndLeaderboardReplies()
    {
        Assert.IsTrue(CloudSave.ScoreDone(200, "{\"ok\":true,\"score\":5}"));
        Assert.IsTrue(CloudSave.ScoreDone(400, "{\"ok\":false,\"reason\":\"too_far\"}"));
        Assert.IsFalse(CloudSave.ScoreDone(400, "{\"message\":\"gateway\"}"));
        Assert.IsFalse(CloudSave.ScoreDone(429, "{\"ok\":false,\"reason\":\"rate_limit\"}"));
        Assert.IsFalse(CloudSave.ScoreDone(200, "<html>"));
        Assert.IsFalse(CloudSave.ScoreDone(0, ""));

        Assert.AreEqual("1.  A B   90\n2.  C   5", Leaderboard.Format(
            "[{\"rank\":1,\"display_name\":\"A\\nB\",\"score\":90},{\"rank\":2,\"display_name\":\"C\",\"score\":5}]"));
        Assert.AreEqual("No scores yet", Leaderboard.Format("[]"));
        Assert.IsNull(Leaderboard.Format("{\"message\":\"error\"}"));
        Assert.IsNull(Leaderboard.Format(null));
        Assert.AreEqual("Your rank: #7", Leaderboard.FormatRank("7"));
        Assert.AreEqual("No ranked run yet", Leaderboard.FormatRank("null"));
        Assert.IsNull(Leaderboard.FormatRank("{}"));
    }

    [Test]
    public void UpdateCheckComparesVersions()
    {
        Assert.AreEqual("com.policepursuit.game", UnityEditor.PlayerSettings.GetApplicationIdentifier(
            UnityEditor.Build.NamedBuildTarget.Android));
        Assert.IsFalse(UpdateCheck.Newer("1.0.0", "1.0")); // Unity's default version must not be blocked
        Assert.IsFalse(UpdateCheck.Newer("1.0", "1.0.0"));
        Assert.IsTrue(UpdateCheck.Newer("1.0.1", "1.0"));
        Assert.IsTrue(UpdateCheck.Newer("1.10.0", "1.9.3"));
        Assert.IsFalse(UpdateCheck.Newer("1.9.3", "1.10.0"));
        Assert.IsFalse(UpdateCheck.Newer("1.0.0", "1.0.0"));
        Assert.IsFalse(UpdateCheck.Newer("soon", "1.0.0"));
        Assert.IsFalse(UpdateCheck.Newer(null, "1.0.0"));

        const string row = "[{\"latest_version\":\"1.2.0\",\"critical_min_version\":\"1.1.0\",\"message\":null}]";
        Assert.AreEqual(UpdateLevel.Critical, UpdateCheck.Evaluate(row, "1.0.0", out var message));
        Assert.AreEqual("", message);
        Assert.AreEqual(UpdateLevel.Optional, UpdateCheck.Evaluate(row, "1.1.0", out _));
        Assert.AreEqual(UpdateLevel.None, UpdateCheck.Evaluate(row, "1.2.0", out _));
        Assert.AreEqual(UpdateLevel.None, UpdateCheck.Evaluate("[]", "1.0.0", out _));
        Assert.AreEqual(UpdateLevel.None, UpdateCheck.Evaluate("{\"message\":\"error\"}", "1.0.0", out _));
        Assert.AreEqual(UpdateLevel.None, UpdateCheck.Evaluate(null, "1.0.0", out _));
    }

    [Test]
    public void InterstitialAtMostOnceEveryThreeRuns()
    {
        Assert.IsFalse(Ads.InterstitialDue(1));
        Assert.IsFalse(Ads.InterstitialDue(2));
        Assert.IsTrue(Ads.InterstitialDue(3));
        Assert.IsTrue(Ads.InterstitialDue(9)); // no fill earlier: still due
    }

    [Test]
    public void PurchasesAreGrantedOnce()
    {
        var save = new SaveData { coins = 10 };
        Assert.IsTrue(Shop.Grant(save, "coins_small", "t1"));
        Assert.IsTrue(Shop.Grant(save, "coins_small", "t1")); // delivered again after a crash
        Assert.AreEqual(1010, save.coins);
        Assert.IsTrue(Shop.Grant(save, "coins_small", "t2"));
        Assert.AreEqual(2010, save.coins);

        Assert.IsTrue(Shop.Grant(save, Shop.RemoveAds, "t3"));
        Assert.IsTrue(save.adsRemoved);

        var premium = Array.Find(CarList.All, c => c.Premium);
        Assert.IsTrue(Shop.Grant(save, Shop.CarProduct(premium), "t4"));
        Assert.IsTrue(Shop.Grant(save, Shop.CarProduct(premium), "t4"));
        Assert.IsTrue(save.Owns(premium));
        Assert.AreEqual(1, save.unlockedCars.Count);

        Assert.IsFalse(Shop.Grant(save, "car_hatch", "t5")); // coin cars are not for sale
        Assert.IsFalse(Shop.Grant(save, "coins_huge", "t6"));
        Assert.IsFalse(Shop.Grant(save, "coins_small", ""));
        Assert.AreEqual(2010, save.coins);
    }

    [Test]
    public void SoundLoopsAndLevels()
    {
        // A loop that ends where it starts has no audible click.
        foreach (var wave in new Func<float, float>[] { Sound.Engine, Sound.Siren, Sound.Klaxon })
        {
            var samples = Sound.Samples(1f, wave);
            Assert.AreEqual(Sound.Rate, samples.Length);
            Assert.AreEqual(wave(0), wave(1), 0.01f);
            Assert.Greater(Array.FindAll(samples, s => Mathf.Abs(s) > 0.2f).Length, samples.Length / 4);
        }
        Assert.AreEqual(1f, Sound.SirenVolume(0));
        Assert.AreEqual(0.5f, Sound.SirenVolume(30), 0.001f);
        Assert.AreEqual(0f, Sound.SirenVolume(float.MaxValue));
        Assert.AreEqual(0.8f, Sound.EnginePitch(0, 30), 0.001f);
        Assert.AreEqual(2f, Sound.EnginePitch(39, 30), 0.001f); // boost does not go higher
    }

    [Test]
    public void MusicLayersFollowTheWantedLevel()
    {
        foreach (var wave in new Func<float, float>[] { Sound.Bass, Sound.Drums(), Sound.Lead })
        {
            var samples = Sound.Samples(Sound.MusicSeconds, wave);
            Assert.AreEqual(0f, samples[0], 0.01f); // quiet at both ends: no click when it loops
            Assert.AreEqual(0f, samples[samples.Length - 1], 0.05f);
            Assert.Greater(Array.FindAll(samples, s => Mathf.Abs(s) > 0.05f).Length, samples.Length / 20);
        }
        Assert.Greater(Sound.MusicGain(0, 1, false), 0); // the menu has the bass line
        Assert.AreEqual(0f, Sound.MusicGain(1, 5, false));
        Assert.AreEqual(0f, Sound.MusicGain(1, 1, true));
        Assert.Greater(Sound.MusicGain(1, 2, true), 0);
        Assert.AreEqual(0f, Sound.MusicGain(2, 2, true));
        Assert.Greater(Sound.MusicGain(2, 3, true), 0);
        Assert.Greater(Sound.MusicGain(2, 5, true), Sound.MusicGain(2, 3, true));
        Assert.Greater(Sound.StepLength(Walker.SprintSpeed), Sound.StepLength(Walker.WalkSpeed), "longer strides running");
    }

    [Test]
    public void ScoreQueueLimitAndRemove()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            var queue = ScoreQueue.Load(path);
            for (var i = 0; i <= ScoreQueue.Max; i++)
                queue.Add(new QueuedRun { distance_m = i, played_at = "run" + i });
            Assert.AreEqual(ScoreQueue.Max, queue.runs.Count);
            Assert.AreEqual("run1", queue.runs[0].played_at); // oldest dropped
            Assert.IsTrue(queue.Save(path));

            var loaded = ScoreQueue.Load(path);
            Assert.AreEqual(ScoreQueue.Max, loaded.runs.Count);
            loaded.Remove("run1");
            Assert.IsTrue(loaded.Save(path));
            var after = ScoreQueue.Load(path);
            Assert.AreEqual(ScoreQueue.Max - 1, after.runs.Count);
            Assert.AreEqual(2, after.runs[0].distance_m);
        }
        finally { File.Delete(path); }
        }

        [Test]
        public void AuthSessionParsesExpiresAndRoundTrips()
        {
            Assert.IsNull(AuthSession.Parse("{\"access_token\":\"a\"}", 1000));
            Assert.IsNull(AuthSession.Parse("not json", 1000));
            var session = AuthSession.Parse("{\"access_token\":\"a\",\"refresh_token\":\"r\",\"expires_in\":3600}", 1000);
            Assert.AreEqual(4600, session.expires_at);
            Assert.IsFalse(session.NeedsRefresh(4539));
            Assert.IsTrue(session.NeedsRefresh(4540));
            var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
            try
            {
                Assert.IsTrue(session.Save(path));
                Assert.IsTrue(session.Save(path)); // overwrite
                Assert.AreEqual("r", AuthSession.Load(path).refresh_token);
                Assert.AreEqual(4600, AuthSession.Load(path).expires_at);
            }
            finally { File.Delete(path); }
            Assert.IsTrue(AuthSession.IsRejected(400) && AuthSession.IsRejected(401) && AuthSession.IsRejected(403));
            Assert.IsFalse(AuthSession.IsRejected(0) || AuthSession.IsRejected(429) || AuthSession.IsRejected(500));
            Assert.AreEqual("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", Auth.HashNonce("abc"));
        }

    [Test]
    public void PoliceRouteFollowsTheRoadGrid()
    {
        Assert.AreEqual(new Vector2Int(2, 2), PoliceChase.Node(Vector3.zero));
        Assert.AreEqual(new Vector2Int(0, 4), PoliceChase.Node(new Vector3(-500, 0, 500))); // clamped to the grid
        Assert.AreEqual(Vector3.zero, PoliceChase.Centre(new Vector2Int(2, 2)));
        // Larger gap first, one crossroads at a time, never diagonal.
        Assert.AreEqual(new Vector2Int(1, 0), PoliceChase.Step(new Vector2Int(0, 0), new Vector2Int(3, 1)));
        Assert.AreEqual(new Vector2Int(0, 1), PoliceChase.Step(new Vector2Int(0, 0), new Vector2Int(1, 3)));
        Assert.AreEqual(new Vector2Int(2, 2), PoliceChase.Step(new Vector2Int(2, 2), new Vector2Int(2, 2)));
        var at = new Vector2Int(0, 0);
        for (int i = 0; i < 8; i++) at = PoliceChase.Step(at, new Vector2Int(4, 4));
        Assert.AreEqual(new Vector2Int(4, 4), at);
    }

    [Test]
    public void HealthGoesDownOnceAndRestores()
    {
        var go = new GameObject("health test");
        try
        {
            var h = go.AddComponent<Health>();
            int downs = 0;
            h.Downed += () => downs++;
            h.TakeDamage(-5);
            Assert.AreEqual(100, h.Current, "negative damage heals nothing");
            h.TakeDamage(60);
            Assert.AreEqual(40, h.Current);
            h.TakeDamage(60);
            h.TakeDamage(60);
            Assert.AreEqual(0, h.Current);
            Assert.IsTrue(h.Down);
            Assert.AreEqual(1, downs);
            h.Restore();
            Assert.IsFalse(h.Down);
            var gun = WeaponData.PlayerPistol();
            Assert.Greater(gun.magazine, 0);
            Assert.That(WeaponData.SuspectPistol().damage, Is.LessThan(gun.damage), "suspects hit softer than the player");
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    [Test]
    public void MissionsUnlockInStoryOrderAndRetryFromTheStart()
    {
        var none = new System.Collections.Generic.List<string>();
        Assert.IsTrue(Mission.Unlocked(PrisonBreak.MissionId, none));
        Assert.IsFalse(Mission.Unlocked(DowntownPursuit.MissionId, none));
        Assert.IsTrue(Mission.Unlocked(DowntownPursuit.MissionId, new System.Collections.Generic.List<string> { "midnight_prison_break_prisoner" }));
        Assert.IsFalse(Mission.Unlocked("no_such_mission", none));
        Assert.IsFalse(Mission.Unlocked(Handoff.MissionId, new System.Collections.Generic.List<string> { "midnight_prison_break_police" }));
        Assert.IsTrue(Mission.Unlocked(Handoff.MissionId, new System.Collections.Generic.List<string> { "downtown_pursuit_police" }), "Mission 3 opens after Mission 2");
        Assert.IsInstanceOf<Handoff>(Mission.Create(Handoff.MissionId, Mission.Role.Prisoner));
        Assert.AreEqual("Dealer", Mission.Create(Handoff.MissionId, Mission.Role.Police).SideName(Mission.Role.Prisoner));
        var m = Mission.Create(DowntownPursuit.MissionId, Mission.Role.Prisoner, 1, 42);
        Assert.IsInstanceOf<DowntownPursuit>(m);
        Assert.AreEqual("Robber", m.SideName(Mission.Role.Prisoner));
        Assert.AreEqual(1, m.Step);
        Assert.AreEqual(42f, m.Elapsed);
        var fresh = m.Again(false);
        Assert.AreEqual(0, fresh.Step);
        Assert.AreEqual(0, fresh.Elapsed);
        Assert.AreEqual(Mission.Role.Prisoner, fresh.Side);
        Assert.IsInstanceOf<PrisonBreak>(Mission.Create(PrisonBreak.MissionId, Mission.Role.Police));
    }

    [Test]
    public void MissionsWonMergeAndFleeingPicksTheFarRoad()
    {
        var local = new SaveData();
        local.missionsWon.Add("a");
        var cloud = new SaveData();
        cloud.missionsWon.AddRange(new[] { "a", "b" });
        local.Merge(cloud);
        CollectionAssert.AreEquivalent(new[] { "a", "b" }, local.missionsWon);
        local.Merge(new SaveData { missionsWon = null });
        Assert.AreEqual(2, local.missionsWon.Count);

        // Pursuer to the south: run north, never straight back the way it came.
        var pursuer = PoliceChase.Centre(new Vector2Int(2, 0));
        Assert.AreEqual(new Vector2Int(2, 3), FleeDriver.Choose(new Vector2Int(2, 2), new Vector2Int(2, 1), pursuer));
        Assert.AreNotEqual(new Vector2Int(2, 3), FleeDriver.Choose(new Vector2Int(2, 4), new Vector2Int(2, 3), pursuer));
        Assert.AreNotEqual(new Vector2Int(2, 5), FleeDriver.Choose(new Vector2Int(2, 4), new Vector2Int(2, 3), pursuer), "stays on the grid");
    }

    [Test]
    public void CivilCarsKeepRightAndTurnOnTheGrid()
    {
        // Northbound from the centre: lane 3.5 m to the right (east), clear of both crossroads and their crossings.
        Assert.AreEqual(new Vector3(3.5f, 0, CivilCar.NodeClear), CivilCar.LaneStart(new Vector2Int(2, 2), new Vector2Int(2, 3)));
        Assert.AreEqual(new Vector3(3.5f, 0, OpenWorld.Pitch - CivilCar.NodeClear), CivilCar.LaneEnd(new Vector2Int(2, 2), new Vector2Int(2, 3)));
        Assert.Greater(CivilCar.NodeClear - 2, OpenWorld.Pitch / 2 - Pedestrian.WalkHalf + 0.3f, "a car at the line stops short of the crossing");
        // Southbound on the same road uses the other lane.
        Assert.AreEqual(-3.5f, CivilCar.LaneStart(new Vector2Int(2, 3), new Vector2Int(2, 2)).x, 1e-4f);
        var random = new System.Random(1);
        for (int i = 0; i < 50; i++)
        {
            var at = new Vector2Int(random.Next(5), random.Next(5));
            var came = at + Vector2Int.down;
            var next = CivilCar.Next(at, came, random);
            Assert.AreNotEqual(came, next, "never straight back");
            Assert.AreEqual(1, Mathf.Abs(next.x - at.x) + Mathf.Abs(next.y - at.y), "one road at a time");
            Assert.That(next.x, Is.InRange(0, 4));
            Assert.That(next.y, Is.InRange(0, 4));
        }
    }

    [Test]
    public void PedestrianLoopGoesRoundTheBlock()
    {
        var c = new Vector3(10, 0, 20);
        Assert.AreEqual(c + new Vector3(-5, 0, -5), Pedestrian.Loop(c, 5, 0));
        Assert.AreEqual(c + new Vector3(5, 0, -5), Pedestrian.Loop(c, 5, 10));
        Assert.AreEqual(c + new Vector3(5, 0, 5), Pedestrian.Loop(c, 5, 20));
        Assert.AreEqual(c + new Vector3(-5, 0, 5), Pedestrian.Loop(c, 5, 30));
        Assert.AreEqual(Pedestrian.Loop(c, 5, 3), Pedestrian.Loop(c, 5, 43), "wraps round");
        Assert.AreEqual(Pedestrian.Loop(c, 5, 37), Pedestrian.Loop(c, 5, -3), "and backwards");
        // The walking line is on the pavement: outside the building, inside the kerb, clear of the traffic lanes.
        float buildingHalf = (OpenWorld.Pitch - OpenWorld.Road) / 2;
        Assert.That(Pedestrian.WalkHalf, Is.InRange(buildingHalf + 0.4f, buildingHalf + Pedestrian.Pavement - 0.4f));
        Assert.Greater(OpenWorld.Pitch / 2 - Pedestrian.WalkHalf - 0.3f, CivilCar.Lane + 0.9f, "a car in its lane never reaches the pavement");
    }

    [Test]
    public void TrafficLightsAlternateAndAmberLetsCloseCarsThrough()
    {
        var node = new Vector2Int(0, 0); // offset 0
        var north = new Vector2Int(0, 1); // arriving along the north-south road
        var east = new Vector2Int(1, 0);  // arriving along the east-west road
        Assert.AreEqual(0, TrafficLights.Offset(node));
        Assert.AreEqual(TrafficLights.Light.Green, TrafficLights.For(node, north, 1));
        Assert.AreEqual(TrafficLights.Light.Red, TrafficLights.For(node, east, 1), "never green both ways");
        Assert.AreEqual(TrafficLights.Light.Amber, TrafficLights.For(node, north, 9));
        Assert.AreEqual(TrafficLights.Light.Red, TrafficLights.For(node, north, 11));
        Assert.AreEqual(TrafficLights.Light.Green, TrafficLights.For(node, east, 11));
        Assert.AreEqual(TrafficLights.Light.Green, TrafficLights.For(node, north, 21), "repeats every cycle");
        for (float t = 0; t < TrafficLights.Cycle; t += 0.5f)
            Assert.IsFalse(TrafficLights.For(node, north, t) == TrafficLights.Light.Green && TrafficLights.For(node, east, t) == TrafficLights.Light.Green);
        Assert.AreNotEqual(TrafficLights.Offset(new Vector2Int(1, 0)), TrafficLights.Offset(new Vector2Int(2, 0)), "neighbours out of step");

        Assert.IsTrue(TrafficLights.MustStop(TrafficLights.Light.Red, 1));
        Assert.IsTrue(TrafficLights.MustStop(TrafficLights.Light.Amber, 20));
        Assert.IsFalse(TrafficLights.MustStop(TrafficLights.Light.Amber, 2), "too close to stop: carry on");
        Assert.IsFalse(TrafficLights.MustStop(TrafficLights.Light.Green, 1));
    }

    [Test]
    public void CrossingFitsInsideARed()
    {
        var node = new Vector2Int(0, 0);
        Assert.AreEqual(9, TrafficLights.RedLeft(node, new Vector2Int(0, 1), 11), 1e-3f);
        Assert.AreEqual(0, TrafficLights.RedLeft(node, new Vector2Int(0, 1), 1), "not red: nothing left");
        Assert.Less(Pedestrian.CrossTime + 1, TrafficLights.Cycle / 2, "a fresh red is long enough to get over");
        float half = Pedestrian.WalkHalf;
        Assert.AreEqual(Pedestrian.Loop(Vector3.zero, half, Pedestrian.CornerAlong(1, 1, half)), new Vector3(half, 0, half));
        Assert.AreEqual(Pedestrian.Loop(Vector3.zero, half, Pedestrian.CornerAlong(-1, 1, half)), new Vector3(-half, 0, half));
        Assert.AreEqual(Pedestrian.Loop(Vector3.zero, half, Pedestrian.CornerAlong(1, -1, half)), new Vector3(half, 0, -half));
        Assert.AreEqual(Pedestrian.Loop(Vector3.zero, half, Pedestrian.CornerAlong(-1, -1, half)), new Vector3(-half, 0, -half));
    }

    [Test]
    public void CarsPullOverForPoliceBehindNotAhead()
    {
        var car = new GameObject("pull over test").transform;
        try
        {
            Assert.IsTrue(CivilTraffic.ShouldPullOver(car, new Vector3(0, 0, -10), 25), "close behind");
            Assert.IsTrue(CivilTraffic.ShouldPullOver(car, new Vector3(3, 0, 0), 25), "alongside");
            Assert.IsFalse(CivilTraffic.ShouldPullOver(car, new Vector3(0, 0, 10), 25), "already past");
            Assert.IsFalse(CivilTraffic.ShouldPullOver(car, new Vector3(0, 0, -40), 25), "too far to hear");
        }
        finally { UnityEngine.Object.DestroyImmediate(car.gameObject); }
    }

    [Test]
    public void RoadblockGoesBeyondTheNextCrossroads()
    {
        var north = new Vector3(0, 0, 10);
        Assert.IsTrue(RoadBlock.Plan(new Vector3(0, 0, -5), north, out var a, out var b), "crossroads ahead at the centre");
        Assert.AreEqual(new Vector2Int(2, 2), a);
        Assert.AreEqual(new Vector2Int(2, 3), b);
        Assert.IsTrue(RoadBlock.Plan(new Vector3(0, 0, 5), north, out a, out b), "centre already behind: the next one");
        Assert.AreEqual(new Vector2Int(2, 3), a);
        Assert.AreEqual(new Vector2Int(2, 4), b);
        Assert.IsFalse(RoadBlock.Plan(new Vector3(0, 0, 100), north, out _, out _), "no road beyond the edge");
        Assert.IsFalse(RoadBlock.Plan(Vector3.zero, new Vector3(0.2f, 0, 0.2f), out _, out _), "barely moving");
        Assert.IsTrue(RoadBlock.Plan(new Vector3(-30, 0, 0), new Vector3(10, 0, 1), out a, out b), "east-west too");
        Assert.AreEqual(new Vector2Int(2, 2), a);
        Assert.AreEqual(new Vector2Int(3, 2), b);
    }

    [Test]
    public void SearchlightAimsAtTheRoadAhead()
    {
        Assert.AreEqual(new Vector3(0, 0, 10), Helicopter.Aim(Vector3.zero, new Vector3(0, 0, 10)), "a second ahead");
        Assert.AreEqual(Helicopter.MaxLead, Helicopter.Aim(Vector3.zero, new Vector3(0, 3, 40)).magnitude, 1e-4f, "never far ahead, and on the ground");
        Assert.AreEqual(new Vector3(5, 0, 7), Helicopter.Aim(new Vector3(5, 1, 7), Vector3.zero), "standing still: straight down on you");
    }

    [Test]
    public void TunnelCoversOneRoad()
    {
        var mid = (PoliceChase.Centre(OpenWorld.TunnelFrom) + PoliceChase.Centre(OpenWorld.TunnelTo)) / 2;
        Assert.IsTrue(OpenWorld.InTunnel(mid));
        Assert.IsTrue(OpenWorld.InTunnel(mid + new Vector3(CivilCar.Lane, 0, 15)), "both lanes, most of its length");
        Assert.IsFalse(OpenWorld.InTunnel(PoliceChase.Centre(OpenWorld.TunnelFrom)), "open sky over the crossroads");
        Assert.IsFalse(OpenWorld.InTunnel(mid + new Vector3(10, 0, 0)), "not beside it");
        Assert.IsFalse(OpenWorld.InTunnel(Vector3.zero));
    }

    [Test]
    public void PondIsInTheParkBlock()
    {
        var c = OpenWorld.ParkCentre;
        Assert.IsTrue(OpenWorld.InWater(c));
        Assert.IsTrue(OpenWorld.InWater(c + new Vector3(OpenWorld.PondHalf - 1, 0, 0)));
        Assert.IsFalse(OpenWorld.InWater(c + new Vector3(OpenWorld.PondHalf + 1, 0, 0)), "dry grass round it");
        float block = (OpenWorld.Pitch - OpenWorld.Road) / 2;
        Assert.Less(OpenWorld.PondHalf, block, "inside the block, off the roads");
    }

    [Test]
    public void YouCannotLoseThePoliceWhileTheDogBarks()
    {
        float far = OpenWorld.LoseRange + 1;
        Assert.IsTrue(OpenWorld.Hidden(far, false, false, false));
        Assert.IsFalse(OpenWorld.Hidden(far, false, false, true), "a barking dog gives you away");
        Assert.IsFalse(OpenWorld.Hidden(far, true, false, false), "seen by a police car");
        Assert.IsFalse(OpenWorld.Hidden(far, false, true, false), "in the searchlight");
        Assert.IsFalse(OpenWorld.Hidden(OpenWorld.LoseRange - 1, false, false, false), "too close");
    }

    [Test]
    public void ShowersComeAndGo()
    {
        Assert.IsFalse(Weather.RainingAt(0), "a visit starts dry");
        Assert.IsFalse(Weather.RainingAt(Weather.DryFor - 1));
        Assert.IsTrue(Weather.RainingAt(Weather.DryFor + 1), "then a shower");
        Assert.IsTrue(Weather.RainingAt(Weather.Cycle - 1));
        Assert.IsFalse(Weather.RainingAt(Weather.Cycle + 1), "and dry again");
    }

    [Test]
    public void HidingInTrafficNeedsACarInFrontAndBehind()
    {
        var at = Vector3.zero;
        var north = Vector3.forward;
        Assert.IsTrue(OpenWorld.Sandwiched(at, north, new[] { new Vector3(0, 0, 7), new Vector3(0.5f, 0, -6) }));
        Assert.IsFalse(OpenWorld.Sandwiched(at, north, new[] { new Vector3(0, 0, 7) }), "only one in front");
        Assert.IsFalse(OpenWorld.Sandwiched(at, north, new[] { new Vector3(0, 0, 7), new Vector3(0, 0, -20) }), "the one behind is too far back");
        Assert.IsFalse(OpenWorld.Sandwiched(at, north, new[] { new Vector3(4, 0, 7), new Vector3(0, 0, -6) }), "the one in front is in the next lane");
    }

    [Test]
    public void CrossroadSpikesAlwaysLeaveOneWayOut()
    {
        var node = new Vector2Int(2, 2);
        var north = Vector2Int.up;
        var open = CrossroadSpikes.Choose(node, north, 0, out var a, out var b);
        Assert.AreEqual(new Vector2Int(2, 3), a, "straight on is blocked");
        Assert.IsTrue(b.HasValue, "and one turning");
        Assert.AreNotEqual(b.Value, open);
        Assert.AreEqual(1, Mathf.Abs(open.x - node.x) + Mathf.Abs(open.y - node.y), "the open exit is a turning off this crossroads");
        Assert.AreNotEqual(node - north, open, "never just the way you came");
        var other = CrossroadSpikes.Choose(node, north, 1, out _, out var b2);
        Assert.AreEqual(b.Value, other, "the pick swaps which turning stays open");
        // At the west edge, heading north: only one turning (east) exists, and it stays open.
        var edge = CrossroadSpikes.Choose(new Vector2Int(0, 2), north, 0, out var a3, out var b3);
        Assert.AreEqual(new Vector2Int(1, 2), edge);
        Assert.IsFalse(b3.HasValue);
    }

    [Test]
    public void CanalHasBridgesOnEveryRoad()
    {
        float z = OpenWorld.CanalZ;
        Assert.IsTrue(OpenWorld.InCanal(new Vector3(27, 0, z)), "between two roads: water");
        Assert.IsTrue(OpenWorld.InWater(new Vector3(-81, 0, z + 3)));
        Assert.IsFalse(OpenWorld.InCanal(new Vector3(0, 0, z)), "on the bridge");
        Assert.IsFalse(OpenWorld.InCanal(new Vector3(54 + 5, 0, z)), "on the bridge's pavement");
        Assert.IsFalse(OpenWorld.InCanal(new Vector3(27, 0, z + OpenWorld.CanalHalf + 1)), "on the bank");
        Assert.IsFalse(OpenWorld.InCanal(new Vector3(27, 0, -OpenWorld.Pitch)), "the road beside it is dry");
    }

    [Test]
    public void RadioLinesSplitTheSpeakerAndClocksCountDown()
    {
        Assert.AreEqual(("DISPATCH", "stolen car heading north"), PolicePursuit.UI.GameUI.SplitSpeaker("Dispatch: stolen car heading north"));
        Assert.AreEqual(("", "The prisoner bails out! Get out."), PolicePursuit.UI.GameUI.SplitSpeaker("The prisoner bails out! Get out."));
        Assert.AreEqual("4:00", PolicePursuit.UI.GameUI.Clock(240));
        Assert.AreEqual("0:05", PolicePursuit.UI.GameUI.Clock(4.2f), "rounded up: the last second still shows");
        Assert.AreEqual("0:00", PolicePursuit.UI.GameUI.Clock(-3));
        Assert.AreEqual("", PolicePursuit.UI.GameUI.NotesFor(false, false, "", 0));
        Assert.AreEqual("TYRES BLOWN   HELICOPTER   LOSING THEM 40%", PolicePursuit.UI.GameUI.NotesFor(false, true, "HELICOPTER", 0.4f));
    }

    // Career XP comes from the saved totals; ranks follow the ladder and pay 100 x rank number once.
    [Test]
    public void CareerXpRanksAndRewards()
    {
        var s = new SaveData { distanceM = 12345, nearMisses = 7, arrests = 3, escapes = 2 };
        s.missionsWon.Add("midnight_prison_break_police");
        s.missionsWon.Add("not_a_mission_police"); // only real missions count
        Assert.AreEqual(123 + 35 + 150 + 100 + 200, Career.Xp(s));
        Assert.AreEqual(10, Career.Ranks.Length);
        Assert.AreEqual(Career.Ranks.Length, Career.RankXp.Length);
        Assert.AreEqual(0, Career.RankOf(0));
        Assert.AreEqual(0, Career.RankOf(499));
        Assert.AreEqual(1, Career.RankOf(500));
        Assert.AreEqual(9, Career.RankOf(30000));
        Assert.AreEqual(9, Career.RankOf(long.MaxValue / 2), "Chief is the top");
        Assert.AreEqual(0, Career.RankReward(0));
        Assert.AreEqual(200, Career.RankReward(1));
        Assert.AreEqual(1000, Career.RankReward(9));
        Assert.AreEqual(6, Career.MissionSides, "three missions, two sides each");
    }

    [Test]
    public void AwardPaysRanksAndAchievementsOnce()
    {
        var s = new SaveData { arrests = 1, distanceM = 55000 }; // 550 + 50 = 600 XP: Cadet
        var news = Career.Award(s);
        Assert.AreEqual(1, s.rankPaid);
        CollectionAssert.AreEquivalent(new[] { "first_arrest", "road_warrior" }, s.achievements);
        Assert.AreEqual(200 + 100 + 200, s.coins);
        Assert.AreEqual(3, news.Count);
        StringAssert.StartsWith("RANK UP: CADET", news[0]);
        Assert.IsEmpty(Career.Award(s), "nothing is paid twice");
        Assert.AreEqual(500, s.coins);

        s.distanceM = 1500 * 100; // straight to Patrol Officer... and on: each rank on the way is paid
        s.arrests = 0;
        Career.Award(s);
        Assert.AreEqual(Career.RankOf(Career.Xp(s)), s.rankPaid);
        Assert.Greater(s.coins, 500);
    }

    [Test]
    public void AchievementsAreDistinctAndMeasureRealProgress()
    {
        Assert.AreEqual(12, Career.All.Length);
        var ids = new System.Collections.Generic.HashSet<string>();
        foreach (var a in Career.All)
        {
            Assert.IsTrue(ids.Add(a.Id), a.Id);
            Assert.Greater(a.Coins, 0, a.Id);
            if (a.Id != "collector") // the starter car is owned from the start (checked below)
                Assert.AreEqual(0f, Career.Progress(a, new SaveData()), a.Id + " starts at zero");
        }
        var s = new SaveData();
        var tuned = System.Array.Find(Career.All, a => a.Id == "fully_tuned");
        s.upgrades.Add(new CarUpgrades { car = "starter", engine = 3, handling = 3, armor = 2 });
        Assert.IsFalse(Career.Done(tuned, s));
        s.upgrades[0].armor = 3;
        Assert.IsTrue(Career.Done(tuned, s));
        var both = System.Array.Find(Career.All, a => a.Id == "both_sides");
        s.missionsWon.Add("downtown_pursuit_police");
        Assert.IsFalse(Career.Done(both, s));
        s.missionsWon.Add("downtown_pursuit_prisoner");
        Assert.IsTrue(Career.Done(both, s));
        var collector = System.Array.Find(Career.All, a => a.Id == "collector");
        Assert.AreEqual(1f / CarList.All.Length, Career.Progress(collector, s), 1e-5f, "the starter car is owned from the start");
    }

    [Test]
    public void MergeKeepsTheLargerTotalsAndEveryAchievement()
    {
        var mine = new SaveData { runs = 5, distanceM = 100, arrests = 2, cityTimeS = 50, rankPaid = 1 };
        mine.achievements.Add("first_arrest");
        var cloud = new SaveData { runs = 3, distanceM = 900, escapes = 4, busted = 1, nearMisses = 8, cityTimeS = 20, rankPaid = 2 };
        cloud.achievements.Add("clean_getaway");
        mine.Merge(cloud);
        Assert.AreEqual(5, mine.runs);
        Assert.AreEqual(900, mine.distanceM);
        Assert.AreEqual(2, mine.arrests);
        Assert.AreEqual(4, mine.escapes);
        Assert.AreEqual(1, mine.busted);
        Assert.AreEqual(8, mine.nearMisses);
        Assert.AreEqual(50, mine.cityTimeS);
        Assert.AreEqual(2, mine.rankPaid, "a rank paid on either phone is not paid again");
        CollectionAssert.AreEquivalent(new[] { "first_arrest", "clean_getaway" }, mine.achievements);
    }

    [Test]
    public void SessionReadsTheGoogleName()
    {
        const string reply = "{\"access_token\":\"a\",\"refresh_token\":\"r\",\"expires_in\":3600," +
            "\"user\":{\"id\":\"u1\",\"user_metadata\":{\"full_name\":\" Pat Lee \",\"name\":\"Pat\"}}}";
        var session = AuthSession.Parse(reply, 1000);
        Assert.AreEqual("Pat Lee", session.user.DisplayName);
        var old = AuthSession.Parse("{\"access_token\":\"a\",\"refresh_token\":\"r\",\"user\":{\"id\":\"u1\"}}", 1000);
        Assert.AreEqual("", old.user.DisplayName, "sessions saved before names were kept have none");
    }

    // Measured on the emulator: start-up frames of a second or more skipped the splash and logo.
    [Test]
    public void IntroStepIsCappedSoASlowFrameCannotSkipAScreen()
    {
        Assert.AreEqual(0.016f, PolicePursuit.UI.GameUI.IntroStep(0.016f, false), 1e-6f);
        Assert.AreEqual(PolicePursuit.UI.GameUI.MaxStep, PolicePursuit.UI.GameUI.IntroStep(3f, false));
        Assert.AreEqual(0f, PolicePursuit.UI.GameUI.IntroStep(3f, true), "held for a screenshot");
        Assert.Greater(PolicePursuit.UI.GameUI.SplashFor / PolicePursuit.UI.GameUI.MaxStep, 10, "the splash lasts many frames");
    }

    [Test]
    public void RpmIdlesClimbsInEachGearAndDropsAtTheChange()
    {
        float top = VehicleController.TopSpeed;
        Assert.AreEqual(Sound.IdleRpm, Sound.Rpm(0, top), 1, "idle when standing");
        float change = Sound.GearTops[0] * top; // first to second
        Assert.Greater(Sound.Rpm(change - 0.5f, top), Sound.Rpm(change * 0.5f, top), "climbs through a gear");
        Assert.Greater(Sound.Rpm(change - 0.1f, top), 6000, "near the red line before the change");
        Assert.Less(Sound.Rpm(change + 0.2f, top), 2000, "drops after it");
        Assert.LessOrEqual(Sound.Rpm(top * 1.2f, top), Sound.RedlineRpm, "never past the red line, even on nitro");
        Assert.AreEqual("R", PolicePursuit.UI.GameUI.GearLabel(-3, -1));
        Assert.AreEqual("N", PolicePursuit.UI.GameUI.GearLabel(0, 0));
        Assert.AreEqual("1", PolicePursuit.UI.GameUI.GearLabel(0, 1), "pulling away in first");
        Assert.AreEqual("5", PolicePursuit.UI.GameUI.GearLabel(top, 1));
    }

    [Test]
    public void EngineChangesGearAndThePitchDropsAtEachChange()
    {
        float top = VehicleController.TopSpeed;
        Assert.AreEqual(0, Sound.Gear(0, top), "first gear at a standstill");
        Assert.AreEqual(Sound.GearTops.Length - 1, Sound.Gear(top, top), "top gear at top speed");
        for (int g = 0; g < Sound.GearTops.Length - 1; g++)
        {
            float change = Sound.GearTops[g] * top;
            Assert.Greater(Sound.GearPitch(change - 0.5f, top), Sound.GearPitch(change - 2, top), "climbs through the gear");
            Assert.Less(Sound.GearPitch(change + 0.5f, top), Sound.GearPitch(change - 0.5f, top), "drops at the change");
        }
        Assert.AreEqual(Sound.GearPitch(10, top), Sound.GearPitch(-10, top), 1e-4f, "reversing sounds like first gear forward");
    }

    [Test]
    public void PlayerStatesOnlyChangeAlongTheirRules()
    {
        var s = new PlayerStateMachine();
        var seen = new System.Collections.Generic.List<PlayerState>();
        s.Changed += (from, to) => seen.Add(to);
        Assert.AreEqual(PlayerState.Driving, s.State);
        Assert.IsTrue(s.InCar);

        Assert.IsFalse(s.Go(PlayerState.OnFoot), "out of the car only through ExitingVehicle");
        Assert.IsFalse(s.Go(PlayerState.MeleeCombat), "no punching from the driver's seat");
        Assert.IsTrue(s.Go(PlayerState.ExitingVehicle));
        Assert.IsTrue(s.Go(PlayerState.OnFoot));
        Assert.IsTrue(s.OnFoot);
        CollectionAssert.AreEqual(new[] { PlayerState.ExitingVehicle, PlayerState.OnFoot }, seen, "every step is announced");

        Assert.IsTrue(s.Go(PlayerState.MeleeCombat));
        Assert.IsTrue(s.OnFoot, "fighting is still on foot");
        Assert.IsFalse(s.Go(PlayerState.RangedCombat), "no shot straight out of a strike");
        Assert.IsFalse(s.Go(PlayerState.EnteringVehicle), "no getting in mid-strike");
        s.SettleOnFoot(striking: false, shooting: true, arresting: false);
        Assert.AreEqual(PlayerState.RangedCombat, s.State, "settling goes through OnFoot");
        s.SettleOnFoot(false, false, true);
        Assert.AreEqual(PlayerState.Arresting, s.State, "an arrest outranks a shot");
        s.SettleOnFoot(false, false, false);
        Assert.AreEqual(PlayerState.OnFoot, s.State);

        Assert.IsTrue(s.Go(PlayerState.Captured));
        Assert.IsTrue(s.Ended);
        Assert.IsFalse(s.OnFoot);
        foreach (PlayerState next in System.Enum.GetValues(typeof(PlayerState)))
            if (next != PlayerState.Captured) Assert.IsFalse(s.Go(next), $"an end holds: no {next}");
        s.SettleOnFoot(true, true, true);
        Assert.AreEqual(PlayerState.Captured, s.State, "settling never leaves an end");

        s.Reset();
        Assert.AreEqual(PlayerState.Driving, s.State, "a fresh start");
    }

    [Test]
    public void DailyChallengesPickPayOnceAndRenew()
    {
        var first = Daily.For(20000);
        Assert.AreEqual(Daily.PerDay, first.Length);
        Assert.AreEqual(Daily.PerDay, new System.Collections.Generic.HashSet<Daily.Challenge>(first).Count, "three different ones");
        CollectionAssert.AreEqual(first, Daily.For(20000), "the same three on every phone");
        bool varies = false;
        for (int d = 20001; d < 20030; d++) varies |= !new System.Collections.Generic.HashSet<Daily.Challenge>(Daily.For(d)).SetEquals(first);
        Assert.IsTrue(varies, "other days bring other challenges");

        int day = 20000;
        while (System.Array.IndexOf(Daily.For(day), Daily.Find("arrests")) < 0) day++;
        var arrests = Daily.Find("arrests");
        var s = new SaveData { arrests = 5, coins = 10 };
        Daily.Roll(s, day);
        Assert.AreEqual(0, Daily.Value(arrests, s, day), "counts from the start of the day");
        s.arrests += 1;
        var news = new System.Collections.Generic.List<string>();
        Daily.Pay(s, day, news);
        Assert.AreEqual(0, news.Count, "one of two");
        s.arrests += 1;
        Daily.Pay(s, day, news);
        Assert.AreEqual(1, news.Count);
        Assert.AreEqual(10 + arrests.Coins, s.coins);
        Assert.AreEqual(arrests.Xp, s.bonusXp);
        Assert.AreEqual(Career.Xp(new SaveData { arrests = 7 }) + arrests.Xp, Career.Xp(s), "the XP counts toward the rank");
        Daily.Pay(s, day, news);
        Assert.AreEqual(10 + arrests.Coins, s.coins, "paid once");
        Assert.IsTrue(Daily.Paid(arrests, s, day));

        Daily.Roll(s, day + 1);
        Assert.AreEqual(0, Daily.Value(arrests, s, day + 1), "a new day starts again from zero");
        Assert.IsFalse(Daily.Paid(arrests, s, day + 1));

        var cloud = new SaveData { bonusXp = 500 };
        s.Merge(cloud);
        Assert.AreEqual(500, s.bonusXp, "daily XP merges like the other totals (max)");
        var loaded = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(new SaveData()));
        Daily.Roll(loaded, day);
        Assert.AreEqual(Daily.Pool.Length, loaded.daily.totals.Count, "an old save without daily state starts today");
    }
}
