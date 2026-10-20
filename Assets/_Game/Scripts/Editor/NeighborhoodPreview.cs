using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    public static class NeighborhoodPreview
    {
        public static void Capture(string name, Vector3 position, Vector3 look, float fov = 60)
        {
            var go = new GameObject("Temporary preview camera");
            var camera = go.AddComponent<Camera>(); camera.transform.position = position; camera.transform.LookAt(look); camera.fieldOfView = fov; camera.farClipPlane = 250;
            camera.clearFlags = CameraClearFlags.Skybox;
            var rt = new RenderTexture(1600,1000,24); var previous = RenderTexture.active;
            var texture = new Texture2D(1600,1000,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,1600,1000),0,0);texture.Apply();
                Directory.CreateDirectory("PrototypePreview");File.WriteAllBytes("PrototypePreview/Neighborhood_"+name+".png",texture.EncodeToPNG());
            }
            finally { RenderTexture.active=previous;camera.targetTexture=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(texture);Object.DestroyImmediate(go); }
        }
    }
}
