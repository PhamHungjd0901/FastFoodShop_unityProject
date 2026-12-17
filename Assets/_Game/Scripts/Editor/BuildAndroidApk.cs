using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace FastFoodPrototype.Editor
{
    public static class BuildAndroidApk
    {
        public const string Output = "D:/CongNgheMoi/output/Android/FastFood-District1.apk";

        [MenuItem("Fast Food Prototype/Build Android APK")]
        public static void Run()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Output));
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.fastfood.district1");
            PlayerSettings.productName = "Fast Food District 1";
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel35;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.splitApplicationBinary = false;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ETC2;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Game/Scenes/Restaurant_District1.unity" },
                locationPathName = Output,
                target = BuildTarget.Android,
                options = BuildOptions.CompressWithLz4
            });
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(Output), "BuildResult.txt"),
                $"Result {report.summary.result}\nErrors {report.summary.totalErrors}\nWarnings {report.summary.totalWarnings}\n" +
                $"Size {report.summary.totalSize}\nTime {report.summary.totalTime}\nAPK {Output}\n");
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Android APK failed. See output/Android/Unity.log.");
            Debug.Log("ANDROID_APK_READY " + Output);
        }
    }
}
