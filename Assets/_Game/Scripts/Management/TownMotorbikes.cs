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

        // A wheel spins about the bike's right axis through its own centre; the box bike's wheels are already centred,
        // an imported model's wheel nodes have their pivot elsewhere, so their centre is measured once at the start.
        sealed class Wheel { public Transform t; public Vector3 centre; public bool centred; }
        sealed class Rider { public Transform body; public Wheel[] wheels; public RoadPath path; public float at, speed; }
        readonly List<Rider> riders = new List<Rider>();

        void Start()
        {
            float[] X = TownGrid.RoadX, Z = TownGrid.RoadZ; const float y = .12f;
            Vector3 P(int i, int j) => new Vector3(X[i], y, Z[j]);
            // Loops round groups of blocks (column/row road indices i0..i1, j0..j1), each clockwise: north, east, south, west.
            Vector3[] Loop(int i0, int j0, int i1, int j1) => new[] { P(i0, j0), P(i0, j1), P(i1, j1), P(i1, j0) };
            // Only loops whose every side is a real road (the grid may leave segments out).
            bool Drivable(int i0, int j0, int i1, int j1) =>
                Enumerable.Range(j0, j1 - j0).All(j => TownGrid.HasRoadX(i0, j) && TownGrid.HasRoadX(i1, j)) &&
                Enumerable.Range(i0, i1 - i0).All(i => TownGrid.HasRoadZ(i, j0) && TownGrid.HasRoadZ(i, j1));
            var candidates = new[]
            {
                (1, 2, 2, 3), // the shop's block
                (0, 1, 3, 2), // the whole middle row
                (0, 2, 3, 3), // the whole northern row
                (0, 0, 1, 1), (1, 0, 2, 1), (2, 0, 3, 1), // southern blocks
                (1, 1, 2, 2), (0, 1, 1, 3), (2, 1, 3, 3), // used when the middle row has its inner roads
            };
            var loops = candidates.Where(c => Drivable(c.Item1, c.Item2, c.Item3, c.Item4)).Select(c => Loop(c.Item1, c.Item2, c.Item3, c.Item4)).Select(c =>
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
                // Active before the wheels are measured: renderer bounds of inactive objects are not reliable.
                active[i].gameObject.SetActive(true);
                FitVarioRider(active[i]);
                var rider = new Rider
                {
                    // One speed per loop, so riders on the same loop never run into each other.
                    body = active[i], path = path, speed = Mathf.Lerp(minSpeed, maxSpeed, loop / (float)Mathf.Max(1, loops.Length - 1)),
                    at = path.Length * (i / loops.Length) / onLoop + Random.Range(0, 5f),
                    wheels = active[i].GetComponentsInChildren<Transform>(true).Where(t => t.name == "Bánh xe" || (t.name.StartsWith("wheel") && !t.parent.name.StartsWith("wheel"))).Select(t => MakeWheel(active[i], t)).ToArray(),
                };
                riders.Add(rider); Place(rider);
            }
        }

        static void FitVarioRider(Transform bike)
        {
            var driver = bike.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name.StartsWith("Người lái (humanPack"));
            if (!driver || !driver.parent.Find("Xe tay ga Vario")) return;

            var bones = driver.GetComponentsInChildren<Transform>(true);
            // Grip centres on the turned handlebar, in the rider parent's coordinates.
            FitArm("Left", new Vector3(-.328f, 1.001f, .348f));
            FitArm("Right", new Vector3(.196f, .955f, .075f));

            void FitArm(string side, Vector3 grip)
            {
                var upper = bones.FirstOrDefault(t => t.name == side + "Arm");
                var lower = bones.FirstOrDefault(t => t.name == side + "ForeArm");
                var hand = bones.FirstOrDefault(t => t.name == side + "Hand");
                if (!upper || !lower || !hand) return;

                var palmDirection = hand.position - lower.position;
                var palmOffset = Quaternion.Inverse(hand.rotation) * (palmDirection.normalized * .045f);
                var handRotation = Quaternion.FromToRotation(palmDirection, bike.forward) * hand.rotation;
                var wrist = driver.parent.TransformPoint(grip) - handRotation * palmOffset;
                var reach = wrist - upper.position;
                float a = Vector3.Distance(upper.position, lower.position);
                float b = Vector3.Distance(lower.position, hand.position);
                if (reach.sqrMagnitude < 1e-8f || Mathf.Min(a, b) < .001f) return;
                var axis = reach.normalized;
                float distance = Mathf.Clamp(reach.magnitude, Mathf.Abs(a - b) + .0001f, a + b);
                float along = (a * a - b * b + distance * distance) / (2 * distance);
                var outward = side == "Left" ? -bike.right : bike.right;
                var bend = Vector3.ProjectOnPlane(outward * .4f - bike.up, axis).normalized;
                var elbow = upper.position + axis * along + bend * Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
                upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation;
                lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, wrist - lower.position) * lower.rotation;
                hand.rotation = handRotation;
            }
        }

        static Wheel MakeWheel(Transform bike, Transform t)
        {
            // Model wheels are the mesh node itself ("wheel.vario…"); the box bike's cylinders keep their old spin.
            if (t.name == "Bánh xe") return new Wheel { t = t };
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Wheel { t = t };
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return new Wheel { t = t, centre = bike.InverseTransformPoint(b.center), centred = true };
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
                foreach (var w in r.wheels)
                {
                    if (!w.t) continue;
                    // About the bike's right axis, positive = the top of the wheel moves forward.
                    if (w.centred) w.t.RotateAround(r.body.TransformPoint(w.centre), r.body.right, degrees);
                    else w.t.Rotate(0, degrees, 0, Space.Self);
                }
            }
        }
    }
}
