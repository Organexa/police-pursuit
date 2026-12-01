using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PolicePursuit.Core
{
    // save.json in app private storage. A missing or broken file gives the defaults.
    [Serializable]
    public class SaveData
    {
        public bool tutorialDone;
        public int coins;
        public long bestScore;
        public List<string> unlockedCars = new List<string>();
        public string selectedCar = "starter";

        // Settings. Initializers cover saves written before these existed.
        public float soundVolume = 1, musicVolume = 1, tiltSensitivity = 1;
        public bool tiltControls;
        public bool haptics = true;
        public bool leftHanded;        // open-world controls mirrored: stick on the right, buttons on the left
        public float buttonScale = 1;  // open-world control size, 0.8 to 1.3
        public bool motionBlur;        // off unless turned on: some players get motion sick (High and Ultra only)
        public int cameraView;         // open-world driving view to start in: 0 chase, 1 far, 2 bonnet (G5)
        public float lookSensitivity = 1; // on-foot camera drag, 0.5 to 2 (G5)
        public bool reducedMotion;     // no screen fades, flashing bars, press animations or showroom spin (G5)

        // Ads. These stay on this phone (not merged from the cloud).
        public int adConsent; // 0 not asked, 1 allowed, -1 refused
        public int runsSinceAd;
        public bool adsRemoved; // set by the "Remove ads" purchase (F10)
        public List<string> delivered = new List<string>(); // coin-pack transactions already added
        public List<string> missionsWon = new List<string>(); // mission id + "_" + side, e.g. midnight_prison_break_police
        public List<CarUpgrades> upgrades = new List<CarUpgrades>(); // per car, only cars with any level
        public List<CarPaint> paints = new List<CarPaint>(); // per car, only cars repainted

        // Lifetime totals (Profile, career XP and achievements: Core/Career.cs).
        public int runs;            // finished endless runs (tutorial not counted)
        public double distanceM;    // endless-run distance
        public int nearMisses;      // endless-run near misses
        public int arrests;         // suspects delivered to the station in the city
        public int escapes;         // times you lost the police in the city
        public int busted;          // times the police caught you in the city
        public double cityTimeS;    // time played in the city (missions and free roam)
        public int rankPaid;        // highest career rank whose coin reward was paid
        public List<string> achievements = new List<string>(); // earned (and paid) achievement ids
        public long bonusXp;        // career XP from daily challenges
        public DailyStart daily;    // today's daily challenges (Core/Daily.cs); stays on this phone

        [Serializable]
        public class DailyStart
        {
            public int day;                                     // days since 1970 (UTC)
            public List<double> totals = new List<double>();    // Daily.Pool's totals when the day began
            public List<string> paid = new List<string>();      // challenge ids already paid today
        }

        public bool Owns(Car car) => car == CarList.All[0] || unlockedCars.Contains(car.Id);

        // Premium cars are never sold for coins (IAP, F10).
        public bool TryUnlock(Car car)
        {
            if (Owns(car) || car.Premium || coins < car.Price) return false;
            coins -= car.Price;
            unlockedCars.Add(car.Id);
            return true;
        }

        public CarUpgrades LevelsFor(Car car) => upgrades.Find(u => u.car == car.Id);
        public int Level(Car car, Upgrade u) => LevelsFor(car)?[u] ?? 0;

        // One level up for coins; only on a car you own, never past the top.
        public bool TryUpgrade(Car car, Upgrade u)
        {
            int level = Level(car, u), price = Upgrades.NextPrice(level);
            if (!Owns(car) || price == 0 || coins < price) return false;
            coins -= price;
            var row = LevelsFor(car);
            if (row == null) upgrades.Add(row = new CarUpgrades { car = car.Id });
            row.Set(u, level + 1);
            return true;
        }

        public int PaintFor(Car car) => paints.Find(p => p.car == car.Id)?.color ?? car.Color;

        // Free, on a car you own, from the car's own colour or the paint list.
        public bool SetPaint(Car car, int color)
        {
            if (!Owns(car) || (color != car.Color && Array.IndexOf(Upgrades.Paints, color) < 0)) return false;
            paints.RemoveAll(p => p.car == car.Id);
            if (color != car.Color) paints.Add(new CarPaint { car = car.Id, color = color });
            return true;
        }

        // The car as you drive it: your upgrades and paint on the list's car.
        public Car Driven(Car car) => Upgrades.Apply(car, LevelsFor(car), PaintFor(car));

        public bool Select(Car car)
        {
            if (!Owns(car)) return false;
            selectedCar = car.Id;
            return true;
        }

        // Cloud save rules: coins = max, best = max, cars and won missions = union, upgrade levels = the higher per car,
        // paint = this phone's unless only the cloud has one, lifetime totals, paid rank and daily-challenge XP = max, achievements = union;
        // everything else stays local.
        // shortcut: max can give back coins spent while offline; that only affects the player's own game (TRD §5).
        // shortcut: max keeps the larger of two phones' totals instead of adding them; fine while one phone is the norm.
        public void Merge(SaveData cloud)
        {
            if (cloud == null) return;
            coins = Math.Max(coins, cloud.coins);
            bestScore = Math.Max(bestScore, cloud.bestScore);
            runs = Math.Max(runs, cloud.runs);
            distanceM = Math.Max(distanceM, cloud.distanceM);
            nearMisses = Math.Max(nearMisses, cloud.nearMisses);
            arrests = Math.Max(arrests, cloud.arrests);
            escapes = Math.Max(escapes, cloud.escapes);
            busted = Math.Max(busted, cloud.busted);
            cityTimeS = Math.Max(cityTimeS, cloud.cityTimeS);
            rankPaid = Math.Max(rankPaid, cloud.rankPaid);
            bonusXp = Math.Max(bonusXp, cloud.bonusXp);
            if (cloud.achievements != null)
                foreach (var id in cloud.achievements)
                    if (!achievements.Contains(id)) achievements.Add(id);
            if (cloud.missionsWon != null)
                foreach (var id in cloud.missionsWon)
                    if (!missionsWon.Contains(id)) missionsWon.Add(id);
            if (cloud.upgrades != null)
                foreach (var theirs in cloud.upgrades)
                {
                    var mine = upgrades.Find(u => u.car == theirs.car);
                    if (mine == null) { upgrades.Add(new CarUpgrades { car = theirs.car, engine = theirs.engine, handling = theirs.handling, armor = theirs.armor }); continue; }
                    mine.engine = Math.Max(mine.engine, theirs.engine);
                    mine.handling = Math.Max(mine.handling, theirs.handling);
                    mine.armor = Math.Max(mine.armor, theirs.armor);
                }
            if (cloud.paints != null)
                foreach (var theirs in cloud.paints)
                    if (!paints.Exists(p => p.car == theirs.car)) paints.Add(new CarPaint { car = theirs.car, color = theirs.color });
            if (cloud.unlockedCars == null) return;
            foreach (var id in cloud.unlockedCars)
                if (!unlockedCars.Contains(id)) unlockedCars.Add(id);
        }

        // Coins and best score used to live in PlayerPrefs; move them over once so none are lost.
        public static void MigratePrefs(string path)
        {
            const string oldCoins = "coins_total", oldBest = "best_score";
            if (!PlayerPrefs.HasKey(oldCoins) && !PlayerPrefs.HasKey(oldBest)) return;
            var save = Load(path);
            save.coins += PlayerPrefs.GetInt(oldCoins, 0);
            long.TryParse(PlayerPrefs.GetString(oldBest, "0"), out var best);
            save.bestScore = Math.Max(save.bestScore, best);
            if (!save.Save(path)) return; // keep the old values and retry next launch
            PlayerPrefs.DeleteKey(oldCoins);
            PlayerPrefs.DeleteKey(oldBest);
            PlayerPrefs.Save();
        }

        public static string DefaultPath => Path.Combine(Application.persistentDataPath, "save.json");

        public static SaveData Load(string path)
        {
            try
            {
                if (File.Exists(path)) return JsonUtility.FromJson<SaveData>(File.ReadAllText(path)) ?? new SaveData();
            }
            catch (Exception e) { Debug.LogWarning("save.json not read: " + e.Message); }
            return new SaveData();
        }

        // Written to a temp file first, so a crash cannot leave half a save.
        public bool Save(string path)
        {
            try
            {
                var tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(this));
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("save.json not written: " + e.Message); }
            return false;
        }
    }
}
