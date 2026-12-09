using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FastFoodPrototype.Editor
{
    [InitializeOnLoad]
    public static class CityCitizenPlaytest
    {
        const string Pending = "FastFood.CityCitizenChecks";
        static CityCitizenPlaytest()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending, false)) return;
                SessionState.SetBool(Pending, false);
                new GameObject("City citizen animation validation").AddComponent<CityCitizenCheckRunner>();
            };
        }
        [MenuItem("Fast Food Prototype/City NPCs/Run District 1 Animation Checks")]
        public static void Run()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().name != "Restaurant_District1") throw new System.InvalidOperationException("Open District 1 outside Play first.");
            SessionState.SetBool(Pending, true); SessionState.SetBool("FastFood.SkipMenuOnce", true); EditorApplication.isPlaying = true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void BeforeLoad() { if (SessionState.GetBool(Pending, false)) SceneManager.sceneLoaded += Prepare; }
        static void Prepare(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= Prepare;
            var day = Object.FindFirstObjectByType<ShopDay>();
            day.saves.loadOnStart = false; day.saves.pathOverride = Path.Combine(CityCitizenAnimationChecks.Folder, "Fixture.json");
            day.gameMinutesPerSecond = 0; day.minutes = 600;
        }
    }

    public sealed class CityCitizenCheckRunner : MonoBehaviour
    {
        string Report => Path.Combine(CityCitizenAnimationChecks.Folder, "RuntimeChecks.txt");
        void Check(bool ok, string message) => File.AppendAllText(Report, (ok ? "PASS " : "FAIL ") + message + "\n");
        IEnumerator Start()
        {
            Directory.CreateDirectory(CityCitizenAnimationChecks.Folder);
            File.WriteAllText(Report, "District 1 citizen runtime checks\n");
            while (!ShopDay.Current || !ShopDay.Current.ready) yield return null;
            yield return null; yield return null;
            var town = Object.FindFirstObjectByType<TownPedestrians>();
            Check(ShopDay.Current.saves.SavePath.StartsWith(CityCitizenAnimationChecks.Folder), "Test uses isolated save");
            var walkers = town.GetComponentsInChildren<Animator>().Where(a => a.GetComponent<CitizenAmbientAnimation>()).ToArray();
            Check(walkers.Length >= 14, "Citizen population includes the new street walkers");
            Check(walkers.All(a=>!a.GetComponent<PunkActor>()&&!a.name.Contains("Cyberpunk")), "Punk is reserved for his extortion story and is not a regular pedestrian");
            var roots = walkers.Select(a => a.transform.parent).ToArray();
            var positions = roots.Select(t => t.position).ToArray();
            var feet = walkers.Select(a => a.GetBoneTransform(HumanBodyBones.LeftLowerLeg).rotation).ToArray();
            yield return new WaitForSeconds(1.3f);
            for (int i = 0; i < walkers.Length; i++)
            {
                Check(Vector3.Distance(positions[i], roots[i].position) > .5f, walkers[i].name + " moves along sidewalk route");
                Check(Quaternion.Angle(feet[i], walkers[i].GetBoneTransform(HumanBodyBones.LeftLowerLeg).rotation) > 1, walkers[i].name + " leg animates while moving");
            }
            var placed = Object.FindObjectsByType<CitizenAmbientAnimation>(FindObjectsSortMode.None).Where(a => !a.GetComponentInParent<TownPedestrians>()).ToArray();
            Check(placed.All(a=>a.GetComponent<PunkActor>()), "Originally placed Citizens join the street/customer population");
            foreach (var idle in placed)
            {
                var animator = idle.GetComponent<Animator>();
                Check(animator.isHuman && animator.GetFloat("Speed") == 0 && animator.GetBool("Grounded"), idle.name + " plays grounded idle");
            }
            Capture(walkers[0].gameObject, "Citizen_InDistrict1.png");
            File.AppendAllText(Report, "DONE\n");
        }
        void Capture(GameObject actor, string name)
        {
            var go = new GameObject("Runtime NPC inspection camera"); var camera = go.AddComponent<Camera>();
            var rt = RenderTexture.GetTemporary(800, 800, 24); var previous = RenderTexture.active;
            var image = new Texture2D(800, 800, TextureFormat.RGB24, false);
            try
            {
                camera.nearClipPlane = .05f; camera.farClipPlane = 120; camera.fieldOfView = 38;
                var center = actor.transform.position + Vector3.up * .95f;
                go.transform.position = center + actor.transform.forward * 3.4f + actor.transform.right * .5f + Vector3.up * .15f;
                go.transform.LookAt(center); camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, 800, 800), 0, 0); image.Apply();
                File.WriteAllBytes(Path.Combine(CityCitizenAnimationChecks.Folder, name), image.EncodeToPNG());
            }
            finally { RenderTexture.active = previous; camera.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Destroy(image); Destroy(go); }
        }
    }
}
