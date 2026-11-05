using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FastFoodPrototype.EditorTools
{
    /// <summary>
    /// Bầu trời xanh có mây: HDRI "Kloofendal 48d Partly Cloudy (Pure Sky)" của Poly Haven (CC0)
    /// làm Skybox/Panoramic cho scene đang mở, kèm sương mờ nhẹ ở chân trời.
    /// </summary>
    public static class SkyBuilder
    {
        const string HdrPath = "Assets/_Game/Environment/Sky/kloofendal_48d_partly_cloudy_puresky_4k.hdr";
        const string MaterialPath = "Assets/_Game/Environment/Sky/Sky_PartlyCloudy.mat";
        // Mặt trời trong ảnh cao ~48°; với _Rotation = 0 nó nằm ở hướng 112.2° (đo bằng cách quét skybox trong Unity).
        // Xoay để trùng hướng đèn mặt trời của ShopDay (yaw -30°) → _Rotation = 322.2.
        const float SunHeadingAtZeroRotation = 112.2f, SunYaw = -30f;

        [MenuItem("Fast Food Prototype/Apply Cloudy Sky")]
        public static void Apply()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(HdrPath);
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.mipmapEnabled = false;            // tránh đường nối ở mép ảnh 360°
            importer.wrapModeU = TextureWrapMode.Repeat;
            importer.wrapModeV = TextureWrapMode.Clamp;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();

            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (!material)
            {
                material = new Material(Shader.Find("Skybox/Panoramic"));
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            material.shader = Shader.Find("Skybox/Panoramic");
            material.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(HdrPath));
            material.SetFloat("_Mapping", 1);   // Latitude Longitude
            material.SetFloat("_ImageType", 0); // 360°
            material.SetFloat("_Exposure", 1.05f);
            material.SetColor("_Tint", new Color(.5f, .5f, .5f));
            material.SetFloat("_Rotation", SkyRotation());
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();

            RenderSettings.skybox = material;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            // Sương mờ nhẹ màu trời: nhà xa và rìa bản đồ hoà vào chân trời như ảnh mẫu.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.006f;
            RenderSettings.fogColor = new Color(.74f, .82f, .9f);
            DynamicGI.UpdateEnvironment();
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Cloudy sky applied to {scene.path}");
        }

        /// <summary>Góc _Rotation để mặt trời trong ảnh trùng hướng nhìn về phía đèn mặt trời.</summary>
        static float SkyRotation()
        {
            Vector3 toSun = -(Quaternion.Euler(45f, SunYaw, 0f) * Vector3.forward);
            float wantHeading = Mathf.Atan2(toSun.x, toSun.z) * Mathf.Rad2Deg;
            return Mathf.Repeat(SunHeadingAtZeroRotation - wantHeading, 360f);
        }
    }
}
