using UnityEngine;

namespace PolicePursuit.Gameplay
{
    // An escaping car: at each crossroads it takes the road that leads furthest from its pursuer, never straight back.
    public class FleeDriver : MonoBehaviour
    {
        public Transform From { get; set; } // the pursuer
        public const float Calm = 0.8f, Spooked = 0.9f, SpookRange = 40; // share of top speed; metres
        // A siren close behind makes the escapee push harder, still never as fast as the player's car.
        public bool Scared { get; set; }
        public bool Punctured { get; set; } // over a mission's stinger: half speed
        public Vector2Int Prev => prev; // the crossroads it last passed and the one it is driving to
        public Vector2Int Next => next;
        VehicleController car;
        Vector2Int next, prev;
        float stuckTime, reverseLeft;

        void Awake()
        {
            car = GetComponent<VehicleController>();
            car.SpeedLimit = VehicleController.TopSpeed * Calm; // slower than the player, so it can be caught
        }

        public void StartAt(Vector2Int from, Vector2Int towards)
        {
            prev = from;
            next = towards;
            stuckTime = reverseLeft = 0;
            Scared = false; // a new escape starts calm, not with the last one's spooked speed cap
            car.SpeedLimit = VehicleController.TopSpeed * Calm;
        }

        public static Vector2Int Choose(Vector2Int at, Vector2Int prev, Vector3 pursuer)
        {
            Vector2Int best = prev;
            float bestDistance = -1;
            foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                var n = at + d;
                if (n == prev || n.x < 0 || n.y < 0 || n.x > OpenWorld.Blocks || n.y > OpenWorld.Blocks) continue;
                float distance = Vector3.Distance(PoliceChase.Centre(n), pursuer);
                if (distance > bestDistance) { best = n; bestDistance = distance; }
            }
            return best;
        }

        void FixedUpdate() // steer every physics step: long frames would otherwise skip corners
        {
            car.SpeedLimit = VehicleController.TopSpeed * (Scared ? Spooked : Calm) * (Punctured ? SpikeStrip.PuncturedScale : 1);
            if (From == null) return;
            var centre = PoliceChase.Centre(next);
            if (Vector2.Distance(new Vector2(centre.x, centre.z), new Vector2(transform.position.x, transform.position.z)) < 9)
            {
                var chosen = Choose(next, prev, From.position);
                prev = next;
                next = chosen;
            }
            PoliceChase.Steer(car, PoliceChase.Centre(next), false, Time.deltaTime, ref stuckTime, ref reverseLeft);
        }

        public void Park()
        {
            enabled = false;
            car.Pedal = car.Steer = 0;
            car.Handbrake = true;
        }
    }
}
