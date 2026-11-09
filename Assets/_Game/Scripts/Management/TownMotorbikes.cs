using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace FastFoodPrototype
{
    // Motorbike riders looping the streets in the right-hand lane. The loops run clockwise seen from above,
    // so on the outer roads riders keep to the inner lane while the ring-road cars (anticlockwise) use the outer one.
    public sealed class TownMotorbikes : MonoBehaviour
    {
        // Bike + rider models facing +z; wheels are the children named "Bánh xe".
        public Transform[] bikes;
        public float lane = 2.8f, cornerRadius = 5, minSpeed = 5, maxSpeed = 8;

        sealed class Rider { public Transform body; public Transform[] wheels; public RoadPath path; public float at, speed; }
        readonly List<Rider> riders = new List<Rider>();

        void Start()
        {
            float[] X = TownGrid.RoadX, Z = TownGrid.RoadZ; const float y = .12f;
            Vector3 P(int i, int j) => new Vector3(X[i], y, Z[j]);
            var loops = new[]
            {
                new[] { P(1, 1), P(1, 2), P(2, 2), P(2, 1) }, // around the shop
                new[] { P(1, 0), P(1, 1), P(2, 1), P(2, 0) }, // around the park
                new[] { P(0, 0), P(0, 2), P(1, 2), P(1, 0) }, // cathedral and Bitexco
                new[] { P(2, 0), P(2, 2), P(3, 2), P(3, 0) }, // palace, casino and tennis
                new[] { P(0, 1), P(0, 3), P(3, 3), P(3, 1) }, // northern half, past the shop's front door
            }.Select(c =>
            {
                // Start and end mid-edge so the loop closes without a kink.
                var start = (c[c.Length - 1] + c[0]) / 2;
                return RoadPath.Build(new[] { start }.Concat(c).Concat(new[] { start }).ToArray(), lane, cornerRadius);
            }).ToArray();

            var active = bikes.Where(b => b).ToArray();
            for (int i = 0; i < active.Length; i++)
            {
                // Riders are dealt round-robin onto the loops and spread evenly along their loop.
                int loop = i % loops.Length, onLoop = Enumerable.Range(0, active.Length).Count(j => j % loops.Length == loop);
                var path = loops[loop];
                var rider = new Rider
                {
                    // One speed per loop, so riders on the same loop never run into each other.
                    body = active[i], path = path, speed = Mathf.Lerp(minSpeed, maxSpeed, loop / (float)Mathf.Max(1, loops.Length - 1)),
                    at = path.Length * (i / loops.Length) / onLoop + Random.Range(0, 5f),
                    wheels = active[i].GetComponentsInChildren<Transform>(true).Where(t => t.name == "Bánh xe").ToArray(),
                };
                active[i].gameObject.SetActive(true); riders.Add(rider); Place(rider);
            }
        }

        static void Place(Rider r)
        {
            r.path.Sample(r.at % r.path.Length, out var position, out var heading);
            r.body.SetPositionAndRotation(position, Quaternion.LookRotation(heading));
        }

        void Update()
        {
            foreach (var r in riders)
            {
                r.at = Mathf.Repeat(r.at + r.speed * Time.deltaTime, r.path.Length);
                Place(r);
                // Wheel radius ~0.28 m: spin to match the ground speed.
                float degrees = r.speed / .28f * Mathf.Rad2Deg * Time.deltaTime;
                foreach (var w in r.wheels) w.Rotate(0, degrees, 0, Space.Self);
            }
        }
    }
}
