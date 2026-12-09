using System.Collections.Generic;
using UnityEngine;

namespace FastFoodPrototype
{
    // Tìm đường đi bộ theo lưới đường phố (TownGrid) để chỉ đường giao hàng.
    // Khu phố không có NavMesh (NavMesh chỉ dựng trong quán cho khách), nên ta đi theo tim đường:
    // nút là các ngã tư, cạnh là những đoạn đường có thật (bỏ qua đoạn trong NoRoadX / NoRoadZ).
    public static class TownRoute
    {
        // Gần hơn khoảng này thì chỉ thẳng tới đích, không cần vòng ra tim đường.
        const float DirectDistance = 16;
        // Đoạn đi ngoài đường (từ người chơi ra đường, từ đường vào điểm giao) bị tính đắt hơn,
        // để tuyến bám theo đường phố thay vì cắt chéo qua khối nhà.
        const float OffRoadWeight = 2.5f;

        public static float Length(List<Vector3> points)
        {
            float total = 0;
            for (int i = 1; i < points.Count; i++) total += Vector3.Distance(points[i - 1], points[i]);
            return total;
        }

        // Trả về các điểm gấp khúc từ "from" tới "to" (y = 0). Luôn có ít nhất 2 điểm.
        public static List<Vector3> Find(Vector3 from, Vector3 to)
        {
            from.y = to.y = 0;
            var result = new List<Vector3> { from };
            if (Flat(from - to) < DirectDistance) { result.Add(to); return result; }

            float[] X = TownGrid.RoadX, Z = TownGrid.RoadZ;
            int nx = X.Length, nz = Z.Length, n = nx * nz;
            int Id(int i, int j) => i * nz + j;
            Vector3 Node(int id) => new Vector3(X[id / nz], 0, Z[id % nz]);

            // Các đoạn đường giữa hai ngã tư kề nhau.
            var segments = new List<(int a, int b)>();
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz - 1; j++) if (TownGrid.HasRoadX(i, j)) segments.Add((Id(i, j), Id(i, j + 1)));
            for (int j = 0; j < nz; j++) for (int i = 0; i < nx - 1; i++) if (TownGrid.HasRoadZ(i, j)) segments.Add((Id(i, j), Id(i + 1, j)));
            if (segments.Count == 0) { result.Add(to); return result; }

            // Khoảng cách ngắn nhất giữa mọi cặp ngã tư (Floyd, lưới chỉ 16 nút).
            var dist = new float[n, n]; var next = new int[n, n];
            for (int a = 0; a < n; a++) for (int b = 0; b < n; b++) { dist[a, b] = a == b ? 0 : float.PositiveInfinity; next[a, b] = b; }
            foreach (var (a, b) in segments) { float d = Vector3.Distance(Node(a), Node(b)); dist[a, b] = dist[b, a] = d; }
            for (int k = 0; k < n; k++) for (int a = 0; a < n; a++) for (int b = 0; b < n; b++)
                if (dist[a, k] + dist[k, b] < dist[a, b]) { dist[a, b] = dist[a, k] + dist[k, b]; next[a, b] = next[a, k]; }

            // Thử mọi cách "bước ra đường" ở đầu và "rời đường" ở cuối, chọn tổng ngắn nhất.
            float best = float.PositiveInfinity; Vector3 enter = from, leave = to; int bestA = -1, bestB = -1;
            foreach (var s in segments)
            {
                var A = Closest(Node(s.a), Node(s.b), from);
                foreach (var t in segments)
                {
                    var B = Closest(Node(t.a), Node(t.b), to);
                    float baseCost = (Flat(from - A) + Flat(B - to)) * OffRoadWeight;
                    if (s == t)
                    {
                        float c = baseCost + Flat(A - B);
                        if (c < best) { best = c; enter = A; leave = B; bestA = bestB = -1; }
                        continue;
                    }
                    foreach (int ea in new[] { s.a, s.b }) foreach (int eb in new[] { t.a, t.b })
                    {
                        float c = baseCost + Flat(A - Node(ea)) + dist[ea, eb] + Flat(Node(eb) - B);
                        if (c < best) { best = c; enter = A; leave = B; bestA = ea; bestB = eb; }
                    }
                }
            }
            if (float.IsInfinity(best)) { result.Add(to); return result; }

            AddPoint(result, enter);
            if (bestA >= 0)
            {
                AddPoint(result, Node(bestA));
                for (int at = bestA; at != bestB;) { at = next[at, bestB]; AddPoint(result, Node(at)); }
            }
            AddPoint(result, leave);
            AddPoint(result, to);
            return Simplify(result);
        }

        static float Flat(Vector3 v) { v.y = 0; return v.magnitude; }

        static Vector3 Closest(Vector3 a, Vector3 b, Vector3 p)
        {
            var ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, .0001f));
            return a + ab * t;
        }

        static void AddPoint(List<Vector3> list, Vector3 p) { if (Flat(list[list.Count - 1] - p) > .05f) list.Add(p); }

        // Bỏ các điểm nằm giữa một đoạn thẳng, để đường vẽ gọn hơn.
        static List<Vector3> Simplify(List<Vector3> points)
        {
            if (points.Count < 3) return points;
            var clean = new List<Vector3> { points[0] };
            for (int i = 1; i < points.Count - 1; i++)
            {
                var a = (points[i] - clean[clean.Count - 1]).normalized; var b = (points[i + 1] - points[i]).normalized;
                if (Vector3.Dot(a, b) < .999f) clean.Add(points[i]);
            }
            clean.Add(points[points.Count - 1]);
            return clean;
        }
    }
}
