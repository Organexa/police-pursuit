using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PolicePursuit.UI
{
    // Start-up (GUI milestone G5, master prompt section 5, screens 1-3): the Organexa splash, the Police Pursuit logo,
    // then a loading screen whose bar follows real work (the open-world district is built here, so the first visit
    // to it does not stall). A tap skips ahead. The game is paused underneath (GameManager.EndIntro resumes it) and
    // nothing here changes what the game shows afterwards. Runs on real time, so it works while paused.
    public partial class GameUI
    {
        public enum IntroPhase { Splash, Logo, Loading, Done }
        public IntroPhase Intro { get; private set; } = IntroPhase.Done;
        public float LoadProgress { get; private set; }
        public TMP_Text LoadStage { get; private set; }
        public const float SplashFor = 1.6f, LogoFor = 1.4f, FadeFor = 0.25f;
        // Stops the intro's clock (the device autotest holds it while a slow emulator screenshot is taken).
        public bool HoldIntro { get; set; }
        // How long the current screen has shown on the intro's own clock (it fades in over FadeFor).
        public float PhaseTime { get; private set; }
        // The first frames after start-up can take seconds; capped, one slow frame cannot use up the splash or logo.
        public const float MaxStep = 0.1f;
        public static float IntroStep(float frameTime, bool hold) => hold ? 0 : Mathf.Min(frameTime, MaxStep);

        GameObject intro, splashGroup, logoGroup, loadGroup;
        RectTransform sweep, loadFill;
        CanvasGroup introFade;
        bool skipIntro;

        void BuildIntro(RectTransform safe)
        {
            // On the canvas itself (not the safe area), so it covers the whole screen, notch included.
            intro = Panel(transform, "Intro", Style.Black);
            Destroy(intro.GetComponent<ScreenFade>()); // it fades out itself
            introFade = intro.GetComponent<CanvasGroup>(); // already added by that fade; only one is allowed
            if (introFade == null) introFade = intro.AddComponent<CanvasGroup>();
            var tap = intro.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() => skipIntro = true);

            splashGroup = Group("Splash");
            var name = Heading(splashGroup.transform, Middle, new Vector2(0, 10), new Vector2(700, 70), 40, TextAnchor.MiddleCenter);
            name.text = "ORGANEXA";
            name.characterSpacing = 24;
            var presents = Label(splashGroup.transform, Middle, new Vector2(0, -38), new Vector2(400, 20), 13, TextAnchor.MiddleCenter);
            presents.text = "PRESENTS";
            presents.color = Style.Muted;
            presents.characterSpacing = 30;
            // A light sweep across the name.
            sweep = Box(splashGroup.transform, "Sweep", Middle, new Vector2(-360, 10), new Vector2(60, 90), new Color(1, 1, 1, 0.12f)).rectTransform;
            sweep.localRotation = Quaternion.Euler(0, 0, -18);

            logoGroup = Group("Logo");
            var logo = Heading(logoGroup.transform, Middle, new Vector2(0, 14), new Vector2(760, 80), 46, TextAnchor.MiddleCenter);
            logo.text = "POLICE PURSUIT";
            logo.characterSpacing = 8;
            LightBar(logoGroup.transform, Middle, new Vector2(0, -28), 240);
            var tag = Label(logoGroup.transform, Middle, new Vector2(0, -54), new Vector2(500, 20), 13, TextAnchor.MiddleCenter);
            tag.text = "CHASE  -  ESCAPE  -  ARREST";
            tag.color = Style.Silver;
            tag.characterSpacing = 18;

            loadGroup = Group("Loading");
            var title = Heading(loadGroup.transform, Middle, new Vector2(0, 40), new Vector2(600, 40), 24, TextAnchor.MiddleCenter);
            title.text = "POLICE PURSUIT";
            var bar = Box(loadGroup.transform, "Bar", Middle, new Vector2(0, -10), new Vector2(360, 6), new Color(1, 1, 1, 0.12f));
            loadFill = Rect("Fill", bar.transform);
            Stretch(loadFill);
            loadFill.gameObject.AddComponent<Image>().color = Style.Blue;
            LoadStage = Label(loadGroup.transform, Middle, new Vector2(0, -34), new Vector2(400, 20), 13, TextAnchor.MiddleCenter);
            LoadStage.color = Style.Muted;
            LoadStage.characterSpacing = 12;
            intro.SetActive(false);
        }

        GameObject Group(string name)
        {
            var g = Rect(name, intro.transform);
            Stretch(g);
            return g.gameObject;
        }

        public void PlayIntro()
        {
            skipIntro = false;
            intro.transform.SetAsLastSibling();
            introFade.alpha = 1; // the removed ScreenFade left it at 0 (see-through)
            intro.SetActive(true);
            StartCoroutine(IntroRoutine());
        }

        IEnumerator Phase(IntroPhase phase, GameObject group, float seconds)
        {
            Intro = phase;
            splashGroup.SetActive(group == splashGroup);
            logoGroup.SetActive(group == logoGroup);
            loadGroup.SetActive(group == loadGroup);
            var fade = group.GetComponent<CanvasGroup>();
            if (fade == null) fade = group.AddComponent<CanvasGroup>(); // not ??: Unity's missing components are not plain null
            for (float t = 0; t < seconds && !skipIntro; t += IntroStep(Time.unscaledDeltaTime, HoldIntro))
            {
                PhaseTime = t;
                fade.alpha = Style.ReducedMotion ? 1 : Mathf.Clamp01(Mathf.Min(t, seconds - t) / FadeFor); // in and out
                if (phase == IntroPhase.Splash && !Style.ReducedMotion)
                    sweep.anchoredPosition = new Vector2(Mathf.Lerp(-360, 360, t / seconds), 10);
                yield return null;
            }
            fade.alpha = 1;
        }

        IEnumerator IntroRoutine()
        {
            yield return Phase(IntroPhase.Splash, splashGroup, SplashFor);
            if (!skipIntro) yield return Phase(IntroPhase.Logo, logoGroup, LogoFor);

            // Loading: each stage is real work; the bar moves when one is done.
            yield return Phase(IntroPhase.Loading, loadGroup, 0);
            SetLoad(0.15f, "BUILDING THE CITY");
            yield return null; // let the screen show before the long step
            game.PrepareWorld();
            SetLoad(1, "READY");
            yield return new WaitForSecondsRealtime(skipIntro ? 0 : 0.3f);

            for (float t = 0; t < FadeFor && !Style.ReducedMotion; t += Time.unscaledDeltaTime)
            {
                introFade.alpha = 1 - t / FadeFor;
                yield return null;
            }
            intro.SetActive(false);
            introFade.alpha = 1;
            Intro = IntroPhase.Done;
            game.EndIntro();
        }

        void SetLoad(float share, string stage)
        {
            LoadProgress = share;
            SetMeter(loadFill, share);
            LoadStage.text = stage;
        }
    }
}
