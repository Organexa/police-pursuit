using UnityEngine;
using UnityEngine.EventSystems;

namespace PolicePursuit.UI
{
    // The garage's 3D showroom (GUI milestone G4, master prompt section 10): one car at a time on a turntable in a dark
    // bay with a red and a blue light, filmed by its own camera into a RenderTexture that the garage screen shows.
    // Built far below the city, and only switched on while the garage is open, so it costs nothing elsewhere.
    // The car is the bought model when the build has it (Gameplay.Models), else the game's placeholder boxes.
    public class Showroom : MonoBehaviour
    {
        public static readonly Vector3 Place = new Vector3(0, -500, 0);
        public const float MinDistance = 5, MaxDistance = 11, Spin = 14, IdleBeforeSpin = 2.5f; // metres, degrees a second, s
        public RenderTexture Texture { get; private set; }
        public Camera Cam { get; private set; }
        public float Yaw { get; private set; } = 210;
        public float Distance { get; private set; } = 7.5f;
        public Color Paint { get; private set; }

        Transform turntable;
        Renderer body, model;
        float idleFor;

        // `low`: a smaller picture for the Low graphics preset.
        public static Showroom Create(bool low)
        {
            var root = new GameObject("Showroom").AddComponent<Showroom>();
            root.transform.position = Place;
            root.Build(low);
            root.gameObject.SetActive(false);
            return root;
        }

        void Build(bool low)
        {
            var t = transform;
            Gameplay.Shapes.Box(t, new Vector3(0, -0.05f, 0), new Vector3(30, 0.1f, 30), Gameplay.Shapes.Hex(0x0B0F17)); // floor
            Gameplay.Shapes.Box(t, new Vector3(0, 6, 9), new Vector3(30, 12, 0.2f), Gameplay.Shapes.Hex(0x0E1420));   // back wall
            // A glowing ring under the turntable, and a red and a blue light bar on the back wall.
            Gameplay.Shapes.Box(t, new Vector3(0, 0.01f, 0), new Vector3(7.2f, 0.02f, 7.2f), Style.Blue, PrimitiveType.Cylinder, glow: 0.6f);
            turntable = new GameObject("Turntable").transform;
            turntable.SetParent(t, false);
            Gameplay.Shapes.Box(turntable, new Vector3(0, 0.03f, 0), new Vector3(6.8f, 0.04f, 6.8f), Gameplay.Shapes.Hex(0x1A2230), PrimitiveType.Cylinder);
            Gameplay.Shapes.Box(t, new Vector3(-6, 2.5f, 8.8f), new Vector3(0.25f, 4, 0.1f), Style.Red, glow: 2);
            Gameplay.Shapes.Box(t, new Vector3(6, 2.5f, 8.8f), new Vector3(0.25f, 4, 0.1f), Style.Blue, glow: 2);
            Light(new Vector3(-4, 3, 2), Style.Red, 6);
            Light(new Vector3(4, 3, 2), Style.Blue, 6);
            Light(new Vector3(0, 6, -4), Color.white, 3);

            // The car: the model if the build has it (lit), else the placeholder boxes.
            var car = new GameObject("Car").transform;
            car.SetParent(turntable, false);
            car.localPosition = new Vector3(0, 0.05f, 0);
            body = Gameplay.Shapes.Box(car, new Vector3(0, 0.45f, 0), new Vector3(1.8f, 0.6f, 4), Color.white).GetComponent<Renderer>();
            Gameplay.Shapes.Box(car, new Vector3(0, 0.95f, -0.2f), new Vector3(1.5f, 0.45f, 2), Gameplay.Shapes.Hex(0x111111));
            if (Gameplay.Models.Available)
            {
                foreach (var r in car.GetComponentsInChildren<Renderer>()) r.enabled = false;
                model = Gameplay.Models.Car(car, Color.white, Gameplay.Models.PlayerLod).GetComponent<Renderer>();
            }

            Texture = new RenderTexture(low ? 640 : 1280, low ? 320 : 640, 24) { name = "Showroom", antiAliasing = low ? 1 : 4 };
            Cam = new GameObject("Showroom camera").AddComponent<Camera>();
            Cam.transform.SetParent(t, false);
            Cam.targetTexture = Texture;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = Style.Black;
            Cam.nearClipPlane = 0.1f;
            Cam.farClipPlane = 40; // the city, 500 m up, is never drawn
            Cam.fieldOfView = 35;
            Place3();
        }

        void Light(Vector3 at, Color colour, float intensity)
        {
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.localPosition = at;
            light.type = LightType.Point;
            light.color = colour;
            light.intensity = intensity;
            light.range = 14;
        }

        // Shows `paint` on the car (the driven colour, or a colour being tried).
        public void Show(Color paint)
        {
            Paint = paint;
            Gameplay.Shapes.Paint(body, paint);
            if (model != null) Gameplay.Models.Paint(model, Gameplay.Models.PlayerLod, paint);
        }

        public void Turn(float degrees)
        {
            Yaw += degrees;
            idleFor = 0;
        }

        public void Zoom(float metres)
        {
            Distance = Mathf.Clamp(Distance - metres, MinDistance, MaxDistance);
            idleFor = 0;
        }

        void LateUpdate()
        {
            idleFor += Time.unscaledDeltaTime;
            if (idleFor > IdleBeforeSpin && !Style.ReducedMotion) Yaw += Spin * Time.unscaledDeltaTime; // a slow turn when left alone
            Place3();
        }

        void Place3()
        {
            turntable.localRotation = Quaternion.Euler(0, Yaw, 0);
            Cam.transform.localPosition = new Vector3(0, 1.4f + Distance * 0.12f, -Distance);
            Cam.transform.LookAt(transform.position + Vector3.up * 0.7f);
        }

        void OnDestroy()
        {
            if (Texture != null) Texture.Release();
        }
    }

    // The showroom picture on the garage screen: drag to turn the car, mouse wheel to zoom (the screen has buttons too).
    public class ShowroomView : MonoBehaviour, IDragHandler, IScrollHandler
    {
        public Showroom Room;
        public const float DegreesPerUnit = 0.6f;

        public void OnDrag(PointerEventData e) => Room.Turn(-e.delta.x * DegreesPerUnit);
        public void OnScroll(PointerEventData e) => Room.Zoom(e.scrollDelta.y * 0.5f);
    }
}
