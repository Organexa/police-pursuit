using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PolicePursuit.UI
{
    // The look from the GUI master prompt (docs/GUI-MASTER-PROMPT.md section 4): black and graphite, brushed metal,
    // police red and electric blue, dashboard type. Textures are made in code (no art files); fonts are Orbitron
    // (headings, digits) and Rajdhani (text), both SIL Open Font License, as TextMeshPro assets made by Editor/TextSetup.cs.
    public static class Style
    {
        public static readonly Color Black = Gameplay.Shapes.Hex(0x080C14); // primary background
        public static readonly Color Graphite = Gameplay.Shapes.Hex(0x141C28); // secondary background
        public static readonly Color Blue = Gameplay.Shapes.Hex(0x168BFF); // police blue
        public static readonly Color Red = Gameplay.Shapes.Hex(0xFF304F); // police red
        public static readonly Color Silver = Gameplay.Shapes.Hex(0xB8C4D0); // metallic silver
        public static readonly Color Text = Gameplay.Shapes.Hex(0xF5F7FA);
        public static readonly Color Success = Gameplay.Shapes.Hex(0x22C55E);
        public static readonly Color Warning = Gameplay.Shapes.Hex(0xFFB020);
        public static readonly Color Steel = Gameplay.Shapes.Hex(0x2A3546); // buttons and bars, multiplied by the metal sprite
        public static readonly Color Edge = new Color(0.72f, 0.77f, 0.82f, 0.45f); // silver hairline round buttons
        public static readonly Color Muted = new Color(0.72f, 0.77f, 0.82f, 0.85f); // secondary text
        public static readonly Color Backdrop = new Color(0.031f, 0.047f, 0.078f, 0.96f); // full screens
        public static readonly Color Dim = new Color(0.031f, 0.047f, 0.078f, 0.82f); // over the game

        // Accessibility: no screen fades, flashing light bars, press animations or showroom spin (Settings > Accessibility).
        public static bool ReducedMotion;

        static TMP_FontAsset heading, body;
        static Sprite metal, fade;

        public static TMP_FontAsset Heading => heading != null ? heading : heading = Load("UIFonts/Orbitron SDF");
        public static TMP_FontAsset Body => body != null ? body : body = Load("UIFonts/Rajdhani-SemiBold SDF");

        // TMP's own default font if the editor has not made ours yet (a first import), so text still shows;
        // nothing (TMP's choice) if even its settings are missing.
        static TMP_FontAsset Load(string path)
        {
            var f = Resources.Load<TMP_FontAsset>(path);
            if (f != null) return f;
            var settings = Resources.Load<TMP_Settings>("TMP Settings");
            return settings != null ? TMP_Settings.defaultFontAsset : null;
        }

        // Brushed metal: light at the top, darker below, with faint horizontal streaks.
        public static Sprite Metal => metal != null ? metal : metal = MakeMetal();

        static Sprite MakeMetal()
        {
            const int w = 8, h = 64;
            var random = new System.Random(3); // same streaks every time
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = Mathf.Lerp(0.7f, 1f, y / (h - 1f)) * (1 + ((float)random.NextDouble() - 0.5f) * 0.1f);
                byte b = (byte)Mathf.Clamp(v * 255, 0, 255);
                for (int x = 0; x < w; x++) px[y * w + x] = new Color32(b, b, b, 255);
            }
            return Sprite.Create(Texture(w, h, px), new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        // Opaque on the left, clear on the right: the scene shows beside a menu column.
        public static Sprite FadeRight => fade != null ? fade : fade = MakeFade();

        static Sprite MakeFade()
        {
            const int w = 64;
            var px = new Color32[w];
            for (int x = 0; x < w; x++)
                px[x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(1.3f - 1.3f * x / (w - 1f))));
            return Sprite.Create(Texture(w, 1, px), new Rect(0, 0, w, 1), new Vector2(0.5f, 0.5f));
        }

        static Texture2D Texture(int w, int h, Color32[] px)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px);
            tex.Apply(false, true); // no CPU copy kept
            return tex;
        }
    }

    // Press feedback that leaves the button's own scale alone (the controls layout setting owns it): the label shrinks a
    // little, the fill takes on blue and the edge lights up, eased in real time so it also works while paused.
    public class ButtonFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Image Fill;
        public Outline Edge;
        public Transform Label;
        public const float PressedScale = 0.92f, Speed = 18;
        bool down, ready;
        float t; // 0 idle .. 1 pressed
        Color idle; // the fill as built: a red delete button stays red

        public bool Pressed => down;
        public void OnPointerDown(PointerEventData e) => down = true;
        public void OnPointerUp(PointerEventData e) => down = false;
        public void OnPointerExit(PointerEventData e) => down = false;

        void Start()
        {
            idle = Fill.color;
            ready = true;
        }

        void OnDisable()
        {
            down = false;
            t = 0;
            if (ready) Apply();
        }

        void Update()
        {
            float goal = down ? 1 : 0;
            if (!ready || t == goal) return;
            t = Mathf.MoveTowards(t, goal, Speed * Time.unscaledDeltaTime);
            Apply();
        }

        void Apply()
        {
            Label.localScale = Vector3.one * (Style.ReducedMotion ? 1 : Mathf.Lerp(1, PressedScale, t));
            Fill.color = Color.Lerp(idle, Color.Lerp(idle, Style.Blue, 0.55f), t);
            Edge.effectColor = Color.Lerp(Style.Edge, Style.Blue, t);
        }
    }

    // Screens fade in (0.2 s, real time) instead of popping.
    public class ScreenFade : MonoBehaviour
    {
        public const float Duration = 0.2f;
        CanvasGroup group;

        void OnEnable()
        {
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = Style.ReducedMotion ? 1 : 0;
        }

        void Update()
        {
            if (group.alpha < 1) group.alpha = Mathf.Min(1, group.alpha + Time.unscaledDeltaTime / Duration);
        }
    }

    // Two lamps of a police light bar flashing in turn (real time, so it also runs on paused screens).
    public class LightFlash : MonoBehaviour
    {
        public Image A, B;
        public const float Period = 0.9f; // seconds for a full red-blue cycle
        Color a, b;

        void Start()
        {
            a = A.color;
            b = B.color;
        }

        void Update()
        {
            float t = Style.ReducedMotion ? 1 : Mathf.PingPong(Time.unscaledTime * 2 / Period, 1); // steady when reduced
            A.color = Color.Lerp(a * 0.3f, a, t);
            B.color = Color.Lerp(b, b * 0.3f, t);
        }
    }
}
