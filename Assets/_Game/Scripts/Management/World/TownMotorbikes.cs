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
        public float MaximumWheelSteering {get;private set;}

        // A wheel spins about the bike's right axis through its own centre; the box bike's wheels are already centred,
        // an imported model's wheel nodes have their pivot elsewhere, so their centre is measured once at the start.
        sealed class Wheel { public Transform t; public Vector3 centre,position; public Quaternion rotation; public bool centred,front; public float spin; }
        sealed class Rider { public Transform body; public TownVehicleBody collision; public Wheel[] wheels; public RoadPath path; public float at, speed, cruise; }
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
                var rider = new Rider
                {
                    // One speed per loop, so riders on the same loop never run into each other.
                    body = active[i], path = path, cruise = Mathf.Lerp(minSpeed, maxSpeed, loop / (float)Mathf.Max(1, loops.Length - 1)),
                    at = path.Length * (i / loops.Length) / onLoop + Random.Range(0, 5f),
                    wheels = active[i].GetComponentsInChildren<Transform>(true).Where(t => t.name == "Bánh xe" || (t.name.StartsWith("wheel") && !t.parent.name.StartsWith("wheel"))).Select(t => MakeWheel(active[i], t)).ToArray(),
                };
                rider.speed = rider.cruise;
                rider.collision = TownVehicleBody.Attach(rider.body, .65f, 1.65f);
                rider.collision.speed = rider.speed;
                riders.Add(rider); Place(rider);
            }
        }

        static Wheel MakeWheel(Transform bike, Transform t)
        {
            // Model wheels are the mesh node itself ("wheel.vario…"); the box bike's cylinders keep their old spin.
            if (t.name == "Bánh xe") return new Wheel { t = t,position=bike.InverseTransformPoint(t.position),rotation=Quaternion.Inverse(bike.rotation)*t.rotation,centre=bike.InverseTransformPoint(t.position),centred=true,front=bike.InverseTransformPoint(t.position).z>0 };
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Wheel { t = t };
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            var centre=bike.InverseTransformPoint(b.center);
            return new Wheel { t = t, centre = centre, centred = true,front=centre.z>0,position=bike.InverseTransformPoint(t.position),rotation=Quaternion.Inverse(bike.rotation)*t.rotation };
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
                float target = r.cruise;
                float pedestrianGap = r.collision.PedestrianClearance(Mathf.Max(7, r.speed * 1.5f + 2));
                if (!float.IsPositiveInfinity(pedestrianGap)) target = Mathf.Min(target, Mathf.Clamp((pedestrianGap - .8f) * 1.7f, 0, r.cruise));
                float gap = float.PositiveInfinity, aheadSpeed = 0;
                foreach (var other in riders)
                    if (other != r && other.path == r.path)
                    {
                        float distance = Mathf.Repeat(other.at - r.at, r.path.Length);
                        if (distance < gap) { gap = distance; aheadSpeed = other.speed; }
                    }
                if (!float.IsPositiveInfinity(gap)) target = Mathf.Min(target, Mathf.Max(0, (gap - 3f) * 1.2f), aheadSpeed + 1f);
                r.speed = Mathf.MoveTowards(r.speed, target, (target < r.speed ? 9f : 2.5f) * Time.deltaTime);
                r.collision.speed = r.speed;
                float travelled = Mathf.Min(r.speed * Time.deltaTime, pedestrianGap);
                r.at = Mathf.Repeat(r.at + travelled, r.path.Length);
                Place(r);
                // Wheel radius ~0.28 m: spin to match the ground speed.
                float degrees = travelled / .28f * Mathf.Rad2Deg;
                r.path.Sample((r.at+2)%r.path.Length,out var ahead,out var aheadHeading);
                float steer=Mathf.Clamp(Vector3.SignedAngle(r.body.forward,aheadHeading,Vector3.up)*.65f,-30,30);
                if(r.wheels.Any(w=>w.front))MaximumWheelSteering=Mathf.Max(MaximumWheelSteering,Mathf.Abs(steer));
                foreach (var w in r.wheels)
                {
                    if (!w.t) continue;
                    // About the bike's right axis, positive = the top of the wheel moves forward.
                    if (w.centred)
                    {
                        w.spin=Mathf.Repeat(w.spin+degrees,360);
                        var turn=Quaternion.Euler(0,w.front?steer:0,0)*Quaternion.AngleAxis(w.spin,Vector3.right);
                        w.t.position=r.body.TransformPoint(w.centre+turn*(w.position-w.centre));
                        w.t.rotation=r.body.rotation*turn*w.rotation;
                    }
                    else w.t.Rotate(0, degrees, 0, Space.Self);
                }
            }
        }
    }
}
