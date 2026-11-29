using PolicePursuit.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PolicePursuit.UI
{
    // On-foot and hand-to-hand HUD and the mission result screen (GUI milestone G3, master prompt sections 9, 30-32).
    // On foot: the weapon card (name, rounds, reload bar), the opponent card (who, state, health) when one is near,
    // combo pips while a punch chain can go on, and GUARD while blocking. The result screen: complete or failed, the
    // mission and side, what happened, time, reward, coins, missions won, and what a first win unlocked.
    // shortcut: no weapon selection or aim button (you carry one weapon; aim assist does the aiming).
    public partial class GameUI
    {
        public TMP_Text WeaponName { get; private set; }
        public TMP_Text WeaponAmmo { get; private set; }
        public RectTransform ReloadFill { get; private set; }
        public GameObject OpponentCard { get; private set; }
        public TMP_Text OpponentName { get; private set; }
        public TMP_Text OpponentState { get; private set; }
        public RectTransform OpponentHealth { get; private set; }
        public int ComboLit { get; private set; }
        public GameObject GuardLabel { get; private set; }
        public const float OpponentRange = 15; // metres: the card shows for someone this close

        readonly Image[] comboPips = new Image[3];
        static readonly Color PipOff = new Color(1, 1, 1, 0.15f);

        void BuildCombatHud(Transform foot, Transform root)
        {
            var bottomRight = new Vector2(1, 0);
            var weapon = Box(foot, "Weapon", bottomRight, new Vector2(-16, 236), new Vector2(200, 32), new Color(0, 0, 0, 0.55f));
            weapon.raycastTarget = false;
            WeaponName = Label(weapon.transform, new Vector2(0, 0.5f), new Vector2(8, 1), new Vector2(110, 26), 12, TextAnchor.MiddleLeft);
            WeaponName.color = Style.Muted;
            WeaponAmmo = Label(weapon.transform, new Vector2(1, 0.5f), new Vector2(-8, 1), new Vector2(90, 30), 20, TextAnchor.MiddleRight);
            var reload = Box(weapon.transform, "Reload", new Vector2(0.5f, 0), Vector2.zero, new Vector2(200, 3), Color.clear);
            reload.raycastTarget = false;
            ReloadFill = Rect("Fill", reload.transform);
            Stretch(ReloadFill);
            var fill = ReloadFill.gameObject.AddComponent<Image>();
            fill.color = Style.Warning;
            fill.raycastTarget = false;

            for (int i = 0; i < comboPips.Length; i++)
            {
                comboPips[i] = Box(foot, "Combo", bottomRight, new Vector2(-262 - (2 - i) * 34, 172), new Vector2(28, 8), PipOff);
                comboPips[i].raycastTarget = false;
            }
            var guard = Label(foot, bottomRight, new Vector2(-378, 92), new Vector2(96, 18), 13, TextAnchor.MiddleCenter);
            guard.text = "GUARD";
            guard.color = Style.Blue;
            guard.characterSpacing = 8;
            GuardLabel = guard.gameObject;

            var card = Box(root, "Opponent", Vector2.one, new Vector2(-16, -72), new Vector2(220, 46), new Color(0, 0, 0, 0.6f));
            card.raycastTarget = false;
            card.gameObject.AddComponent<Outline>().effectColor = Style.Edge;
            OpponentCard = card.gameObject;
            OpponentName = Label(card.transform, new Vector2(0, 1), new Vector2(10, -4), new Vector2(120, 18), 12, TextAnchor.MiddleLeft);
            OpponentName.characterSpacing = 8;
            OpponentState = Label(card.transform, Vector2.one, new Vector2(-10, -4), new Vector2(90, 18), 12, TextAnchor.MiddleRight);
            var bar = Box(card.transform, "Health", new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(200, 10), new Color(1, 1, 1, 0.12f));
            bar.raycastTarget = false;
            OpponentHealth = Rect("Fill", bar.transform);
            Stretch(OpponentHealth);
            var hp = OpponentHealth.gameObject.AddComponent<Image>();
            hp.color = Style.Red;
            hp.raycastTarget = false;
        }

        public static string StateLabel(Gameplay.Suspect.State s) =>
            s == Gameplay.Suspect.State.Armed ? "ARMED" : s == Gameplay.Suspect.State.Surrendered ? "HANDS UP"
            : s == Gameplay.Suspect.State.Down ? "DOWN" : s == Gameplay.Suspect.State.Cuffed ? "CUFFED" : "";

        void TickCombat(Gameplay.OpenWorld world)
        {
            var gun = world.Gun;
            WeaponName.text = gun.Data.displayName.ToUpperInvariant();
            WeaponAmmo.text = $"{gun.Ammo} / {gun.Data.magazine}";
            WeaponAmmo.color = gun.Ammo == 0 ? Style.Red : Style.Text;
            SetMeter(ReloadFill, gun.ReloadProgress);

            var melee = world.Melee;
            ComboLit = melee.ComboShown;
            for (int i = 0; i < comboPips.Length; i++) comboPips[i].color = i < ComboLit ? Style.Warning : PipOff;
            GuardLabel.SetActive(melee.Blocking);

            var s = world.Suspect;
            bool near = s.gameObject.activeSelf && s.Now != Gameplay.Suspect.State.InCar && s.Now != Gameplay.Suspect.State.Delivered
                && Vector3.Distance(world.Walker.transform.position, s.transform.position) < OpponentRange;
            OpponentCard.SetActive(near);
            if (!near) return;
            OpponentName.text = world.PlayerIsPolice || world.Mission == null ? "SUSPECT" : "GUARD";
            OpponentState.text = StateLabel(s.Now);
            OpponentState.color = s.Now == Gameplay.Suspect.State.Armed ? Style.Red : Style.Success;
            SetMeter(OpponentHealth, s.Health.Current / s.Health.Max);
        }

        // ---------- Mission result (complete or failed) with rewards and progression ----------
        public TMP_Text ResultTitle { get; private set; }
        public TMP_Text ResultReward { get; private set; }
        public TMP_Text ResultUnlock { get; private set; }
        TMP_Text resultSub, resultTime, resultCoins, resultWon;
        GameObject nextButton;
        string nextMission;

        void BuildResult(RectTransform safe)
        {
            missionResult = Panel(safe, "Mission result", Style.Dim);
            var t = missionResult.transform;
            ResultTitle = Title(missionResult, "", 160);
            resultSub = Label(t, Middle, new Vector2(0, 112), new Vector2(620, 22), 14, TextAnchor.MiddleCenter);
            resultSub.color = Style.Silver;
            resultSub.characterSpacing = 8;
            missionResultText = Label(t, Middle, new Vector2(0, 84), new Vector2(620, 26), 17, TextAnchor.MiddleCenter);

            var card = Box(t, "Stats", Middle, new Vector2(0, 14), new Vector2(420, 100), new Color(0, 0, 0, 0.45f));
            card.raycastTarget = false;
            card.gameObject.AddComponent<Outline>().effectColor = Style.Edge;
            TMP_Text Row(string name, float y)
            {
                var label = Label(card.transform, new Vector2(0, 0.5f), new Vector2(16, y), new Vector2(180, 22), 14, TextAnchor.MiddleLeft);
                label.text = name;
                label.color = Style.Muted;
                label.characterSpacing = 6;
                return Label(card.transform, new Vector2(1, 0.5f), new Vector2(-16, y), new Vector2(200, 22), 16, TextAnchor.MiddleRight);
            }
            resultTime = Row("TIME", 34);
            ResultReward = Row("REWARD", 11);
            resultCoins = Row("COINS", -12);
            resultWon = Row("MISSIONS WON", -35);
            ResultUnlock = Label(t, Middle, new Vector2(0, -54), new Vector2(620, 24), 16, TextAnchor.MiddleCenter);
            ResultUnlock.color = Style.Success;

            MakeButton(t, "Retry", Middle, new Vector2(-120, -98), Button, () => game.StartMission(game.World.Mission.Again(false)));
            MakeButton(t, "Menu", Middle, new Vector2(120, -98), Button, game.ToMenu);
            checkpointButton = MakeButton(t, "From checkpoint", Middle, new Vector2(0, -160), new Vector2(460, 52),
                () => game.StartMission(game.World.Mission.Again(true))).transform.parent.gameObject;
            nextButton = MakeButton(t, "NEXT MISSION", Middle, new Vector2(0, -160), new Vector2(460, 52), () =>
            {
                game.ToMenu();
                OpenMission(nextMission);
            }).transform.parent.gameObject;
        }

        void ShowMissionResult()
        {
            var m = game.World.Mission;
            ResultTitle.text = m.Won ? "MISSION COMPLETE" : "MISSION FAILED";
            ResultTitle.color = m.Won ? Style.Success : Style.Red;
            resultSub.text = $"{m.Title}  -  {m.SideName(m.Side).ToUpperInvariant()}";
            missionResultText.text = m.Describe(m.Result);
            resultTime.text = Clock(m.Elapsed);
            ResultReward.text = game.LastReward > 0 ? $"+{game.LastReward}" : "-";
            ResultReward.color = game.LastReward > 0 ? Style.Warning : Style.Muted;
            var won = SaveData.Load(SaveData.DefaultPath).missionsWon;
            resultCoins.text = GameManager.TotalCoins.ToString();
            int total = Gameplay.Mission.Ids.Length * 2; // each mission on both sides
            resultWon.text = $"{won.Count} / {total}";

            int i = System.Array.IndexOf(Gameplay.Mission.Ids, m.Id);
            nextMission = i >= 0 && i + 1 < Gameplay.Mission.Ids.Length ? Gameplay.Mission.Ids[i + 1] : null;
            bool opened = m.Won && game.LastWasFirstWin && nextMission != null;
            ResultUnlock.text = opened
                ? "NEW MISSION UNLOCKED: " + Gameplay.Mission.Create(nextMission, Gameplay.Mission.Role.Police).Title : "";
            checkpointButton.SetActive(!m.Won && m.Checkpoint > 0);
            nextButton.SetActive(m.Won && nextMission != null && Gameplay.Mission.Unlocked(nextMission, won));
        }
    }
}
