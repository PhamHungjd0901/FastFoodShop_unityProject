using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace FastFoodPrototype
{
    // A polyline along road centre lines with rounded corners; vehicles read position and heading by distance.
    public sealed class RoadPath
    {
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<float> distance = new List<float>();
        public float Length => distance.Count > 0 ? distance[distance.Count - 1] : 0;

        // lane shifts the path to the driver's right (traffic keeps right); radius is the corner size.
        public static RoadPath Build(IList<Vector3> corners, float lane = 0, float radius = 4)
        {
            var path = new RoadPath(); var line = new List<Vector3>();
            foreach (var c in corners) if (line.Count == 0 || (c - line[line.Count - 1]).sqrMagnitude > .0001f) line.Add(c);
            if (line.Count < 2) { if (line.Count == 1) { path.points.Add(line[0]); path.distance.Add(0); } return path; }
            if (Mathf.Abs(lane) > .001f) line = Shift(line, lane);
            path.points.Add(line[0]);
            for (int i = 1; i < line.Count - 1; i++)
            {
                Vector3 a = line[i - 1], b = line[i], c = line[i + 1];
                float r = Mathf.Min(radius, (a - b).magnitude / 2, (c - b).magnitude / 2);
                Vector3 from = b + (a - b).normalized * r, to = b + (c - b).normalized * r;
                for (int s = 0; s <= 8; s++) { float t = s / 8f; path.points.Add(Vector3.Lerp(Vector3.Lerp(from, b, t), Vector3.Lerp(b, to, t), t)); }
            }
            path.points.Add(line[line.Count - 1]);
            float sum = 0; path.distance.Add(0);
            for (int i = 1; i < path.points.Count; i++) { sum += Vector3.Distance(path.points[i - 1], path.points[i]); path.distance.Add(sum); }
            return path;
        }

        static List<Vector3> Shift(List<Vector3> line, float lane)
        {
            var shifted = new List<Vector3>(); Vector3 Right(Vector3 from, Vector3 to) => Vector3.Cross(Vector3.up, (to - from).normalized);
            for (int i = 0; i < line.Count; i++)
            {
                Vector3 before = i > 0 ? Right(line[i - 1], line[i]) : Right(line[0], line[1]), after = i < line.Count - 1 ? Right(line[i], line[i + 1]) : before;
                shifted.Add(line[i] + (before + after) / (1 + Vector3.Dot(before, after)) * lane);
            }
            return shifted;
        }

        public void Sample(float at, out Vector3 position, out Vector3 heading)
        {
            at = Mathf.Clamp(at, 0, Length); int low = 0, high = points.Count - 1;
            while (high - low > 1) { int mid = (low + high) / 2; if (distance[mid] <= at) low = mid; else high = mid; }
            if (high == low) { position = points[low]; heading = Vector3.forward; return; }
            float span = Mathf.Max(distance[high] - distance[low], .0001f);
            position = Vector3.Lerp(points[low], points[high], (at - distance[low]) / span);
            heading = points[high] - points[low]; heading.y = 0; heading = heading.sqrMagnitude < .0001f ? Vector3.forward : heading.normalized;
        }

        // Drives the whole path at speed, easing off over the last few metres.
        public static IEnumerator Drive(Transform car, RoadPath path, float speed, float turnRate = 150)
        {
            float at = 0;
            while (at < path.Length)
            {
                float ease = Mathf.Clamp((path.Length - at) / 4f, .25f, 1);
                at = Mathf.Min(path.Length, at + speed * ease * Time.deltaTime);
                path.Sample(at, out var position, out var heading);
                car.position = position; car.rotation = Quaternion.RotateTowards(car.rotation, Quaternion.LookRotation(heading), turnRate * Time.deltaTime);
                yield return null;
            }
        }
    }
}
