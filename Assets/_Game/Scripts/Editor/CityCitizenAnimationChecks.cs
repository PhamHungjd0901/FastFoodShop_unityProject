using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    public static class CityCitizenAnimationChecks
    {
        public static string Folder => Path.Combine(Directory.GetParent(Application.dataPath).Parent.Parent.FullName, "output", "CityNpcAnimation");
        [MenuItem("Fast Food Prototype/City NPCs/Check Animation and Capture Previews")]
        public static void Run()
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Folder + "/Checks.txt", "City Citizen animation validation\n");
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { CityCitizenRigSetup.Folder }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToArray();
            var atlas = new Texture2D(1200, 960, TextureFormat.RGB24, false);
            for (int mode = 0; mode < 2; mode++)
            {
                for (int i = 0; i < paths.Length; i++)
                {
                    var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]), new Vector3(0, -500, 0), Quaternion.identity);
                    var a = go.GetComponent<Animator>(); a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    try
                    {
                        Check(a.avatar && a.avatar.isValid && a.isHuman, go.name + " valid humanoid avatar");
                        a.Rebind(); a.SetBool("Grounded", true); a.SetFloat("MotionSpeed", 1); a.SetFloat("Speed", mode == 0 ? 0 : 2);
                        for (int n = 0; n < 15; n++) a.Update(.05f);
                        var leg = a.GetBoneTransform(HumanBodyBones.LeftLowerLeg); var before = leg.rotation;
                        for (int n = 0; n < 8; n++) a.Update(.05f);
                        if (mode == 1) Check(Quaternion.Angle(before, leg.rotation) > 2, go.name + " walking clip moves leg");
                        Check(Vector3.Distance(go.transform.position, new Vector3(0, -500, 0)) < .001f, go.name + " animation keeps navigation root fixed");
                        float h = go.GetComponent<CapsuleCollider>().height;
                        foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                        {
                            Check(s.sharedMesh && s.sharedMesh.vertexCount > 0, go.name + "/" + s.name + " has persistent skin mesh");
                            var mesh = new Mesh(); s.BakeMesh(mesh);
                            Check(mesh.vertices.All(v => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z) && Mathf.Abs(v.x) < h && Mathf.Abs(v.z) < h && v.y > -.15f && v.y < h * 1.2f), go.name + "/" + s.name + " finite skin within body bounds");
                            Object.DestroyImmediate(mesh);
                        }
                        var cg = new GameObject("Citizen preview camera"); var camera = cg.AddComponent<Camera>();
                        var rt = RenderTexture.GetTemporary(240, 320, 24); var previous = RenderTexture.active;
                        try
                        {
                            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.15f, .18f, .22f);
                            camera.orthographic = true; camera.orthographicSize = h * .58f; camera.farClipPlane = 30;
                            Vector3 center = go.transform.position + Vector3.up * h * .5f;
                            cg.transform.position = center + new Vector3(0, h * .03f, h * 2); cg.transform.LookAt(center);
                            camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
                            atlas.ReadPixels(new Rect(0, 0, 240, 320), (i % 5) * 240, (2 - i / 5) * 320);
                        }
                        finally { RenderTexture.active = previous; camera.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(cg); }
                    }
                    finally { Object.DestroyImmediate(go); }
                }
                atlas.Apply(); File.WriteAllBytes(Folder + (mode == 0 ? "/Idle.png" : "/Walk.png"), atlas.EncodeToPNG());
            }
            Object.DestroyImmediate(atlas);
            Debug.Log("City NPC checks and previews written to " + Folder);
        }

        static void Check(bool ok, string message) => File.AppendAllText(Folder + "/Checks.txt", (ok ? "PASS " : "FAIL ") + message + "\n");
    }
}
