using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BasicMatchBuilder
{
    private const string ScenePath = "Assets/Scenes/BasicSpaceMatch.unity";
    private const string WindowsDirectory = "Builds/SpaceMatch Basic/Windows";
    private const string AndroidDirectory = "Builds/SpaceMatch Basic/Android";

    [MenuItem("Basic Space Match/Prepare Scene and Settings")]
    public static void PrepareProject()
    {
        PrepareSettings();
        AddTags();
        CreateGameScene();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Basic Space Match project prepared.");
    }

    [MenuItem("Basic Space Match/Build Windows")]
    public static void BuildWindows()
    {
        PrepareProject();
        Directory.CreateDirectory(WindowsDirectory);
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = Path.Combine(WindowsDirectory, "SpaceMatchBasic.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        LogResult("Windows", BuildPipeline.BuildPlayer(options));
    }

    [MenuItem("Basic Space Match/Build Android APK")]
    public static void BuildAndroid()
    {
        PrepareProject();
        Directory.CreateDirectory(AndroidDirectory);
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = Path.Combine(AndroidDirectory, "SpaceMatchBasic.apk"),
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        LogResult("Android", BuildPipeline.BuildPlayer(options));
    }

    private static void PrepareSettings()
    {
        PlayerSettings.companyName = "SBx Firm";
        PlayerSettings.productName = "Space Match Basic";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.sbxfirm.spacematchbasic");
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.sbxfirm.spacematchbasic");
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
        UnityEngine.Object[] settingsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (settingsAssets.Length > 0)
        {
            SerializedObject settings = new SerializedObject(settingsAssets[0]);
            SerializedProperty inputHandler = settings.FindProperty("activeInputHandler");
            if (inputHandler != null)
            {
                inputHandler.intValue = 0;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        QualitySettings.vSyncCount = 0;
    }

    private static void AddTags()
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets.Length == 0) return;
        SerializedObject manager = new SerializedObject(assets[0]);
        SerializedProperty tags = manager.FindProperty("tags");
        foreach (string tag in new[] { "Menu", "Game", "Board", "Tile", "Play", "Restart" })
        {
            bool found = false;
            for (int i = 0; i < tags.arraySize; i++)
                if (tags.GetArrayElementAtIndex(i).stringValue == tag) { found = true; break; }
            if (found) continue;
            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        }
        manager.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateGameScene()
    {
        NewSceneMode mode = Application.isBatchMode ? NewSceneMode.Single : NewSceneMode.Additive;
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, mode);
        GameObject cameraObject = new GameObject("Main Camera", typeof(Camera));
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.02f, 0.03f, 0.10f);

        GameObject gameObject = new GameObject("Basic Match Game");
        gameObject.tag = "Player";
        gameObject.AddComponent<BasicMatchGame>();
        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
        eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorSceneManager.CloseScene(scene, true);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }

    private static void LogResult(string platform, BuildReport report)
    {
        BuildSummary summary = report.summary;
        if (summary.result == BuildResult.Succeeded)
            Debug.Log($"{platform} basic build succeeded: {summary.outputPath} ({summary.totalSize} bytes)");
        else
            Debug.LogError($"{platform} basic build failed: {summary.result}");
    }
}
