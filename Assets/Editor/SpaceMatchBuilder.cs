using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SpaceMatchBuilder
{
    private const string ScenePath = "Assets/Scenes/SpaceMatch.unity";
    private const string WindowsDirectory = "Builds/SpaceMatch v2/Windows";
    private const string AndroidDirectory = "Builds/SpaceMatch v2/Android";

    [MenuItem("Space Match/Prepare Scene and Settings")]
    public static void PrepareProject()
    {
        PrepareSettings();
        CreateGameScene();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Space Match project prepared.");
    }

    [MenuItem("Space Match/Build Windows")]
    public static void BuildWindows()
    {
        PrepareProject();
        Directory.CreateDirectory(WindowsDirectory);
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = Path.Combine(WindowsDirectory, "SpaceMatch.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        LogBuildResult("Windows", report);
    }

    [MenuItem("Space Match/Build Android APK")]
    public static void BuildAndroid()
    {
        PrepareProject();
        Directory.CreateDirectory(AndroidDirectory);
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = Path.Combine(AndroidDirectory, "SpaceMatch.apk"),
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        LogBuildResult("Android", report);
    }

    private static void PrepareSettings()
    {
        PlayerSettings.companyName = "SBx Firm";
        PlayerSettings.productName = "Space Match";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.sbxfirm.spacematch");
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.sbxfirm.spacematch");
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.runInBackground = true;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetIl2CppCompilerConfiguration(BuildTargetGroup.Android, Il2CppCompilerConfiguration.Release);
        PlayerSettings.SetApiCompatibilityLevel(BuildTargetGroup.Android, ApiCompatibilityLevel.NET_Standard);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
        UnityEngine.Object[] projectSettingsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (projectSettingsAssets.Length > 0)
        {
            SerializedObject settings = new SerializedObject(projectSettingsAssets[0]);
            SerializedProperty inputHandler = settings.FindProperty("activeInputHandler");
            if (inputHandler != null)
            {
                inputHandler.intValue = 0;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        QualitySettings.vSyncCount = 0;
    }

    private static void CreateGameScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.02f, 0.03f, 0.10f);
        cameraObject.AddComponent<AudioListener>();

        GameObject gameObject = new GameObject("Space Match Game");
        gameObject.AddComponent<SpaceMatchGame>();
        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
        eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true)
        };
    }

    private static void LogBuildResult(string platform, BuildReport report)
    {
        BuildSummary summary = report.summary;
        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"{platform} build succeeded: {summary.outputPath} ({summary.totalSize} bytes)");
        }
        else
        {
            Debug.LogError($"{platform} build failed: {summary.result}");
        }
    }
}
