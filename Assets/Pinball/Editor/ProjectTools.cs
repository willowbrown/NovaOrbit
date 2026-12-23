using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Pinball.EditorTools
{
    public static class ProjectTools
    {
        const string ScenePath = "Assets/Pinball/Scenes/Pinball.unity";

        [MenuItem("Pinball/Set up project")]
        public static void Setup()
        {
            MakeMaterial("Assets/Pinball/Resources/PB_Base.mat", false);
            MakeMaterial("Assets/Pinball/Resources/PB_Emissive.mat", true);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Pinball Game").AddComponent<GameManager>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.companyName = "WilBrown Creative";
            PlayerSettings.productName = "Nova Orbit";
            PlayerSettings.bundleVersion = "1.0.0";
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Pinball/Icon/Icon.png");
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            AssetDatabase.SaveAssets();

            // writes the Visual Studio solution and C# project files
            Unity.CodeEditor.CodeEditor.CurrentEditor.SyncAll();
        }

        static void MakeMaterial(string path, bool emissive)
        {
            if (File.Exists(path)) return;
            var m = new Material(Shader.Find("Standard"));
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor("_EmissionColor", Color.white);
            }
            AssetDatabase.CreateAsset(m, path);
        }

        [MenuItem("Pinball/Build Windows game")]
        public static void Build()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/NovaOrbit/NovaOrbit.exe",
                target = BuildTarget.StandaloneWindows64
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError("Build failed: " + report.summary.result);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }
    }
}
