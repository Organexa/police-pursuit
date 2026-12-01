using System;
using PolicePursuit.Core;
using UnityEngine;
using Random = System.Random;

namespace PolicePursuit.Gameplay
{
    // Sound effects and music (DESIGN §9), synthesised so there are no audio files or licences.
    // "Sound" (the listener volume) covers effects, "Music" the music; pausing the game pauses all but button clicks.
    // shortcut: placeholder synth sounds and one 8-second tune; swap for recorded tracks with the art pass.
    public class Sound : MonoBehaviour
    {
        public const int Rate = 22050;
        public const float MusicSeconds = 8; // four bars at 120 beats a minute
        const float SirenRange = 60f; // metres
        public const float AlarmRange = 150f; // the prison klaxon fades out this far from the prison

        GameManager game;
        AudioSource engine, siren, skid, ambience, alarm, effects, ui;
        AudioClip crash, coin, whoosh, click, horn, bark, splash, step, radio;
        readonly AudioSource[] music = new AudioSource[3];

        // Layer 0 (bass and kick) always plays; drums join at two stars and the lead at three, only in play
        // (an endless run, or the open world on foot or driving).
        public static float MusicGain(int layer, int wanted, bool playing) =>
            layer == 0 ? 0.35f
            : !playing ? 0
            : layer == 1 ? (wanted >= 2 ? 0.25f : 0)
            : wanted >= 3 ? 0.12f + 0.04f * (wanted - 3) : 0;

        public static float EnginePitch(float speed, float topSpeed) =>
            Mathf.Lerp(0.8f, 2f, topSpeed > 0 ? speed / topSpeed : 0);

        // Open-world car: five gears, as fractions of top speed. The pitch climbs through each gear and drops at the change.
        public static readonly float[] GearTops = { 0.15f, 0.3f, 0.48f, 0.7f, 1f };
        public static int Gear(float speed, float topSpeed)
        {
            float f = topSpeed > 0 ? Mathf.Clamp01(Mathf.Abs(speed) / topSpeed) : 0;
            int g = 0;
            while (g < GearTops.Length - 1 && f > GearTops[g]) g++;
            return g;
        }

        // Engine speed for the dashboard, from the same gear model as the sound: idle at the bottom of each gear,
        // the red line at its top, so the needle drops at every change.
        public const float IdleRpm = 900, RedlineRpm = 7000;
        public static float Rpm(float speed, float topSpeed)
        {
            int g = Gear(speed, topSpeed);
            float f = topSpeed > 0 ? Mathf.Clamp01(Mathf.Abs(speed) / topSpeed) : 0;
            float low = g == 0 ? 0 : GearTops[g - 1];
            return Mathf.Lerp(IdleRpm, RedlineRpm, Mathf.Clamp01((f - low) / (GearTops[g] - low)));
        }

        public static float GearPitch(float speed, float topSpeed)
        {
            int g = Gear(speed, topSpeed);
            float f = topSpeed > 0 ? Mathf.Clamp01(Mathf.Abs(speed) / topSpeed) : 0;
            float low = g == 0 ? 0 : GearTops[g - 1];
            return 0.8f + 0.12f * g + 0.9f * (f - low) / (GearTops[g] - low);
        }

        // Louder as the police get closer, silent beyond SirenRange.
        public static float SirenVolume(float distance) => Mathf.Clamp01(1 - distance / SirenRange);

        // Metres between footsteps: longer strides when running.
        public static float StepLength(float speed) => 0.5f + 0.12f * speed;

        // Counted for tests: footsteps heard and open-world crashes (hits that cost the car condition).
        public int Steps { get; private set; }
        public int Crashes { get; private set; }
        public int Radios { get; private set; } // radio blips before mission lines

        // Ducking: every level is set in Update below, which is this game's mixer (a Unity AudioMixer is an asset that
        // can only be made in the editor). While a dispatch line is on screen the music and the city ambience fade to
        // Duck of their level, over about a quarter of a second, so the radio stands out; then they come back.
        public const float Duck = 0.35f, DuckRate = 3; // level, and how much of the full level it moves per second
        public float Ducking { get; private set; } = 1;
        float lastCondition = -1, stepDistance;
        string lastLine;

        public void Init(GameManager manager)
        {
            game = manager;
            engine = Source(Clip("engine", 1f, Engine), true);
            siren = Source(Clip("siren", 1f, Siren), true);
            skid = Source(Clip("skid", 1f, Skid()), true);
            ambience = Source(Clip("ambience", 4f, Ambience()), true);
            alarm = Source(Clip("alarm", 1f, Klaxon), true);
            effects = Source(null, false);
            ui = Source(null, false);
            ui.ignoreListenerPause = true; // buttons on the pause screen still click

            var layers = new[] { Clip("music-bass", MusicSeconds, Bass), Clip("music-drums", MusicSeconds, Drums()),
                Clip("music-lead", MusicSeconds, Lead) };
            // Same length and started in the same frame, so they stay in step.
            for (int i = 0; i < music.Length; i++)
            {
                music[i] = Source(layers[i], true);
                music[i].ignoreListenerVolume = true; // has its own slider
            }

            crash = Clip("crash", 0.4f, Crash());
            coin = Clip("coin", 0.18f, Coin);
            whoosh = Clip("whoosh", 0.3f, Whoosh());
            click = Clip("click", 0.04f, t => Tone(660, t) * (1 - t / 0.04f));
            // Two-note car horn, faded in and out so it does not click.
            // Two short gruff yaps: a falling tone roughened with noise.
            var yap = new Random(3);
            bark = Clip("bark", 0.32f, t =>
            {
                float local = t % 0.16f;
                float pitch = Mathf.Lerp(520, 260, local / 0.16f);
                return (Tone(pitch, local) * 0.6f + (float)(yap.NextDouble() * 2 - 1) * 0.4f) * Mathf.Exp(-14 * local);
            });
            var drops = new Random(4);
            splash = Clip("splash", 0.35f, t => (float)(drops.NextDouble() * 2 - 1) * 0.5f * Mathf.Exp(-9 * t) * Mathf.Min(1, t * 60));
            // A soft thud: low tone plus a click of grit, gone in a tenth of a second.
            var grit = new Random(5);
            step = Clip("step", 0.12f, t => (0.6f * Tone(90, t) + 0.4f * (float)(grit.NextDouble() * 2 - 1)) * Mathf.Exp(-40 * t));
            // Radio key-up: a burst of static, then two short beeps.
            var hiss = new Random(7);
            radio = Clip("radio", 0.3f, t => t < 0.1f ? 0.4f * (float)(hiss.NextDouble() * 2 - 1)
                : (t % 0.1f) < 0.06f ? 0.4f * Tone(1800, t) : 0);
            horn = Clip("horn", 0.45f, t => (Tone(415, t) + Tone(523, t)) * 0.35f * Mathf.Min(1, t * 40, (0.45f - t) * 20));
        }

        public void Hit() => effects.PlayOneShot(crash, 0.8f);
        public void CoinPickup() => effects.PlayOneShot(coin, 0.5f);
        public void NearMiss() => effects.PlayOneShot(whoosh, 0.6f);
        public void Click() => ui.PlayOneShot(click, 0.5f);
        public void Horn() => effects.PlayOneShot(horn, 0.7f);
        public void Bark() => effects.PlayOneShot(bark, 0.6f);
        public void Splash() => effects.PlayOneShot(splash, 0.5f);

        void Update()
        {
            if (game == null) return;
            bool driving = game.State == GameState.Run;
            var car = game.Player;
            var world = game.State == GameState.FreeRoam ? game.World : null;
            bool roamDriving = world != null && !world.OnFoot && !world.Car.Wrecked;
            engine.volume = driving || roamDriving ? 0.25f : 0;
            engine.pitch = roamDriving ? GearPitch(world.Car.Speed, VehicleController.TopSpeed) : EnginePitch(car.Speed, car.TopSpeed);
            float sirenAt = driving ? game.Traffic.NearestCop(car.transform.position) : float.MaxValue;
            if (world != null) // your own siren is right on top of you; the chaser's fades with distance
                sirenAt = world.SirenOn ? 0 : world.Police.gameObject.activeSelf ? world.PoliceDistance : float.MaxValue;
            siren.volume = 0.35f * SirenVolume(sirenAt);
            skid.volume = roamDriving && (world.Car.Sliding(0, out _) || world.Car.Sliding(1, out _)) ? 0.3f : 0;
            var m = world?.Mission;
            bool radioLine = m != null && !string.IsNullOrEmpty(m.Message) && m.Elapsed < m.MessageUntil;
            Ducking = Mathf.MoveTowards(Ducking, radioLine ? Duck : 1, DuckRate * Time.unscaledDeltaTime);
            ambience.volume = world != null ? 0.15f * Ducking : 0;
            float alarmAt = world != null && world.AlarmOn
                ? Vector3.Distance(world.Player.position, world.transform.TransformPoint(OpenWorld.PrisonCentre)) : float.MaxValue;
            alarm.volume = 0.3f * Mathf.Clamp01(1 - alarmAt / AlarmRange);
            Roam(world);
            int wanted = world != null ? world.Wanted : game.Wanted;
            for (int i = 0; i < music.Length; i++)
                music[i].volume = game.Settings.musicVolume * MusicGain(i, wanted, driving || world != null) * Ducking;
        }

        // Open world: a crash sound whenever the car loses condition, footsteps while walking on the ground.
        void Roam(OpenWorld world)
        {
            if (world == null) { lastCondition = -1; stepDistance = 0; lastLine = null; return; }
            string line = world.Mission?.Message;
            if (!string.IsNullOrEmpty(line) && line != lastLine) { effects.PlayOneShot(radio, 0.5f); Radios++; }
            lastLine = line;
            float condition = world.Car.Condition;
            if (condition < lastCondition) { Hit(); Crashes++; }
            lastCondition = condition;

            var walker = world.OnFoot ? world.Walker : null;
            if (walker == null || !walker.Body.isGrounded || walker.Speed < 0.5f) { stepDistance = 0; return; }
            stepDistance += walker.Speed * Time.deltaTime;
            if (stepDistance < StepLength(walker.Speed)) return;
            stepDistance = 0;
            effects.PlayOneShot(step, 0.4f);
            Steps++;
        }

        AudioSource Source(AudioClip loop, bool looping)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = loop;
            source.loop = looping;
            if (looping)
            {
                source.volume = 0;
                source.Play();
            }
            return source;
        }

        static AudioClip Clip(string name, float seconds, Func<float, float> wave)
        {
            var samples = Samples(seconds, wave);
            var clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public static float[] Samples(float seconds, Func<float, float> wave)
        {
            var samples = new float[(int)(Rate * seconds)];
            for (int i = 0; i < samples.Length; i++) samples[i] = Mathf.Clamp(wave((float)i / Rate), -1, 1);
            return samples;
        }

        static float Tone(float hz, float t) => Mathf.Sin(2 * Mathf.PI * hz * t);

        // The two loops are one second long and use whole cycles per second, so they repeat without a click.
        public static float Engine(float t) => 0.5f * Tone(55, t) + 0.3f * Tone(110, t) + 0.2f * Tone(165, t);

        // 750 Hz swinging by 150 Hz once a second (the phase is the integral of that frequency).
        public static float Siren(float t) =>
            0.6f * Mathf.Sin(2 * Mathf.PI * 750 * t + 150 * (1 - Mathf.Cos(2 * Mathf.PI * t)));

        // Prison klaxon: two harsh tones, half a second each (whole cycles in each half, so neither joins clicks).
        public static float Klaxon(float t)
        {
            float hz = t % 1f < 0.5f ? 600 : 800;
            return 0.45f * Tone(hz, t) + 0.2f * Tone(3 * hz, t);
        }

        // A minor, F, C, G: one chord per two-second bar (root in Hz, semitones to its third).
        static readonly (float root, int third)[] Chords = { (110f, 3), (87.31f, 4), (130.81f, 4), (98f, 4) };

        static (float root, int third) Chord(float t) => Chords[(int)(t / 2) % Chords.Length];

        // Every note fades in and out inside its own slot, so neither notes nor the loop point click.
        static float Note(float t, float length)
        {
            float into = t % length;
            return Mathf.Min(1, into / 0.005f) * (1 - into / length);
        }

        // Eighth-note bass with a kick drum on every beat.
        public static float Bass(float t)
        {
            float root = Chord(t).root, into = t % 0.25f, beat = t % 0.5f;
            float bass = (Tone(root, into) + 0.5f * Tone(2 * root, into) + 0.25f * Tone(3 * root, into)) * Note(t, 0.25f);
            // The pitch drops from 120 Hz to 50 Hz: the phase is the integral of that fall.
            float kick = Mathf.Sin(2 * Mathf.PI * (50 * beat + 70 * (1 - Mathf.Exp(-30 * beat)) / 30)) * Note(t, 0.5f);
            return 0.35f * bass + 0.6f * kick * Mathf.Exp(-10 * beat);
        }

        // Snare on beats two and four, hi-hat between the beats.
        public static Func<float, float> Drums()
        {
            var random = new Random(3);
            return t =>
            {
                float noise = (float)(random.NextDouble() * 2 - 1);
                float snare = (t + 0.5f) % 1f, hat = (t + 0.25f) % 0.5f;
                return noise * (0.6f * Mathf.Exp(-18 * snare) + 0.35f * Mathf.Exp(-60 * hat)) * Note(t, 0.25f);
            };
        }

        // Sixteenth-note arpeggio two octaves above the bass.
        public static float Lead(float t)
        {
            var chord = Chord(t);
            int step = (int)(t / 0.125f) % 4;
            int semitones = step == 0 ? 0 : step == 1 ? chord.third : step == 2 ? 7 : 12;
            float hz = 4 * chord.root * Mathf.Pow(2, semitones / 12f), into = t % 0.125f;
            return (0.6f * Tone(hz, into) + 0.2f * Tone(2 * hz, into)) * Note(t, 0.125f);
        }

        static float Coin(float t) => 0.6f * Tone(t < 0.06f ? 990 : 1320, t) * (1 - t / 0.18f);

        static Func<float, float> Crash()
        {
            var random = new Random(1);
            return t => (float)(random.NextDouble() * 2 - 1) * Mathf.Exp(-8 * t);
        }

        // Tyre squeal: a wavering 1.1 kHz whine over hiss. Whole cycles per second, so the loop does not click.
        static Func<float, float> Skid()
        {
            var random = new Random(6);
            return t => 0.35f * Mathf.Sin(2 * Mathf.PI * 1100 * t + 3 * Mathf.Sin(2 * Mathf.PI * 7 * t))
                + 0.15f * (float)(random.NextDouble() * 2 - 1);
        }

        // City at night: wind (smoothed noise) over a low traffic rumble that swells twice a loop.
        // shortcut: the noise does not line up at the loop point (a faint seam every 4 s); swap for a recording later.
        static Func<float, float> Ambience()
        {
            var random = new Random(8);
            float wind = 0;
            return t =>
            {
                wind += 0.02f * ((float)(random.NextDouble() * 2 - 1) - wind);
                float rumble = Tone(48, t) * (0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * 0.5f * t));
                return 4 * wind + 0.25f * rumble;
            };
        }

        static Func<float, float> Whoosh()
        {
            var random = new Random(2);
            float smooth = 0;
            return t =>
            {
                smooth += 0.15f * ((float)(random.NextDouble() * 2 - 1) - smooth); // soften the hiss
                return 2 * smooth * Mathf.Sin(Mathf.PI * t / 0.3f);
            };
        }
    }
}
