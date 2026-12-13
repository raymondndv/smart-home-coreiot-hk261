#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SmartHome24.Core;

namespace SmartHome24.EditorTools
{
    /// <summary>
    /// 1-click Unity 6 Editor tools:
    ///   - SmartHome24 -> 1. Setup Scene & Android Settings
    ///   - SmartHome24 -> 2. Build Android APK (SmartHome24-3D.apk)
    ///   - SmartHome24 -> 3. Build Windows Demo (.exe)
    /// </summary>
    public static class SmartHomeAutoSetup
    {
        private const string ScenePath = "Assets/Scenes/SmartHomeMain.unity";

        [MenuItem("SmartHome24/1. Setup Scene & Android Settings")]
        public static void SetupSceneAndSettings()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Scenes"));
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Resources"));

            // Bake a Standard material into Resources so Unity never strips the Standard shader in Android APK
            string matPath = "Assets/Resources/SmartHomeLitMat.mat";
            if (!File.Exists(matPath))
            {
                var sh = Shader.Find("Standard");
                if (sh != null)
                {
                    var mat = new Material(sh);
                    mat.EnableKeyword("_EMISSION");
                    AssetDatabase.CreateAsset(mat, matPath);
                }
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("SmartHome24_AppRoot");
            root.AddComponent<SmartHomeAppBootstrap>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            // Configure Mobile / Android & iOS Player Settings
            PlayerSettings.companyName = "Nhom24";
            PlayerSettings.productName = "SmartHome 3D CoreIoT";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.nhom24.smarthome3d");
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, "com.nhom24.smarthome3d");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            // iOS settings (ready for macOS Xcode / GitHub Actions unsigned IPA)
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.iOS.targetOSVersionString = "14.0";
            PlayerSettings.iOS.appleEnableAutomaticSigning = false;
            PlayerSettings.iOS.requiresFullScreen = true;

            AssetDatabase.SaveAssets();
            Debug.Log("[SmartHome24] Scene SmartHomeMain.unity, Android & iOS settings configured successfully!");
        }

        [MenuItem("SmartHome24/2. Build Android APK (SmartHome24-3D.apk)")]
        public static void BuildAndroidApk()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                EditorUtility.DisplayDialog(
                    "Thiếu Android Build Support",
                    "Unity 6000.6.7f1 chưa cài module Android Build Support.\n\n" +
                    "Hãy mở Unity Hub -> Installs -> 6000.6.7f1 -> Add modules -> chọn 'Android Build Support' (kèm OpenJDK + SDK & NDK Tools), sau đó chạy lại menu này!",
                    "Đã hiểu"
                );
                return;
            }

            SetupSceneAndSettings();
            string outApk = Path.GetFullPath(Path.Combine(Application.dataPath, "../../SmartHome24-3D.apk"));

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outApk,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[SmartHome24] Android APK Build: {report.summary.result} -> {outApk}");
        }

        [MenuItem("SmartHome24/3. Export iOS Xcode Project (for macOS / GitHub Actions .ipa)")]
        public static void ExportIosXcodeProject()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.iOS, BuildTarget.iOS))
            {
                Debug.LogError("[SmartHome24] Missing iOS Build Support module in Unity 6000.6.7f1! Install 'iOS Build Support' in Unity Hub first.");
                return;
            }

            SetupSceneAndSettings();
            string outXcode = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Build-iOS-Xcode"));
            Directory.CreateDirectory(outXcode);

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outXcode,
                target = BuildTarget.iOS,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[SmartHome24] iOS Xcode Export: {report.summary.result} -> {outXcode}");
        }

        [MenuItem("SmartHome24/4. Build Windows Demo (.exe)")]
        public static void BuildWindowsDemo()
        {
            if (!File.Exists(ScenePath)) SetupSceneAndSettings();
            string outExe = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Build-Windows/SmartHome24-3D.exe"));
            Directory.CreateDirectory(Path.GetDirectoryName(outExe));

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outExe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[SmartHome24] Windows Demo Build: {report.summary.result} -> {outExe}");
        }
    }
}
#endif
