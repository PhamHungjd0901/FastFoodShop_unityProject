using UnityEngine;

namespace FastFoodPrototype
{
    /// <summary>Renders the four existing perimeter colliders as visible map walls.</summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class MapBoundaryWallVisuals : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int LegacyColor = Shader.PropertyToID("_Color");
        static readonly Color WallTint = new Color(.48f, .52f, .54f, 1f);
        const string WallPrefix = "Visible perimeter wall ";

        void OnEnable() => RefreshWalls();

        public void RefreshWalls()
        {
            var bounds = GetComponents<BoxCollider>();
            int wallIndex = 0;
            foreach (var bound in bounds)
            {
                if (!bound || !bound.enabled) continue;

                string wallName = WallPrefix + wallIndex++;
                Transform wall = null;
                for (int i = 0; i < transform.childCount; i++)
                {
                    var child = transform.GetChild(i);
                    if (child.name == wallName) { wall = child; break; }
                }

                if (!wall)
                {
                    var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    visual.name = wallName;
                    visual.transform.SetParent(transform, false);
                    var collider = visual.GetComponent<Collider>();
                    if (Application.isPlaying) Destroy(collider);
                    else DestroyImmediate(collider);
                    wall = visual.transform;
                }

                wall.gameObject.layer = gameObject.layer;
                wall.localPosition = bound.center;
                wall.localRotation = Quaternion.identity;
                wall.localScale = bound.size;
                var renderer = wall.GetComponent<Renderer>();
                if (renderer)
                {
                    var block = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(block);
                    block.SetColor(BaseColor, WallTint);
                    block.SetColor(LegacyColor, WallTint);
                    renderer.SetPropertyBlock(block);
                }
            }
        }
    }
}
