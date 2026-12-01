using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace PolicePursuit.Gameplay
{
    // An animated character standing in for a capsule figure (milestone 5): a model from Resources/Characters
    // (Quaternius "Ultimate Modular Men", CC0; import settings in Editor/CharacterImport.cs) that plays one of its own
    // clips at a time, cross-fading from the one before. Clips that do not loop hold their last frame.
    // Runs on game time, so it stops while the game is paused.
    public class CharacterModel : MonoBehaviour
    {
        public const float Fade = 0.15f;
        public string Playing { get; private set; }
        readonly Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable now, before;
        float fadeLeft;

        // The clip's own name without the armature prefix some exporters add ("CharacterArmature|Run" -> "Run").
        public static string Short(string clip) => clip.Substring(clip.LastIndexOf('|') + 1);

        // `name` scaled to `height` metres with its feet at the parent's origin; null if the model is not in the build.
        public static CharacterModel Load(Transform parent, string name, float height)
        {
            var source = Resources.Load<GameObject>("Characters/" + name);
            if (source == null) return null;
            var go = Instantiate(source, parent, false);
            go.name = name;
            var model = go.AddComponent<CharacterModel>();
            model.Fit(height);
            foreach (var clip in Resources.LoadAll<AnimationClip>("Characters/" + name))
                if (!clip.name.StartsWith("__")) model.clips[Short(clip.name)] = clip; // not the editor's preview clips
            var animator = go.GetComponentInChildren<Animator>();
            if (animator == null) animator = go.AddComponent<Animator>();
            model.Init(animator);
            return model;
        }

        // A skinned mesh's bounds only fit its pose once it has been animated, so the height is measured in the first
        // LateUpdate, with bounds worked out from the posed mesh just for that frame.
        float fitTo;

        void Fit(float height)
        {
            fitTo = height;
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>()) r.updateWhenOffscreen = true;
        }

        void LateUpdate()
        {
            if (fitTo <= 0) return;
            var renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                var bounds = renderers[0].bounds;
                foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                if (bounds.size.y > 0.01f) transform.localScale *= fitTo / bounds.size.y;
            }
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>()) r.updateWhenOffscreen = false;
            fitTo = 0;
        }

        void Init(Animator animator)
        {
            animator.applyRootMotion = false; // the walker's controller moves it
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            graph = PlayableGraph.Create(name);
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            AnimationPlayableOutput.Create(graph, "Animation", animator).SetSourcePlayable(mixer);
            graph.Play();
        }

        public bool Has(string clip) => clips.ContainsKey(clip);

        // Handcuffs: the pack has no cuffed clip, so after the clip has posed the arms (call from LateUpdate) the upper
        // arms are turned to hang down and back and the forearms to meet behind the back.
        Transform[] arms; // upper, lower, wrist; left then right
        // Where the wrists ended up right after the last HandsBehind (the clip moves them again before the next frame's
        // LateUpdate, so tests read these instead of the bones).
        public float WristGap { get; private set; }
        public float WristsBehind { get; private set; } // metres behind the body's centre line
        public Vector3 WristsAt { get; private set; } // between the wrists, for the cuffs
        public void HandsBehind()
        {
            arms ??= new[] { Bone("UpperArm.L"), Bone("LowerArm.L"), Bone("Wrist.L"), Bone("UpperArm.R"), Bone("LowerArm.R"), Bone("Wrist.R") };
            if (System.Array.IndexOf(arms, null) >= 0) return; // another rig
            var t = transform;
            for (int i = 0; i < 6; i += 3)
            {
                var inward = Vector3.ProjectOnPlane(t.position - arms[i].position, t.up).normalized;
                Aim(arms[i], arms[i + 1], -t.up - 0.45f * t.forward);
                Aim(arms[i + 1], arms[i + 2], -0.35f * t.up - 0.6f * t.forward + 0.8f * inward);
            }
            WristGap = Vector3.Distance(arms[2].position, arms[5].position);
            WristsAt = (arms[2].position + arms[5].position) / 2;
            WristsBehind = -Vector3.Dot(WristsAt - t.position, t.forward);
        }

        static void Aim(Transform bone, Transform child, Vector3 dir) =>
            bone.rotation = Quaternion.FromToRotation(child.position - bone.position, dir) * bone.rotation;

        Transform Bone(string name)
        {
            foreach (var b in GetComponentsInChildren<Transform>()) if (b.name == name) return b;
            return null;
        }

        // The clip for a fighter's melee move under way (punches alternate hands in a combo), or null when none is.
        public static string FightClip(MeleeController m) =>
            m.Dodging ? "Roll"
            : m.Striking ? (m.HeavyStrike ? "Kick_Right" : m.Combo % 2 == 1 ? "Punch_Right" : "Punch_Left")
            : m.Blocking ? "Idle_Sword" // a guard stance
            : null;

        // Starts `clip` unless it is already playing (or again from the start with `restart`). False if there is none.
        public bool Play(string clip, bool restart = false)
        {
            if (!clips.TryGetValue(clip, out var source)) return false;
            if (clip == Playing && !restart) return true;
            graph.Disconnect(mixer, 0);
            graph.Disconnect(mixer, 1);
            if (before.IsValid()) before.Destroy();
            before = now;
            now = AnimationClipPlayable.Create(graph, source);
            mixer.ConnectInput(0, now, 0);
            if (before.IsValid()) mixer.ConnectInput(1, before, 0);
            fadeLeft = before.IsValid() ? Fade : 0;
            Playing = clip;
            Blend();
            return true;
        }

        void Blend()
        {
            float w = fadeLeft > 0 ? 1 - fadeLeft / Fade : 1;
            mixer.SetInputWeight(0, w);
            mixer.SetInputWeight(1, before.IsValid() ? 1 - w : 0);
        }

        void Update()
        {
            if (fadeLeft <= 0) return;
            fadeLeft -= Time.deltaTime;
            Blend();
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
