using UnityEngine;

namespace PolicePursuit.Gameplay
{
    // Mission 3, "The Handoff": a dealer sells a stolen police evidence drive by the canal, played as either side.
    // Police: stake out the meeting point and stop there with the siren off (a siren close by makes the dealer bolt
    //         early); the dealer's car runs (checkpoint) with the helicopter tracking it, so it takes twice as long to
    //         lose; dispatch holds a roadblock across the road ahead of it, it crashes into it, and the dealer comes out
    //         fighting: take them down, cuff them and book them.
    // Dealer: stop on the meeting point for HoldFor seconds while the deal goes through; the police raid it
    //         (checkpoint) and the open world's chase takes over until you lose them; then ditch the car at the canal
    //         and walk to the safehouse with a police dog let out after you (the park fences and the pond are your way
    //         to shake it off).
    public class Handoff : Mission
    {
        public const string MissionId = "the_handoff";
        public override string Id => MissionId;
        public const float Limit = 300, HoldFor = 5, StopSpeed = 1.5f, Near = 8, SpookRange = 70;
        public const float GiveUpAfter = 15, GiveUpWithHeli = 30, WarnAfter = 5;
        public const float BlockAfter = 20, BlockEvery = 10, BlockFor = 20, BlockAt = 0.3f, CrashRange = 9;
        public const int Pay = 1000;
        // The dealer's car waits on the north-south road west of the centre, just north of the canal bridge.
        public static readonly Vector3 Meet = new Vector3(-OpenWorld.Pitch, 0, -64);
        public static readonly Vector2Int MeetFrom = new Vector2Int(1, 1), MeetTowards = new Vector2Int(1, 0);
        public static readonly Vector3 Stakeout = new Vector3(-OpenWorld.Pitch, 0, -28); // up the same road, 36 m off
        public static readonly Vector3 RaidFrom = new Vector3(-OpenWorld.Pitch, 0, -6); // where the raiding car comes from
        public static readonly Vector3 Ditch = new Vector3(OpenWorld.Pitch, 0, -64); // east road, north of its bridge
        public static readonly Vector3 DogFrom = new Vector3(OpenWorld.Pitch, 0, -100); // across that bridge, 36 m back
        public static readonly Vector3 Safehouse = new Vector3(-20, 0, 0); // west of the centre, past the park

        public const string Story = "3 AM, THE CANAL. A stolen police evidence drive, with every informant's name on " +
            "it, is about to change hands.";

        public override string Title => "THE HANDOFF";
        public override string Intro => Story;
        public override float TimeLimit => Limit;
        public override int Reward => Pay;
        protected override int Stages => 3; // stakeout, chase, takedown; or handoff, raid, on foot
        public override string SideName(Role side) => side == Role.Police ? "Police" : "Dealer";
        protected override float StageShare(OpenWorld w) =>
            Side == Role.Police ? (Step == 2 ? ArrestShare(w) : 0)
            : Step == 0 ? HoldTime / HoldFor : Step == 1 ? w.LoseProgress : 0;

        public float HoldTime { get; private set; } // dealer: seconds stopped on the meeting point
        public float FarFor { get; private set; }  // police: seconds the dealer's car has been out of reach
        public bool Spooked { get; private set; }  // police: the siren set the dealer off early
        public bool Ditched { get; private set; }  // dealer: on foot, heading for the safehouse
        float chaseTime, nextBlock, blockUp;
        bool warned;
        int shakeoffsAtStart;

        public Handoff(Role side, int from = 0, float startAt = 0) : base(side, from, startAt)
        {
            if (side == Role.Police)
            {
                if (from == 0)
                {
                    Say("Dispatch: a handoff by the canal, west bridge. Watch from the stakeout spot (green). Siren off.");
                    Say("Partner: stop there and keep it quiet. We want them both.");
                }
                else Say("Air One: we have the dealer's car from above. Stay on it!");
            }
            else if (from == 0)
            {
                Say("Contact: the buyer's waiting at the west bridge (green). Stop on the spot. Five seconds.");
                Say("Contact: don't bring company.");
            }
            else Say("Contact: it's a raid! Lose them!");
        }

        public override string Objective(OpenWorld w) =>
            Side == Role.Police
                ? (Step == 0 ? "Stake out the handoff (green), siren off" : Step == 1 ? "Stay on the dealer's car" : w.ArrestObjective)
                : (Step == 0 ? "Stop at the handoff (green)" : Step == 1 ? "Lose the police"
                    : Ditched ? "Walk to the safehouse (green)" : "Ditch the car at the canal (green)");

        public override string Describe(Outcome o) =>
            o == Outcome.Captured ? "Dealer caught; the drive is back in evidence."
            : o == Outcome.Escaped ? "You made the safehouse. The drive is sold."
            : o == Outcome.GotAway ? "The dealer got away with the drive."
            : base.Describe(o);

        public override void Setup(OpenWorld w)
        {
            if (Side == Role.Police)
            {
                w.Suspect.gameObject.SetActive(false); // the dealer comes out at the roadblock
                w.FleerCar.Place(w.transform.TransformPoint(Meet + Vector3.up * 0.6f), 180);
                if (Step == 0)
                {
                    w.Fleer.gameObject.SetActive(true);
                    w.Fleer.Park(); // waiting for the buyer
                    w.ShowPad(Stakeout, 10);
                    return;
                }
                w.Car.Place(w.transform.TransformPoint(Stakeout + Vector3.up * 0.6f), 180);
                Bolt(w);
                return;
            }
            if (Step == 0)
            {
                w.Police.gameObject.SetActive(false); // nobody is after you until the raid
                w.ShowPad(Meet, 12);
                return;
            }
            w.Car.Place(w.transform.TransformPoint(Meet + Vector3.up * 0.6f), 0);
            Raid(w);
        }

        void Bolt(OpenWorld w)
        {
            w.StartFleer(MeetFrom, MeetTowards);
            w.HeliTarget = w.FleerCar; // the helicopter is on your side here
            nextBlock = BlockAfter;
        }

        void Raid(OpenWorld w)
        {
            var police = w.Police.GetComponent<VehicleController>();
            police.Place(w.transform.TransformPoint(RaidFrom + Vector3.up * 0.6f), 180);
            w.Police.gameObject.SetActive(true);
            w.Police.ResetChase();
            w.Police.Target = w.Car.transform;
            shakeoffsAtStart = w.Shakeoffs;
        }

        protected override void TickStage(OpenWorld w, float dt)
        {
            if (Side == Role.Police) TickPolice(w, dt);
            else TickDealer(w, dt);
        }

        bool StoppedNear(OpenWorld w, Vector3 at) =>
            !w.OnFoot && Mathf.Abs(w.Car.Speed) < StopSpeed && Flat(w.Car.transform.position - w.transform.TransformPoint(at)) < Near;

        void TickPolice(OpenWorld w, float dt)
        {
            if (Step == 0)
            {
                bool siren = w.SirenOn && Flat(w.Player.position - w.transform.TransformPoint(Meet)) < SpookRange;
                if (!siren && !(StoppedNear(w, Stakeout) && !w.SirenOn)) return;
                Spooked = siren;
                Reach(1);
                w.HidePads();
                Bolt(w);
                Say(siren ? "Dispatch: they heard your siren. They're running!" : "Partner: they've made us. Go, go!");
                Say("Air One: we have the dealer's car from above. Stay on it!");
                return;
            }
            if (Step != 1) return; // the arrest loop reports the capture through OpenWorld
            chaseTime += dt;
            var fleer = w.FleerCar.transform;

            bool far = Flat(w.Player.position - fleer.position) > OpenWorld.LoseRange;
            FarFor = far ? FarFor + dt : 0;
            if (!far) warned = false;
            float limit = w.Heli.Overhead ? GiveUpWithHeli : GiveUpAfter;
            if (FarFor > WarnAfter && !warned) { warned = true; Say("Dispatch: you're falling behind. Close the gap!"); }
            if (FarFor > limit) { End(Outcome.GotAway); return; }

            if (w.Block.Held)
            {
                blockUp += dt;
                var centre = w.transform.TransformPoint(w.Block.Centre);
                if (Flat(fleer.position - centre) < CrashRange)
                {
                    // Scripted turn: the car slams into the roadblock and the dealer comes out fighting.
                    Step = 2;
                    w.Fleer.Park();
                    w.HeliTarget = null;
                    w.PlaceSuspect(fleer.position - fleer.right * 2.2f);
                    Say("They've hit the roadblock! The dealer's out and armed. Take them down!");
                }
                else if (blockUp > BlockFor) // it turned off somewhere: try again further on
                {
                    w.Block.Clear();
                    nextBlock = chaseTime + BlockEvery;
                }
                return;
            }
            if (chaseTime >= nextBlock && HoldBlock(w))
            {
                blockUp = 0;
                Say("Dispatch: roadblock up across the road ahead of them. Keep pushing them into it!");
            }
        }

        // Across the road the dealer's car is on, early enough that it cannot turn off before it.
        public static bool HoldBlock(OpenWorld w)
        {
            var a = PoliceChase.Centre(w.Fleer.Prev);
            var b = PoliceChase.Centre(w.Fleer.Next);
            var along = Vector3.Dot(w.FleerCar.transform.position - a, (b - a).normalized) / OpenWorld.Pitch;
            if (along > BlockAt) return false;
            w.Block.Hold(w.Fleer.Prev, w.Fleer.Next);
            return true;
        }

        void TickDealer(OpenWorld w, float dt)
        {
            if (Step == 0)
            {
                HoldTime = StoppedNear(w, Meet) ? HoldTime + dt : 0;
                if (HoldTime < HoldFor) return;
                Reach(1);
                w.HidePads();
                Raid(w);
                Say("Contact: it's a raid! Lose them!");
            }
            else if (Step == 1 && w.Shakeoffs > shakeoffsAtStart)
            {
                Step = 2;
                w.Police.gameObject.SetActive(false); // they've lost you
                w.ShowPad(Ditch, 12);
                Say("Contact: you're clear. Ditch the car at the east bridge (green) and walk the rest.");
            }
            else if (Step == 2 && !Ditched && StoppedNear(w, Ditch))
            {
                Ditched = true;
                w.BreakDown();
                w.HidePads();
                w.ShowPad(Safehouse, 10);
                w.DogFrom = DogFrom;
                Say("Contact: they've got a dog on your trail! Get to the safehouse (green). Dogs can't jump fences.");
            }
            else if (Step == 2 && Ditched && w.OnFoot && Flat(w.Walker.transform.position - w.transform.TransformPoint(Safehouse)) < Near)
                End(Outcome.Escaped);
        }
    }
}
