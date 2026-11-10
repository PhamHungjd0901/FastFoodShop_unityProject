using System;
using System.Collections.Generic;
namespace FastFoodPrototype
{
    // Road centre lines of the street grid; the inner pair is the loop around the shop.
    // A scene can use its own grid (TownLayout); it is copied into these arrays in place,
    // so builders and components that already hold the arrays see the scene's values.
    // A grid may also leave out road segments (for example to let a park run across a row of blocks).
    public static class TownGrid
    {
        public static readonly float[] DefaultX = { -51.25f, -21.25f, 18.75f, 48.75f };
        public static readonly float[] DefaultZ = { -38.75f, -8.75f, 41.25f, 71.25f };
        public static readonly float[] RoadX = (float[])DefaultX.Clone();
        public static readonly float[] RoadZ = (float[])DefaultZ.Clone();
        // (i, j): no road along RoadX[i] between RoadZ[j] and RoadZ[j + 1].
        public static readonly HashSet<(int, int)> NoRoadX = new HashSet<(int, int)>();
        // (i, j): no road along RoadZ[j] between RoadX[i] and RoadX[i + 1].
        public static readonly HashSet<(int, int)> NoRoadZ = new HashSet<(int, int)>();

        public static bool HasRoadX(int i, int j) => !NoRoadX.Contains((i, j));
        public static bool HasRoadZ(int i, int j) => !NoRoadZ.Contains((i, j));

        public static void Use(float[] x, float[] z, IEnumerable<(int, int)> noRoadX = null, IEnumerable<(int, int)> noRoadZ = null)
        {
            if (x.Length != RoadX.Length || z.Length != RoadZ.Length) throw new ArgumentException("A town grid has 4 roads each way.");
            Array.Copy(x, RoadX, RoadX.Length); Array.Copy(z, RoadZ, RoadZ.Length);
            NoRoadX.Clear(); NoRoadZ.Clear();
            if (noRoadX != null) NoRoadX.UnionWith(noRoadX);
            if (noRoadZ != null) NoRoadZ.UnionWith(noRoadZ);
        }

        public static void Reset() => Use(DefaultX, DefaultZ);
    }
}
