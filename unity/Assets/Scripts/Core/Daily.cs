using System;
using System.Collections.Generic;

namespace PolicePursuit.Core
{
    // Daily challenges: three a day (UTC), picked from Pool by the day number, so every phone gets the same three.
    // Progress is how far a lifetime total has grown since the day began (SaveData.daily keeps the totals at that
    // moment), so play needs no new counters. Each challenge pays coins and career XP once, when Career.Award runs.
    public static class Daily
    {
        public const int PerDay = 3;

        public class Challenge
        {
            public string Id, Goal;
            public double Target;
            public int Coins, Xp;
            public Func<SaveData, double> Total;
        }

        public static readonly Challenge[] Pool =
        {
            Make("arrests", "Deliver 2 suspects to the station", 2, 150, 100, s => s.arrests),
            Make("escapes", "Lose the police twice in the city", 2, 150, 100, s => s.escapes),
            Make("distance", "Drive 3 km in the endless run", 3, 100, 60, s => s.distanceM / 1000),
            Make("near_misses", "10 near misses in the endless run", 10, 100, 60, s => s.nearMisses),
            Make("runs", "Finish 3 endless runs", 3, 100, 60, s => s.runs),
            Make("city_time", "Play 10 minutes in the city", 10, 100, 60, s => s.cityTimeS / 60),
        };

        static Challenge Make(string id, string goal, double target, int coins, int xp, Func<SaveData, double> total) =>
            new Challenge { Id = id, Goal = goal, Target = target, Coins = coins, Xp = xp, Total = total };

        public static int DayNumber(DateTime utc) => (int)(utc - new DateTime(1970, 1, 1)).TotalDays;
        public static int Today => DayNumber(DateTime.UtcNow);

        // The day's three, in a fixed shuffle of the pool seeded by the day (our own generator, so every build agrees).
        public static Challenge[] For(int day)
        {
            var order = new List<Challenge>(Pool);
            uint seed = (uint)day * 2654435761u + 1;
            for (int i = order.Count - 1; i > 0; i--)
            {
                seed = seed * 1664525u + 1013904223u;
                int j = (int)(seed % (uint)(i + 1));
                (order[i], order[j]) = (order[j], order[i]);
            }
            return order.GetRange(0, PerDay).ToArray();
        }

        // A new day (or a save from before daily challenges) starts from the totals as they are now.
        public static void Roll(SaveData s, int day)
        {
            if (s.daily != null && s.daily.day == day && s.daily.totals.Count == Pool.Length) return;
            s.daily = new SaveData.DailyStart { day = day };
            foreach (var c in Pool) s.daily.totals.Add(c.Total(s));
        }

        public static double Value(Challenge c, SaveData s, int day) =>
            s.daily != null && s.daily.day == day && s.daily.totals.Count == Pool.Length
                ? Math.Max(0, c.Total(s) - s.daily.totals[Array.IndexOf(Pool, c)]) : 0;

        public static bool Done(Challenge c, SaveData s, int day) => Value(c, s, day) >= c.Target;
        public static bool Paid(Challenge c, SaveData s, int day) => s.daily != null && s.daily.day == day && s.daily.paid.Contains(c.Id);

        // Pays the day's finished challenges not paid yet, into the save; adds what to announce.
        public static void Pay(SaveData s, int day, List<string> news)
        {
            Roll(s, day);
            foreach (var c in For(day))
            {
                if (s.daily.paid.Contains(c.Id) || !Done(c, s, day)) continue;
                s.daily.paid.Add(c.Id);
                s.coins += c.Coins;
                s.bonusXp += c.Xp;
                news.Add($"DAILY DONE   +{c.Coins} COINS  +{c.Xp} XP");
            }
        }

        public static Challenge Find(string id) => Array.Find(Pool, c => c.Id == id);
    }
}
