using PolicePursuit.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PolicePursuit.UI
{
    // Settings (GUI milestone G5, master prompt section 5, screens 33-40): one screen with tabs for graphics, audio,
    // touch controls and steering, camera, accessibility, and privacy and legal. Every option is saved (SaveData) and
    // applied at once. Replaces the old settings and controls-layout pages; nothing was removed.
    // shortcut: English only (the game has no other texts yet), so Language is shown, not chosen.
    public partial class GameUI
    {
        public static readonly string[] TabNames = { "GRAPHICS", "AUDIO", "CONTROLS", "CAMERA", "ACCESS", "PRIVACY" };
        public int SettingsTab { get; private set; }
        public static readonly string[] ViewNames = { "Chase", "Far chase", "Bonnet" };
        public TMP_Text CameraViewButton => viewText;
        public TMP_Text ReducedMotionButton => motionText;
        public Slider LookSlider => lookSlider;

        readonly GameObject[] tabPages = new GameObject[6];
        readonly Image[] tabMarks = new Image[6];
        TMP_Text presetText, blurText, controlsText, hapticsText, handText, viewText, motionText;
        Slider sound, music, tilt, sizeSlider, lookSlider;

        void BuildSettings(RectTransform safe)
        {
            settings = Panel(safe, "Settings", Style.Backdrop);
            Title(settings, "SETTINGS", 192);
            for (int i = 0; i < TabNames.Length; i++)
            {
                int tab = i;
                MakeButton(settings.transform, TabNames[i], Middle, new Vector2(-310 + i * 124, 132), new Vector2(116, 34), () => ShowTab(tab))
                    .fontSize = 14;
                tabMarks[i] = Box(settings.transform, "Tab mark", Middle, new Vector2(-310 + i * 124, 113), new Vector2(116, 3), Style.Blue);
                tabMarks[i].raycastTarget = false;
                tabPages[i] = Rect(TabNames[i] + " page", settings.transform).gameObject;
                Stretch((RectTransform)tabPages[i].transform);
            }
            var left = new Vector2(-190, 0);
            var right = new Vector2(190, 0);

            // Graphics
            var g = tabPages[0].transform;
            presetText = Toggle(g, left + new Vector2(0, 50), () => { game.CyclePreset(); RefreshSettings(); });
            Note(g, left + new Vector2(0, 14), "Low, Medium, High or Ultra");
            blurText = Toggle(g, right + new Vector2(0, 50), () => { Change(s => s.motionBlur = !s.motionBlur); RefreshSettings(); });
            Note(g, right + new Vector2(0, 14), "High and Ultra graphics only");

            // Audio
            sound = SliderRow(tabPages[1], "Sound", 70, 0, 1, v => Change(s => s.soundVolume = v), 0);
            music = SliderRow(tabPages[1], "Music", -10, 0, 1, v => Change(s => s.musicVolume = v), 0);

            // Controls: steering, haptics, which hand, button size, tutorial
            var c = tabPages[2].transform;
            controlsText = Toggle(c, left + new Vector2(0, 66), () => { Change(s => s.tiltControls = !s.tiltControls); RefreshSettings(); });
            hapticsText = Toggle(c, left + new Vector2(0, 4), () => { Change(s => s.haptics = !s.haptics); RefreshSettings(); });
            handText = Toggle(c, left + new Vector2(0, -58), () => { Change(s => s.leftHanded = !s.leftHanded); RefreshSettings(); });
            tilt = SliderRow(tabPages[2], "Tilt steering sensitivity", 86, 0.5f, 2, v => Change(s => s.tiltSensitivity = v), 190);
            sizeSlider = SliderRow(tabPages[2], "Button size (open world)", 6, MinButtonScale, MaxButtonScale, v => Change(s => s.buttonScale = v), 190);
            MakeButton(c, "Replay tutorial", Middle, right + new Vector2(0, -88), Button, game.StartTutorial);

            // Camera
            var cam = tabPages[3].transform;
            viewText = Toggle(cam, left + new Vector2(0, 50), () => { Change(s => s.cameraView = (s.cameraView + 1) % ViewNames.Length); RefreshSettings(); });
            Note(cam, left + new Vector2(0, 14), "Where a drive starts; CAM switches while driving");
            lookSlider = SliderRow(tabPages[3], "Look sensitivity (on foot)", 70, 0.5f, 2, v => Change(s => s.lookSensitivity = v), 190);

            // Accessibility
            var acc = tabPages[4].transform;
            motionText = Toggle(acc, left + new Vector2(0, 50), () => { Change(s => s.reducedMotion = !s.reducedMotion); RefreshSettings(); });
            Note(acc, left + new Vector2(0, 14), "No fades, flashing bars or spinning");
            Note(acc, right + new Vector2(0, 50), "Bigger buttons and left-handed layout:");
            Note(acc, right + new Vector2(0, 30), "the Controls tab");
            Note(acc, right + new Vector2(0, -10), "Motion blur is off unless you turn it on");

            // Privacy and legal
            var p = tabPages[5].transform;
            Note(p, left + new Vector2(0, 60), "Language: English");
            if (Ads.Configured) MakeButton(p, "Privacy & ads", Middle, left + new Vector2(0, 10), Button, ShowConsent);
            // Google Play wants the policy reachable from inside the app.
            MakeButton(p, "Privacy policy", Middle, right + new Vector2(0, 60), Button,
                () => Application.OpenURL("https://organexa.github.io/police-pursuit/privacy.html"));
            var delete = MakeButton(p, "Delete my account", Middle, right + new Vector2(0, -4), Button, AskDelete).transform.parent.gameObject;
            delete.GetComponent<Image>().color = Style.Red * 0.75f + Color.black * 0.25f;
            deleteButton = delete;

            Choice(settings, "Back", -188, CloseSettings);
            ShowTab(0);
        }

        TMP_Text Toggle(Transform page, Vector2 pos, UnityEngine.Events.UnityAction onClick) =>
            MakeButton(page, "", Middle, pos, Button, onClick);

        void Note(Transform page, Vector2 pos, string text)
        {
            var note = Label(page, Middle, pos, new Vector2(320, 20), 13, TextAnchor.MiddleCenter);
            note.text = text;
            note.color = Style.Muted;
        }

        public void ShowTab(int tab)
        {
            SettingsTab = tab;
            for (int i = 0; i < tabPages.Length; i++)
            {
                tabPages[i].SetActive(i == tab);
                tabMarks[i].color = i == tab ? Style.Blue : Color.clear;
            }
        }

        public void OpenSettings()
        {
            settingsFrom = game.State;
            var s = game.Settings;
            sound.SetValueWithoutNotify(s.soundVolume);
            music.SetValueWithoutNotify(s.musicVolume);
            tilt.SetValueWithoutNotify(s.tiltSensitivity);
            sizeSlider.SetValueWithoutNotify(s.buttonScale);
            lookSlider.SetValueWithoutNotify(s.lookSensitivity);
            RefreshSettings();
            menu.SetActive(false);
            pause.SetActive(false);
            deleteButton.SetActive(game.Auth.SignedIn);
            settings.SetActive(true);
            ShowTab(SettingsTab);
        }

        void CloseSettings() => Show(settingsFrom);

        void RefreshSettings()
        {
            var s = game.Settings;
            presetText.text = "Graphics: " + game.Preset;
            blurText.text = "Motion blur: " + (s.motionBlur ? "On" : "Off");
            controlsText.text = "Steering: " + (s.tiltControls ? "Tilt" : "Buttons");
            hapticsText.text = "Haptics: " + (s.haptics ? "On" : "Off");
            handText.text = "Hand: " + (s.leftHanded ? "Left" : "Right");
            viewText.text = "Driving view: " + ViewNames[Mathf.Clamp(s.cameraView, 0, ViewNames.Length - 1)];
            motionText.text = "Reduced motion: " + (s.reducedMotion ? "On" : "Off");
        }
    }
}
