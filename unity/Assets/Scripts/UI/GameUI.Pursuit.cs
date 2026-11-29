using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PolicePursuit.UI
{
    // Pursuit HUD (GUI milestone G2, master prompt sections 8, 11 and 28): the objective panel with the mission clock and
    // wanted stars, dispatch and crew lines on a radio bar, a status line (your target as police, the police as the one
    // running), mission progress, roadblock and spike warnings, and goal pads, roadblocks and the suspect on the map.
    // Police and jailbreaker modes share the layout and differ in accent colour (UITheme). Every value is read from the game.
    // shortcut: no backup-unit status or separate emergency-light switch (the game has neither: lights follow the siren),
    // and no full-screen map yet (the minimap has no waypoint routing to drive).
    public partial class GameUI
    {
        public UITheme Theme { get; private set; }
        public TMP_Text ObjectiveText => objectiveText;
        public TMP_Text TimerText { get; private set; }
        public TMP_Text StatusText => speedText;
        public GameObject RadioPanel { get; private set; }
        public TMP_Text RadioWho { get; private set; }
        public TMP_Text RadioLine { get; private set; }
        public TMP_Text AlertText { get; private set; }
        public RectTransform ProgressFill { get; private set; }
        public int StarsLit { get; private set; }
        public RectTransform MapBlock { get; private set; }
        public RectTransform MapSuspect { get; private set; }
        public int MapPadCount { get; private set; }

        public const float AlertRange = 200; // metres ahead a roadblock or spike strip is announced
        static readonly Color StarOff = new Color(1, 1, 1, 0.15f);
        readonly Image[] wantedStars = new Image[5];
        int firstMarker; // map child index the moving markers start at; goal pads go under them
        readonly List<RectTransform> mapPads = new List<RectTransform>();
        Image objectiveStripe;
        TMP_Text progressLabel;
        RectTransform mapRoot;
        Gameplay.SpikeStrip[] strips;

        void BuildPursuitHud(Transform root)
        {
            var top = new Vector2(0.5f, 1);
            var panel = Box(root, "Objective", top, new Vector2(0, -10), new Vector2(480, 32), new Color(Style.Black.r, Style.Black.g, Style.Black.b, 0.8f));
            panel.raycastTarget = false;
            panel.gameObject.AddComponent<Outline>().effectColor = Style.Edge;
            objectiveStripe = Box(panel.transform, "Stripe", new Vector2(0, 0.5f), Vector2.zero, new Vector2(4, 32), Style.Blue);
            objectiveStripe.raycastTarget = false;
            objectiveText = Label(panel.transform, new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(330, 30), 16, TextAnchor.MiddleLeft);
            objectiveText.textWrappingMode = TextWrappingModes.NoWrap;
            objectiveText.overflowMode = TextOverflowModes.Ellipsis;
            for (int i = 0; i < wantedStars.Length; i++)
            {
                wantedStars[i] = Box(panel.transform, "Star", new Vector2(1, 0.5f), new Vector2(-72 - (4 - i) * 14, 0), new Vector2(9, 9), StarOff);
                wantedStars[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 45); // a diamond
                wantedStars[i].raycastTarget = false;
            }
            TimerText = Label(panel.transform, new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(56, 30), 17, TextAnchor.MiddleRight);

            var radio = Box(root, "Radio", top, new Vector2(0, -48), new Vector2(520, 40), new Color(0, 0, 0, 0.7f));
            radio.raycastTarget = false;
            RadioPanel = radio.gameObject;
            RadioWho = Label(radio.transform, new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(90, 24), 12, TextAnchor.MiddleLeft);
            RadioWho.characterSpacing = 8;
            RadioLine = Label(radio.transform, new Vector2(0, 0.5f), new Vector2(100, 0), new Vector2(412, 38), 13, TextAnchor.MiddleLeft);
            RadioLine.overflowMode = TextOverflowModes.Ellipsis; // wraps onto a second line first

            AlertText = Label(root, top, new Vector2(0, -94), new Vector2(520, 24), 16, TextAnchor.MiddleCenter);
            AlertText.color = Style.Warning;
            AlertText.characterSpacing = 4;
            // A dark edge keeps the status line and alerts readable over lit windows.
            foreach (var t in new[] { AlertText, speedText }) { t.outlineWidth = 0.2f; t.outlineColor = new Color32(0, 0, 0, 230); }

            ProgressFill = Meter(root, "Progress", new Vector2(16, -96), Style.Blue);
            progressLabel = ProgressFill.parent.GetComponentInChildren<TMP_Text>();
        }

        // "Dispatch: stolen car heading north" -> ("DISPATCH", "stolen car heading north"); no speaker -> ("", line).
        public static (string who, string line) SplitSpeaker(string message)
        {
            if (string.IsNullOrEmpty(message)) return ("", "");
            int colon = message.IndexOf(':');
            if (colon <= 0 || colon > 16) return ("", message);
            return (message.Substring(0, colon).Trim().ToUpperInvariant(), message.Substring(colon + 1).Trim());
        }

        // Seconds left as m:ss, never negative.
        public static string Clock(float seconds)
        {
            int s = Mathf.CeilToInt(Mathf.Max(0, seconds));
            return $"{s / 60}:{s % 60:00}";
        }

        void TickPursuit(Gameplay.OpenWorld world)
        {
            var theme = UITheme.For(world);
            if (theme != Theme)
            {
                Theme = theme;
                objectiveStripe.color = theme.Accent;
                RadioWho.color = theme.Accent;
                ProgressFill.GetComponent<Image>().color = theme.Accent;
            }
            var m = world.Mission;
            bool police = world.PlayerIsPolice;
            objectiveText.text = world.Objective;
            TimerText.text = m == null ? "" : Clock(m.TimeLimit - m.Elapsed);

            StarsLit = police ? 0 : world.Wanted;
            for (int i = 0; i < wantedStars.Length; i++)
            {
                wantedStars[i].gameObject.SetActive(!police);
                wantedStars[i].color = i < StarsLit ? Style.Red : StarOff;
            }

            bool talking = m != null && m.Elapsed < m.MessageUntil && !string.IsNullOrEmpty(m.Message);
            RadioPanel.SetActive(talking);
            if (talking)
            {
                var (who, line) = SplitSpeaker(m.Message);
                RadioWho.text = who == "" ? "RADIO" : who;
                RadioLine.text = line;
            }

            ProgressFill.parent.gameObject.SetActive(m != null);
            if (m != null)
            {
                SetMeter(ProgressFill, m.Progress(world));
                progressLabel.text = police ? "Pursuit" : "Escape";
            }
            speedText.text = StatusLine(world, out var colour);
            speedText.color = colour;
            string hazard = police ? "" : Alert(world), notes = Notes(world);
            AlertText.text = hazard != "" ? hazard : notes;
            AlertText.color = hazard != "" ? Style.Warning : Style.Silver;
        }

        // The one main fact, short enough to stay clear of the objective panel. Police: your target and how far (once the
        // suspect is in the car, the station). Running: the nearest police (green far, amber within losing range, red close).
        string StatusLine(Gameplay.OpenWorld world, out Color colour)
        {
            colour = Style.Text;
            if (world.PlayerIsPolice)
            {
                if (world.Suspect.Now == Gameplay.Suspect.State.InCar)
                    return $"STATION {Mathf.RoundToInt(Vector3.Distance(world.Player.position, world.transform.TransformPoint(Gameplay.OpenWorld.Station)))} m";
                var target = world.Target;
                if (target == null) return "";
                bool stopped = target == world.Fleer.transform && !world.Fleer.enabled;
                return $"TARGET {Mathf.RoundToInt(Vector3.Distance(world.Player.position, target.position))} m"
                    + (target == world.Suspect.transform ? "  ON FOOT" : stopped ? "  STOPPED" : "");
            }
            float d = world.PoliceDistance;
            colour = d < 40 ? Style.Red : d < Gameplay.OpenWorld.LoseRange ? Style.Warning : Style.Success;
            return $"POLICE {Mathf.RoundToInt(d)} m";
        }

        // The rest, on the alert row when no roadblock or spikes need it: the car, the helicopter, losing the police.
        public static string NotesFor(bool wrecked, bool punctured, string sky, float losing)
        {
            var parts = new List<string>();
            if (wrecked) parts.Add("CAR WRECKED: GET OUT");
            if (punctured) parts.Add("TYRES BLOWN");
            if (sky != "") parts.Add(sky);
            if (losing >= 0.01f) parts.Add($"LOSING THEM {Mathf.RoundToInt(losing * 100)}%"); // not "0%"
            return string.Join("   ", parts);
        }

        string Notes(Gameplay.OpenWorld world)
        {
            var heli = world.Heli;
            string sky = world.PlayerIsPolice || !heli.Overhead ? "" : !heli.CanSee ? "HELICOPTER LOST YOU"
                : heli.InBeam(world.Player.position) ? "IN THE SEARCHLIGHT" : "HELICOPTER";
            bool driving = !world.OnFoot;
            return NotesFor(driving && world.Car.Wrecked, driving && world.Punctured, sky, world.PlayerIsPolice ? 0 : world.LoseProgress);
        }

        // A roadblock ahead of you within AlertRange, else the nearest spike strip ahead.
        string Alert(Gameplay.OpenWorld world)
        {
            if (strips == null)
                strips = new[] { world.Spikes, world.HeliSpikes, world.TunnelSpikes, world.BridgeSpikes,
                    world.JunctionSpikes.Strips[0], world.JunctionSpikes.Strips[1] };
            var p = world.Player;
            float Ahead(Vector3 local)
            {
                var to = world.transform.TransformPoint(local) - p.position;
                to.y = 0;
                return Vector3.Dot(to, p.forward) > 0 ? to.magnitude : float.MaxValue;
            }
            float block = world.Block.Active && !world.Block.Chasing ? Ahead(world.Block.Centre) : float.MaxValue;
            float spike = float.MaxValue;
            foreach (var s in strips)
                if (s.Active) spike = Mathf.Min(spike, Ahead(s.Centre));
            // A roadblock lays its own strip just before it: name the roadblock, and the spikes in front of it.
            if (block < AlertRange) return $"ROADBLOCK AHEAD  {Mathf.RoundToInt(block)} m" + (spike < block ? "  + SPIKES" : "");
            if (spike < AlertRange) return $"SPIKE STRIP AHEAD  {Mathf.RoundToInt(spike)} m";
            return "";
        }

        // Map extras: goal pads (green), an active roadblock (red bar) and the suspect on foot (orange).
        void BuildMapMarkers(RectTransform map)
        {
            mapRoot = map;
            firstMarker = MapFleer.GetSiblingIndex();
            MapBlock = Box(map, "Roadblock", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 4), Style.Red).rectTransform;
            MapSuspect = Box(map, "Suspect", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6, 6), Gameplay.Shapes.Hex(0xFF8A00)).rectTransform;
            MapBlock.GetComponent<Image>().raycastTarget = MapSuspect.GetComponent<Image>().raycastTarget = false;
            MapPlayer.SetAsLastSibling(); // you on top
        }

        void TickMapMarkers(Gameplay.OpenWorld world)
        {
            MapPadCount = world.PadCount;
            while (mapPads.Count < MapPadCount)
            {
                var pad = Box(mapRoot, "Goal", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8, 8), Style.Success).rectTransform;
                pad.GetComponent<Image>().raycastTarget = false;
                pad.SetSiblingIndex(firstMarker); // under the moving markers
                mapPads.Add(pad);
            }
            for (int i = 0; i < mapPads.Count; i++)
            {
                mapPads[i].gameObject.SetActive(i < MapPadCount);
                if (i < MapPadCount) mapPads[i].anchoredPosition = MapPoint(world, world.transform.TransformPoint(world.PadAt(i)));
            }
            bool block = world.Block.Active;
            MapBlock.gameObject.SetActive(block);
            if (block)
            {
                MapBlock.anchoredPosition = MapPoint(world, world.transform.TransformPoint(world.Block.Centre));
                var dir = Gameplay.PoliceChase.Centre(world.Block.To) - Gameplay.PoliceChase.Centre(world.Block.From);
                MapBlock.localRotation = Quaternion.Euler(0, 0, Mathf.Abs(dir.x) > Mathf.Abs(dir.z) ? 90 : 0); // across the road
            }
            var suspect = world.Suspect;
            bool showSuspect = world.PlayerIsPolice && suspect.gameObject.activeSelf && suspect.Now != Gameplay.Suspect.State.InCar;
            MapSuspect.gameObject.SetActive(showSuspect);
            if (showSuspect) MapSuspect.anchoredPosition = MapPoint(world, suspect.transform.position);
        }
    }
}
