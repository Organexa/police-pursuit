using System;
using System.Collections.Generic;
using PolicePursuit.Gameplay;

namespace PolicePursuit.Core
{
    // Career, profile and achievements (GUI master prompt screens 10, 13 and 14): a rank ladder climbed with career XP,
    // and achievements; each rank and achievement pays coins once. XP is worked out from the saved totals, so every
    // phone shows the same rank after a cloud merge.
    public static class Career
    {
        public static readonly string[] Ranks =
        {
            "ROOKIE", "CADET", "PATROL OFFICER", "SENIOR OFFICER", "SERGEANT",
            "DETECTIVE", "LIEUTENANT", "CAPTAIN", "COMMANDER", "CHIEF",
        };
        public static readonly long[] RankXp = { 0, 500, 1500, 3000, 5000, 8000, 12000, 17000, 23000, 30000 };
        public const int XpNearMiss = 5, XpArrest = 50, XpEscape = 50, XpMissionSide = 200; // plus 1 per 100 m
        public static int MissionSides => Mission.Ids.Length * 2;

        public static long Xp(SaveData s) =>
            (long)(s.distanceM / 100) + (long)s.nearMisses * XpNearMiss + (long)s.arrests * XpArrest
            + (long)s.escapes * XpEscape + (long)SidesWon(s) * XpMissionSide + s.bonusXp;

        // Index into Ranks: 0 is Rookie.
        public static int RankOf(long xp)
        {
            int rank = 0;
            while (rank + 1 < RankXp.Length && xp >= RankXp[rank + 1]) rank++;
            return rank;
        }

        // Reaching the n-th rank (Cadet is the 2nd) pays 100 x n coins; Rookie pays nothing.
        public static int RankReward(int rank) => rank == 0 ? 0 : 100 * (rank + 1);

        public static int SidesWon(SaveData s)
        {
            int n = 0;
            foreach (var id in Mission.Ids)
                foreach (var side in new[] { "_police", "_prisoner" })
                    if (s.missionsWon.Contains(id + side)) n++;
            return n;
        }

        public static int CarsOwned(SaveData s)
        {
            int n = 0;
            foreach (var car in CarList.All) if (s.Owns(car)) n++;
            return n;
        }

        public static int UpgradeLevels(SaveData s)
        {
            int n = 0;
            foreach (var u in s.upgrades) n += u.engine + u.handling + u.armor;
            return n;
        }

        public class Achievement
        {
            public string Id, Name, Goal;
            public int Coins;
            public double Target;
            public Func<SaveData, double> Value;
        }

        public static readonly Achievement[] All =
        {
            Make("first_arrest", "FIRST ARREST", "Deliver a suspect to the station", 100, 1, s => s.arrests),
            Make("clean_getaway", "CLEAN GETAWAY", "Lose the police once", 100, 1, s => s.escapes),
            Make("road_warrior", "ROAD WARRIOR", "Drive 10 km in the endless run", 200, 10, s => s.distanceM / 1000),
            Make("long_haul", "LONG HAUL", "Drive 100 km in the endless run", 500, 100, s => s.distanceM / 1000),
            Make("close_call", "CLOSE CALL", "50 near misses", 200, 50, s => s.nearMisses),
            Make("regular", "REGULAR", "Finish 50 endless runs", 200, 50, s => s.runs),
            Make("repeat_offender", "REPEAT OFFENDER", "Deliver 25 suspects", 300, 25, s => s.arrests),
            Make("city_regular", "CITY REGULAR", "Play an hour in the city", 200, 1, s => s.cityTimeS / 3600),
            Make("both_sides", "BOTH SIDES", "Win one mission as both sides", 300, 1, BothSides),
            Make("mission_master", "MISSION MASTER", "Win every mission on both sides", 500, Mission.Ids.Length * 2, s => SidesWon(s)),
            Make("collector", "COLLECTOR", "Own every car", 500, CarList.All.Length, s => CarsOwned(s)),
            Make("fully_tuned", "FULLY TUNED", "Max engine, handling and armour on one car", 300, 3 * Upgrades.MaxLevel, BestTuned),
        };

        static Achievement Make(string id, string name, string goal, int coins, double target, Func<SaveData, double> value) =>
            new Achievement { Id = id, Name = name, Goal = goal, Coins = coins, Target = target, Value = value };

        static double BothSides(SaveData s)
        {
            foreach (var id in Mission.Ids)
                if (s.missionsWon.Contains(id + "_police") && s.missionsWon.Contains(id + "_prisoner")) return 1;
            return 0;
        }

        static double BestTuned(SaveData s)
        {
            int best = 0;
            foreach (var u in s.upgrades) best = Math.Max(best, u.engine + u.handling + u.armor);
            return best;
        }

        public static bool Done(Achievement a, SaveData s) => a.Value(s) >= a.Target;
        public static float Progress(Achievement a, SaveData s) => (float)Math.Min(1, a.Value(s) / a.Target);

        // Pays the day's finished daily challenges, every rank reached and every achievement earned that has not been paid yet, into the save;
        // returns what to announce. The caller saves.
        public static List<string> Award(SaveData s)
        {
            var news = new List<string>();
            Daily.Pay(s, Daily.Today, news); // first: its XP can reach a rank
            int rank = RankOf(Xp(s));
            for (int r = s.rankPaid + 1; r <= rank; r++)
            {
                s.coins += RankReward(r);
                news.Add($"RANK UP: {Ranks[r]}   +{RankReward(r)} COINS");
            }
            s.rankPaid = Math.Max(s.rankPaid, rank);
            foreach (var a in All)
                if (!s.achievements.Contains(a.Id) && Done(a, s))
                {
                    s.achievements.Add(a.Id);
                    s.coins += a.Coins;
                    news.Add($"ACHIEVEMENT: {a.Name}   +{a.Coins} COINS");
                }
            return news;
        }
    }
}
