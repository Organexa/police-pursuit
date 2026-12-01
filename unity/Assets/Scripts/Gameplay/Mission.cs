using System.Collections.Generic;
using UnityEngine;

namespace PolicePursuit.Gameplay
{
    // The mission framework (master prompt section 16): briefing, objectives by stage, a time limit, dispatch and crew
    // lines shown one after another, a checkpoint a retry can start from, outcomes and a reward. Each mission is a
    // subclass played as either side on top of the open-world systems; OpenWorld.Begin resets the world, then calls Setup.
    // shortcut: text lines instead of voiced dialogue and cutscenes; the checkpoint lives only until the app closes.
    public abstract class Mission
    {
        public enum Role { Police, Prisoner } // Prisoner: the side running from the police (robber in Mission 2, dealer in 3)
        public enum Outcome { None, Captured, Escaped, Busted, Incapacitated, TimeUp, GotAway }

        public static readonly string[] Ids = { PrisonBreak.MissionId, DowntownPursuit.MissionId, Handoff.MissionId }; // in story order

        public static Mission Create(string id, Role side, int from = 0, float startAt = 0) =>
            id == DowntownPursuit.MissionId ? new DowntownPursuit(side, from, startAt)
            : id == Handoff.MissionId ? new Handoff(side, from, startAt)
            : (Mission)new PrisonBreak(side, from, startAt);

        // Each mission after the first opens once the one before it has been won on either side.
        public static bool Unlocked(string id, ICollection<string> won)
        {
            int i = System.Array.IndexOf(Ids, id);
            if (i <= 0) return i == 0;
            foreach (var w in won) if (w.StartsWith(Ids[i - 1] + "_")) return true;
            return false;
        }

        public abstract string Id { get; }
        public abstract string Title { get; }
        public abstract string Intro { get; }
        public abstract float TimeLimit { get; }
        public abstract int Reward { get; }
        protected abstract int Stages { get; } // how many stages the progress bar is split into

        // Mission progress for the HUD (GUI G2): finished stages plus how far into the current one, from real game state.
        public float Progress(OpenWorld w) => Won ? 1 : Mathf.Clamp01((Step + Mathf.Clamp01(StageShare(w))) / Stages);
        protected virtual float StageShare(OpenWorld w) => 0;

        // How far an arrest has got: hands up, cuffed, in the car.
        protected static float ArrestShare(OpenWorld w) =>
            w.Suspect.Now == Suspect.State.Delivered ? 1 : w.Suspect.Now == Suspect.State.InCar ? 0.75f
            : w.Suspect.Now == Suspect.State.Cuffed ? 0.5f : w.Suspect.CanBeCuffed ? 0.25f : 0;
        public virtual string SideName(Role side) => side == Role.Police ? "Police" : "Prisoner";

        public Role Side { get; }
        public int Step { get; protected set; } // the stage the mission is at
        public int Checkpoint { get; private set; } // the latest stage a retry can start from (0 = the beginning)
        public float CheckpointAt { get; private set; } // mission clock when it was reached
        public float Elapsed { get; private set; }
        public Outcome Result { get; private set; }
        public bool Won => Result == Outcome.Captured || Result == Outcome.Escaped;
        public string Message { get; private set; } // the line on screen now
        public float MessageUntil { get; private set; }
        public const float LineFor = 4; // seconds each line stays up
        readonly Queue<string> lines = new Queue<string>();

        protected Mission(Role side, int from, float startAt)
        {
            Side = side;
            Step = Checkpoint = from;
            Elapsed = CheckpointAt = startAt;
            MessageUntil = startAt;
        }

        // A fresh attempt: from the beginning, or from the checkpoint with the clock where it was then.
        public Mission Again(bool fromCheckpoint) =>
            fromCheckpoint ? Create(Id, Side, Checkpoint, CheckpointAt) : Create(Id, Side);

        public abstract string Objective(OpenWorld w);
        public abstract void Setup(OpenWorld w); // places cars, pads and people for the stage in Step
        protected abstract void TickStage(OpenWorld w, float dt);

        public virtual string Describe(Outcome o) =>
            o == Outcome.Busted ? "The police caught you."
            : o == Outcome.Incapacitated ? "You were taken down."
            : o == Outcome.TimeUp ? "Time ran out."
            : "";

        // Shown at once when nothing is up, else after the lines before it.
        protected void Say(string text)
        {
            if (Elapsed >= MessageUntil) Show(text);
            else lines.Enqueue(text);
        }

        void Show(string text)
        {
            Message = text;
            MessageUntil = Elapsed + LineFor;
        }

        protected void Reach(int step)
        {
            Step = Checkpoint = step;
            CheckpointAt = Elapsed;
        }

        public void End(Outcome outcome)
        {
            if (Result == Outcome.None) Result = outcome;
        }

        public void Tick(OpenWorld w, float dt)
        {
            if (Result != Outcome.None) return;
            Elapsed += dt;
            if (Elapsed >= MessageUntil && lines.Count > 0) Show(lines.Dequeue());
            if (Elapsed > TimeLimit) { End(Outcome.TimeUp); return; }
            TickStage(w, dt);
        }

        protected static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }

    // Mission 1, "Midnight Prison Break".
    // Police: chase the escapee's car until it bails out, stop the suspect on foot (shots, then fists),
    //         arrest and deliver to the station.
    // Prisoner: shake off the police and reach the garage; the car dies there, so run past the guard to the safehouse.
    public class PrisonBreak : Mission
    {
        public const string MissionId = "midnight_prison_break";
        public override string Id => MissionId;
        public const float Limit = 300, Pressure = 4, PressureRange = 25, BailAfter = 90, Near = 8;
        public const int Pay = 500;
        // Both sides start at Blackwater Prison (OpenWorld.BuildPrison), just north-east of the centre: the escapee's car
        // on the road outside its gate, ahead of the police player; the prisoner player in the yard, facing the open gate.
        public static readonly Vector3 FleeSpawn = new Vector3(0, 0.6f, OpenWorld.PrisonGateAt.z);
        public static Vector3 YardStart => OpenWorld.PrisonGateAt + new Vector3(5, 0.6f, 0);
        public static readonly Vector3 Garage = new Vector3(2 * OpenWorld.Pitch, 0, 0); // east edge
        public static readonly Vector3 GuardPost = new Vector3(2 * OpenWorld.Pitch, 0, OpenWorld.Pitch);
        public static readonly Vector3 Safehouse = new Vector3(2 * OpenWorld.Pitch, 0, 2 * OpenWorld.Pitch - 6);

        public const string Story = "MIDNIGHT. An alarm tears through Blackwater Prison: one inmate is over the wall " +
            "and away in a stolen car.";

        public float PressureTime { get; private set; }
        public override string Title => "MIDNIGHT PRISON BREAK";
        public override string Intro => Story;
        public override float TimeLimit => Limit;
        public override int Reward => Pay;
        protected override int Stages => 2; // chase then arrest, or garage then safehouse
        protected override float StageShare(OpenWorld w) =>
            Side != Role.Police ? 0 : Step == 0 ? Mathf.Max(PressureTime / Pressure, Elapsed / BailAfter) : ArrestShare(w);

        public PrisonBreak(Role side, int from = 0, float startAt = 0) : base(side, 0, 0) // no checkpoint: one stage drives into the next
        {
            Say(side == Role.Police ? "Dispatch: stolen car heading north. Stay on it!" : "You're out. Lose the police and reach the garage!");
        }

        public override string Objective(OpenWorld w) =>
            Side == Role.Police
                ? (Step == 0 ? "Chase the escaped prisoner's car" : w.ArrestObjective)
                : (Step == 0 ? "Reach the garage (green)" : "Run to the safehouse (green) before dawn");

        public override string Describe(Outcome o) =>
            o == Outcome.Captured ? "Suspect captured and booked."
            : o == Outcome.Escaped ? "You made it to the safehouse. Free... for now."
            : o == Outcome.TimeUp ? "Dawn broke before you finished."
            : base.Describe(o);

        public override void Setup(OpenWorld w)
        {
            if (Side == Role.Police)
            {
                w.FleerCar.Place(w.transform.TransformPoint(FleeSpawn), 0);
                w.StartFleer(PoliceChase.Node(OpenWorld.Spawn), PoliceChase.Node(OpenWorld.Spawn) + Vector2Int.up);
                w.Suspect.gameObject.SetActive(false); // the escapee appears when they bail out
                return;
            }
            w.Car.Place(w.transform.TransformPoint(YardStart), 270); // facing west, out of the gate
            w.SnapCamera();
            w.ShowPad(Garage, 12);
            w.ShowPad(Safehouse, 10);
            w.Suspect.Colour = Color.blue; // the guard
            w.Suspect.Character = OpenWorld.PoliceCharacter;
            w.PlaceSuspect(GuardPost);
        }

        protected override void TickStage(OpenWorld w, float dt)
        {
            if (Side == Role.Police) TickPolice(w, dt);
            else TickPrisoner(w);
        }

        void TickPolice(OpenWorld w, float dt)
        {
            if (Step != 0) return; // the arrest loop reports the capture through OpenWorld
            bool close = Vector3.Distance(w.Player.position, w.Fleer.transform.position) < PressureRange;
            PressureTime = close ? PressureTime + dt : Mathf.Max(0, PressureTime - dt / 2);
            if (PressureTime < Pressure && Elapsed < BailAfter) return;
            // Scripted turn: the escapee panics, abandons the car and stands to fight.
            Step = 1;
            var car = w.Fleer.transform;
            w.Fleer.Park();
            w.PlaceSuspect(car.position - car.right * 2.2f);
            Say("The prisoner bails out! Get out and go after them on foot.");
        }

        void TickPrisoner(OpenWorld w)
        {
            if (Step == 0 && !w.OnFoot && Flat(w.Car.transform.position - Garage) < Near + 2)
            {
                // Scripted turn: the engine gives out, so the run continues on foot.
                Step = 1;
                w.BreakDown();
                Say("The engine dies. Run for the safehouse!");
            }
            else if (Step == 1 && w.OnFoot && Flat(w.Walker.transform.position - Safehouse) < Near)
                End(Outcome.Escaped);
        }
    }
}
