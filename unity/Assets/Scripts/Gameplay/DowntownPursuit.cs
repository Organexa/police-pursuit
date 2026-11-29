using UnityEngine;

namespace PolicePursuit.Gameplay
{
    // Mission 2, "Downtown Pursuit": a jewellery-store robbery, played as either side.
    // Police: race to the alarm; the getaway car bolts as you arrive (checkpoint). Stay on it: dispatch lays a stinger
    //         across the road ahead of it, the car limps to a stop, the driver gives up; cuff them and book them.
    //         Further than LoseRange for GiveUpAfter seconds and it got away.
    // Robber: start at the store with the police coming, drop the bag at the yard (checkpoint), shake the police off
    //         (the open world's own lose rule), then drive to the hideout.
    public class DowntownPursuit : Mission
    {
        public const string MissionId = "downtown_pursuit";
        public override string Id => MissionId;
        public const float Limit = 240, BoltRange = 40, GiveUpAfter = 15, WarnAfter = 5, Near = 8;
        public const float StingerAfter = 20, StingerEvery = 20, StingerAt = 0.8f, StingerFor = 15, StopAfter = 4;
        public const int Pay = 750;
        // On the north-south road west of the centre, between the crossroads (1,3) and (1,4).
        public static readonly Vector3 Store = new Vector3(-OpenWorld.Pitch, 0, 1.5f * OpenWorld.Pitch);
        public static readonly Vector2Int StoreSouth = new Vector2Int(1, 3), StoreNorth = new Vector2Int(1, 4);
        public static readonly Vector3 Yard = new Vector3(OpenWorld.Pitch, 0, -OpenWorld.Pitch); // crossroads (3,1)
        public static readonly Vector3 Hideout = new Vector3(0, 0, -2 * OpenWorld.Pitch); // south edge, crossroads (2,0)
        public static readonly Vector3 ApproachFrom = Store - new Vector3(0, 0, 25); // checkpoint start, police side

        public const string Story = "DOWNTOWN, 2 AM. A silent alarm at Marlow Jewellers: a crew is cleaning out the " +
            "safe, a getaway car waiting outside.";

        public override string Title => "DOWNTOWN PURSUIT";
        public override string Intro => Story;
        public override float TimeLimit => Limit;
        public override int Reward => Pay;
        protected override int Stages => 3; // respond, pursue, arrest; or yard, lose them, hideout
        protected override float StageShare(OpenWorld w) =>
            Side == Role.Police ? (Step == 1 ? (w.Fleer.Punctured ? 0.5f : 0) : Step == 2 ? ArrestShare(w) : 0)
            : Step == 1 ? w.LoseProgress : 0;
        public override string SideName(Role side) => side == Role.Police ? "Police" : "Robber";

        public float FarFor { get; private set; } // seconds the getaway car has been out of reach
        public float PursuitTime { get; private set; }
        float nextStinger, stingerUp, puncturedFor, lastPast;
        bool warned;
        int shakeoffsAtStart;

        public DowntownPursuit(Role side, int from = 0, float startAt = 0) : base(side, from, startAt)
        {
            if (side == Role.Police)
            {
                if (from == 0)
                {
                    Say("Dispatch: silent alarm at the jewellery store, north-west (green). All units respond.");
                    Say("Partner: we're closest. Hit the siren!");
                }
                else Say("Dispatch: the getaway car is moving! Don't lose it.");
            }
            else if (from == 0)
            {
                Say("Crew: the alarm's tripped! Drop the bag at the yard (green), the van's waiting.");
                Say("Crew: police are on their way. Move!");
            }
            else Say("Crew: got the bag. Now shake the police before you come home.");
        }

        public override string Objective(OpenWorld w) =>
            Side == Role.Police
                ? (Step == 0 ? "Respond to the alarm (green)" : Step == 1 ? "Stay on the getaway car" : w.ArrestObjective)
                : (Step == 0 ? "Drop the bag at the yard (green)" : Step == 1 ? "Lose the police" : "Drive to the hideout (green)");

        public override string Describe(Outcome o) =>
            o == Outcome.Captured ? "Robber caught and booked."
            : o == Outcome.Escaped ? "You made it to the hideout. The crew splits the take."
            : o == Outcome.GotAway ? "The getaway car got away."
            : base.Describe(o);

        public override void Setup(OpenWorld w)
        {
            if (Side == Role.Police)
            {
                w.Suspect.gameObject.SetActive(false); // the driver appears when they give up
                w.FleerCar.Place(w.transform.TransformPoint(Store + Vector3.up * 0.6f), 0);
                if (Step == 0)
                {
                    w.Fleer.gameObject.SetActive(true);
                    w.Fleer.Park(); // waiting outside the store
                    w.ShowPad(Store, 12);
                    return;
                }
                w.Car.Place(w.transform.TransformPoint(ApproachFrom + Vector3.up * 0.6f), 0);
                Bolt(w);
                return;
            }
            if (Step == 0)
            {
                w.Car.Place(w.transform.TransformPoint(Store + Vector3.up * 0.6f), 180);
                w.ShowPad(Yard, 12);
            }
            else w.Car.Place(w.transform.TransformPoint(Yard + Vector3.up * 0.6f), 0);
            shakeoffsAtStart = w.Shakeoffs;
        }

        void Bolt(OpenWorld w)
        {
            w.StartFleer(StoreSouth, StoreNorth);
            nextStinger = StingerAfter;
        }

        protected override void TickStage(OpenWorld w, float dt)
        {
            if (Side == Role.Police) TickPolice(w, dt);
            else TickRobber(w);
        }

        void TickPolice(OpenWorld w, float dt)
        {
            if (Step == 0)
            {
                if (Flat(w.Player.position - w.FleerCar.transform.position) > BoltRange) return;
                Reach(1);
                w.HidePads();
                Bolt(w);
                Say("Dispatch: the getaway car is moving! Don't lose it.");
                return;
            }
            if (Step != 1) return; // the arrest loop reports the capture through OpenWorld
            PursuitTime += dt;
            var fleer = w.FleerCar.transform;

            bool far = Flat(w.Player.position - fleer.position) > OpenWorld.LoseRange;
            FarFor = far ? FarFor + dt : 0;
            if (!far) warned = false;
            if (FarFor > WarnAfter && !warned) { warned = true; Say("Dispatch: you're losing them. Close the gap!"); }
            if (FarFor > GiveUpAfter) { End(Outcome.GotAway); return; }

            if (w.Fleer.Punctured)
            {
                puncturedFor += dt;
                if (puncturedFor < StopAfter) return;
                // Scripted turn: the car limps to a stop and the driver steps out with their hands up.
                Step = 2;
                w.Fleer.Park();
                w.MissionSpikes.Clear();
                w.PlaceSuspect(fleer.position - fleer.right * 2.2f);
                w.Suspect.Surrender();
                Say("They're out with their hands up. Cuff them!");
                return;
            }
            if (w.MissionSpikes.Active)
            {
                stingerUp += dt;
                // Crossing it, not just over it at the end of a frame: at full speed a long frame can step past it.
                var d = fleer.position - w.MissionSpikes.Centre;
                float past = Vector3.Dot(d, w.MissionSpikes.Along);
                bool across = Mathf.Abs(Vector3.Dot(d, Vector3.Cross(Vector3.up, w.MissionSpikes.Along))) < w.MissionSpikes.Length / 2 + 0.6f;
                bool crossed = across && (w.MissionSpikes.Over(fleer.position) || (lastPast < 0 && past >= 0));
                lastPast = past;
                if (crossed)
                {
                    w.Fleer.Punctured = true;
                    Say("Their tyres are gone. They're slowing down!");
                }
                else if (stingerUp > StingerFor || Vector3.Dot(fleer.position - w.MissionSpikes.Centre, w.MissionSpikes.Along) > SpikeStrip.ClearBehind)
                {
                    w.MissionSpikes.Clear(); // they turned off before it
                    nextStinger = PursuitTime + StingerEvery;
                }
                return;
            }
            lastPast = -1;
            if (PursuitTime >= nextStinger && LayStinger(w))
                Say("Dispatch: Unit 4 has a stinger across the road ahead of them. Stay back!");
        }

        // Across the whole road the getaway car is on, most of the way to its next crossroads, so it cannot turn off
        // first. Only early on a road: later there is no room left to lay it.
        public static bool LayStinger(OpenWorld w)
        {
            var a = PoliceChase.Centre(w.Fleer.Prev);
            var b = PoliceChase.Centre(w.Fleer.Next);
            var along = Vector3.Dot(w.FleerCar.transform.position - a, (b - a).normalized) / OpenWorld.Pitch;
            if (along > StingerAt - 0.4f) return false;
            w.MissionSpikes.Spawn(w.Fleer.Prev, w.Fleer.Next, StingerAt, fullWidth: true);
            return true;
        }

        void TickRobber(OpenWorld w)
        {
            if (Step == 0 && !w.OnFoot && Flat(w.Car.transform.position - Yard) < Near)
            {
                Reach(1);
                w.HidePads();
                shakeoffsAtStart = w.Shakeoffs;
                Say("Crew: got the bag. Now shake the police before you come home.");
            }
            else if (Step == 1 && w.Shakeoffs > shakeoffsAtStart)
            {
                Step = 2;
                w.ShowPad(Hideout, 12);
                Say("Crew: they've lost you. Head for the hideout (green), quietly.");
            }
            else if (Step == 2 && !w.OnFoot && Flat(w.Car.transform.position - Hideout) < Near)
                End(Outcome.Escaped);
        }
    }
}
