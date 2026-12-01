using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using PolicePursuit.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PolicePursuit.UI
{
    // Career, profile and achievements (GUI master prompt screens 10, 13 and 14; rules in Core/Career.cs), and the
    // pop-up that announces a new rank or achievement on any screen.
    public partial class GameUI
    {
        GameObject career, profile, achievementsScreen, dailyScreen, toast;
        public readonly List<TMP_Text> DailyGoals = new List<TMP_Text>();
        public readonly List<TMP_Text> DailyStates = new List<TMP_Text>();
        public TMP_Text DailyRenews { get; private set; }
        readonly List<RectTransform> dailyFills = new List<RectTransform>();
        public TMP_Text RankText { get; private set; }
        public TMP_Text XpText { get; private set; }
        public TMP_Text ProfileName { get; private set; }
        public TMP_Text ToastText { get; private set; }
        public readonly List<TMP_Text> CareerMissions = new List<TMP_Text>();
        public readonly List<TMP_Text> ProfileColumns = new List<TMP_Text>();
        public readonly List<TMP_Text> AchievementStates = new List<TMP_Text>();
        RectTransform xpFill;
        TMP_Text profileRank;
        readonly List<RectTransform> achievementFills = new List<RectTransform>();
        readonly Queue<string> news = new Queue<string>();
        public const float ToastFor = 2.5f;

        static string N(double v) => v.ToString("N0", CultureInfo.InvariantCulture);

        void BuildCareer(RectTransform safe)
        {
            career = Panel(safe, "Career", Style.Backdrop);
            Title(career, "CAREER", 185);
            RankText = Heading(career.transform, Middle, new Vector2(0, 128), new Vector2(640, 36), 22, TextAnchor.MiddleCenter);
            var bar = Box(career.transform, "XpBar", Middle, new Vector2(0, 100), new Vector2(480, 10), Style.Steel);
            xpFill = Rect("Fill", bar.transform);
            Stretch(xpFill);
            xpFill.gameObject.AddComponent<Image>().color = Style.Blue;
            XpText = Label(career.transform, Middle, new Vector2(0, 78), new Vector2(640, 22), 15, TextAnchor.MiddleCenter);
            XpText.color = Style.Silver;
            var head = Heading(career.transform, Middle, new Vector2(0, 38), new Vector2(640, 24), 15, TextAnchor.MiddleCenter);
            head.text = "MISSIONS";
            head.color = Style.Muted;
            head.characterSpacing = 12;
            for (int i = 0; i < Gameplay.Mission.Ids.Length; i++)
                CareerMissions.Add(Label(career.transform, Middle, new Vector2(0, 8 - i * 32), new Vector2(640, 28), 17, TextAnchor.MiddleLeft));
            MakeButton(career.transform, "Daily", Middle, new Vector2(-115, -175), Button, OpenDaily);
            MakeButton(career.transform, "Back", Middle, new Vector2(115, -175), Button, () => career.SetActive(false));

            dailyScreen = Panel(safe, "Daily challenges", Style.Backdrop);
            Title(dailyScreen, "DAILY CHALLENGES", 185);
            for (int i = 0; i < Daily.PerDay; i++)
            {
                var row = Box(dailyScreen.transform, "Daily " + i, Middle, new Vector2(0, 100 - i * 62), new Vector2(560, 52), Style.Graphite);
                row.raycastTarget = false;
                var goal = Heading(row.transform, new Vector2(0, 0.5f), new Vector2(14, 8), new Vector2(380, 20), 14, TextAnchor.MiddleLeft);
                DailyGoals.Add(goal);
                var reward = Label(row.transform, new Vector2(0, 0.5f), new Vector2(14, -11), new Vector2(380, 16), 12, TextAnchor.MiddleLeft);
                reward.color = Style.Muted;
                DailyGoals.Add(reward); // goal, reward, goal, reward...
                var state = Label(row.transform, new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(150, 22), 14, TextAnchor.MiddleRight);
                DailyStates.Add(state);
                var track = Box(row.transform, "Track", new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(560, 3), Style.Steel);
                track.raycastTarget = false;
                var fill = Rect("Fill", track.transform);
                Stretch(fill);
                var image = fill.gameObject.AddComponent<Image>();
                image.color = Style.Blue;
                image.raycastTarget = false;
                dailyFills.Add(fill);
            }
            DailyRenews = Label(dailyScreen.transform, Middle, new Vector2(0, -90), new Vector2(560, 22), 14, TextAnchor.MiddleCenter);
            DailyRenews.color = Style.Silver;
            MakeButton(dailyScreen.transform, "Back", Middle, new Vector2(0, -175), Button, () => dailyScreen.SetActive(false));

            profile = Panel(safe, "Profile", Style.Backdrop);
            Title(profile, "PROFILE", 185);
            ProfileName = Heading(profile.transform, Middle, new Vector2(0, 132), new Vector2(640, 32), 20, TextAnchor.MiddleCenter);
            ProfileName.richText = false; // a player's own name, shown as written
            profileRank = Label(profile.transform, Middle, new Vector2(0, 106), new Vector2(640, 22), 15, TextAnchor.MiddleCenter);
            profileRank.color = Style.Silver;
            string[] heads = { "ENDLESS RUN", "CITY", "GARAGE" };
            for (int i = 0; i < heads.Length; i++)
            {
                float x = (i - 1) * 240;
                var h = Heading(profile.transform, Middle, new Vector2(x, 70), new Vector2(220, 22), 14, TextAnchor.MiddleCenter);
                h.text = heads[i];
                h.color = Style.Muted;
                h.characterSpacing = 10;
                ProfileColumns.Add(Label(profile.transform, Middle, new Vector2(x, -12), new Vector2(220, 140), 16, TextAnchor.UpperCenter));
            }
            MakeButton(profile.transform, "Achievements", Middle, new Vector2(-115, -175), Button, OpenAchievements);
            MakeButton(profile.transform, "Back", Middle, new Vector2(115, -175), Button, () => profile.SetActive(false));

            achievementsScreen = Panel(safe, "Achievements", Style.Backdrop);
            Title(achievementsScreen, "ACHIEVEMENTS", 185);
            for (int i = 0; i < Career.All.Length; i++)
            {
                var a = Career.All[i];
                var pos = new Vector2(i < 6 ? -190 : 190, 122 - (i % 6) * 46);
                var row = Box(achievementsScreen.transform, "Achievement " + a.Id, Middle, pos, new Vector2(364, 40), Style.Graphite);
                row.raycastTarget = false;
                var name = Heading(row.transform, new Vector2(0, 0.5f), new Vector2(10, 8), new Vector2(240, 18), 12, TextAnchor.MiddleLeft);
                name.text = a.Name;
                var goal = Label(row.transform, new Vector2(0, 0.5f), new Vector2(10, -9), new Vector2(250, 16), 11, TextAnchor.MiddleLeft);
                goal.text = a.Goal;
                goal.color = Style.Muted;
                var state = Label(row.transform, new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(100, 20), 13, TextAnchor.MiddleRight);
                AchievementStates.Add(state);
                var track = Box(row.transform, "Track", new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(364, 3), Style.Steel);
                track.raycastTarget = false;
                var fill = Rect("Fill", track.transform);
                Stretch(fill);
                var image = fill.gameObject.AddComponent<Image>();
                image.color = Style.Blue;
                image.raycastTarget = false;
                achievementFills.Add(fill);
            }
            MakeButton(achievementsScreen.transform, "Back", Middle, new Vector2(0, -175), Button, () => achievementsScreen.SetActive(false));

            // On the canvas itself, so it shows over every screen; it never blocks a tap.
            var box = Box(transform, "Toast", new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(520, 40), Style.Graphite);
            box.raycastTarget = false;
            box.gameObject.AddComponent<Outline>().effectColor = Style.Blue;
            ToastText = Label(box.transform, Middle, Vector2.zero, new Vector2(500, 36), 16, TextAnchor.MiddleCenter);
            toast = box.gameObject;
            toast.SetActive(false);
        }

        void HideCareerScreens()
        {
            career.SetActive(false);
            profile.SetActive(false);
            achievementsScreen.SetActive(false);
            dailyScreen.SetActive(false);
        }

        public void OpenCareer()
        {
            var save = SaveData.Load(SaveData.DefaultPath);
            long xp = Career.Xp(save);
            int rank = Career.RankOf(xp);
            RankText.text = $"RANK {rank + 1}   {Career.Ranks[rank]}";
            bool top = rank + 1 >= Career.Ranks.Length;
            long from = Career.RankXp[rank], to = top ? from : Career.RankXp[rank + 1];
            SetMeter(xpFill, top ? 1 : (float)(xp - from) / (to - from));
            XpText.text = top ? $"{N(xp)} XP   -   TOP RANK"
                : $"{N(xp)} / {N(to)} XP   -   NEXT: {Career.Ranks[rank + 1]}, {N(Career.RankReward(rank + 1))} COINS";
            for (int i = 0; i < CareerMissions.Count; i++)
            {
                string id = Gameplay.Mission.Ids[i];
                var m = Gameplay.Mission.Create(id, Gameplay.Mission.Role.Police);
                bool open = Gameplay.Mission.Unlocked(id, save.missionsWon);
                string Side(Gameplay.Mission.Role side) =>
                    m.SideName(side).ToUpperInvariant() + (save.missionsWon.Contains(id + "_" + side.ToString().ToLowerInvariant()) ? "  WON" : "  -");
                // Tab stops, so the sides line up under each other whatever the mission's name.
                CareerMissions[i].text = open
                    ? $"{i + 1}  {m.Title}<pos=58%>{Side(Gameplay.Mission.Role.Police)}<pos=80%>{Side(Gameplay.Mission.Role.Prisoner)}"
                    : $"{i + 1}  {m.Title}<pos=58%>LOCKED";
                CareerMissions[i].color = open ? Style.Text : Style.Muted;
            }
            career.SetActive(true);
        }

        public void OpenProfile()
        {
            var save = SaveData.Load(SaveData.DefaultPath);
            var user = game.Auth.SignedIn ? game.Auth.Session.user : null;
            ProfileName.text = user == null ? "GUEST" : user.DisplayName != "" ? user.DisplayName : "SIGNED IN";
            int rank = Career.RankOf(Career.Xp(save));
            profileRank.text = $"RANK {rank + 1}   {Career.Ranks[rank]}   -   {N(Career.Xp(save))} XP";
            int hours = (int)(save.cityTimeS / 3600), minutes = (int)(save.cityTimeS / 60) % 60;
            ProfileColumns[0].text = $"Best score {N(save.bestScore)}\nCoins {N(save.coins)}\nRuns {N(save.runs)}\n" +
                $"Distance {(save.distanceM / 1000).ToString("0.0", CultureInfo.InvariantCulture)} km\nNear misses {N(save.nearMisses)}";
            ProfileColumns[1].text = $"Arrests {N(save.arrests)}\nEscapes {N(save.escapes)}\nBusted {N(save.busted)}\n" +
                $"Time played {hours} h {minutes:00} m";
            ProfileColumns[2].text = $"Cars {Career.CarsOwned(save)} of {CarList.All.Length}\nUpgrade levels {Career.UpgradeLevels(save)}\n" +
                $"Achievements {save.achievements.Count} of {Career.All.Length}";
            profile.SetActive(true);
        }

        public void OpenAchievements()
        {
            var save = SaveData.Load(SaveData.DefaultPath);
            for (int i = 0; i < Career.All.Length; i++)
            {
                var a = Career.All[i];
                bool earned = save.achievements.Contains(a.Id);
                // Whole steps only: "9 / 10 km" until the tenth km is really done.
                double value = System.Math.Min(System.Math.Floor(a.Value(save)), a.Target);
                AchievementStates[i].text = earned ? $"+{a.Coins}  DONE" : $"{N(value)} / {N(a.Target)}";
                AchievementStates[i].color = earned ? Style.Success : Style.Silver;
                SetMeter(achievementFills[i], earned ? 1 : Career.Progress(a, save));
            }
            achievementsScreen.SetActive(true);
        }

        public void OpenDaily()
        {
            var save = SaveData.Load(SaveData.DefaultPath);
            int day = Daily.Today;
            var today = Daily.For(day);
            for (int i = 0; i < today.Length; i++)
            {
                var c = today[i];
                bool paid = Daily.Paid(c, save, day);
                double value = System.Math.Min(System.Math.Floor(Daily.Value(c, save, day)), c.Target);
                DailyGoals[2 * i].text = c.Goal.ToUpperInvariant();
                DailyGoals[2 * i + 1].text = $"+{c.Coins} COINS   +{c.Xp} XP";
                DailyStates[i].text = paid ? "DONE" : $"{N(value)} / {N(c.Target)}";
                DailyStates[i].color = paid ? Style.Success : Style.Silver;
                SetMeter(dailyFills[i], paid ? 1 : (float)(value / c.Target));
            }
            var left = System.DateTime.UtcNow.Date.AddDays(1) - System.DateTime.UtcNow;
            DailyRenews.text = $"NEW CHALLENGES IN {(int)left.TotalHours} H {left.Minutes:00} M";
            dailyScreen.SetActive(true);
        }

        // Called by the game when ranks or achievements are paid; shown one after another.
        public void Announce(List<string> lines)
        {
            bool idle = news.Count == 0 && !toast.activeSelf;
            foreach (var line in lines) news.Enqueue(line);
            if (idle) StartCoroutine(ShowNews());
        }

        IEnumerator ShowNews()
        {
            while (news.Count > 0)
            {
                ToastText.text = news.Dequeue();
                toast.transform.SetAsLastSibling();
                toast.SetActive(true);
                game.Sound.Click();
                yield return new WaitForSecondsRealtime(ToastFor);
            }
            toast.SetActive(false);
        }
    }
}
