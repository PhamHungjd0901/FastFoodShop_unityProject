using System.Linq;
using UnityEngine;
namespace FastFoodPrototype
{
    // Gives this scene its own street grid before anything else reads TownGrid, and restores the default afterwards.
    [DefaultExecutionOrder(-10000)]
    public sealed class TownLayout : MonoBehaviour
    {
        public float[] roadX = (float[])TownGrid.DefaultX.Clone();
        public float[] roadZ = (float[])TownGrid.DefaultZ.Clone();
        // Missing road segments, as (line index, segment index); see TownGrid.NoRoadX / NoRoadZ.
        public Vector2Int[] noRoadX = new Vector2Int[0], noRoadZ = new Vector2Int[0];

        void Awake() => TownGrid.Use(roadX, roadZ, noRoadX.Select(v => (v.x, v.y)), noRoadZ.Select(v => (v.x, v.y)));
        void OnDestroy() => TownGrid.Reset();
    }
}
