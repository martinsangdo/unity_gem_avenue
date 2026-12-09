using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RaidBuild
{
    const string ScenePath = "Assets/Scenes/EggRaid.unity";

    public static void Prepare()
    {
        if (!File.Exists(ScenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            new GameObject("Egg Raid").AddComponent<EggRaid>();
            EditorSceneManager.SaveScene(scene,ScenePath);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath,true) };
        PlayerSettings.productName="Sunegg Sprint";
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Build/Build Android Prototype")]
    public static void Android()
    {
        Prepare();
        Directory.CreateDirectory("Builds");
        EditorUserBuildSettings.buildAppBundle=false;
        var report=BuildPipeline.BuildPlayer(new[]{ScenePath},"Builds/SuneggSprint.apk",BuildTarget.Android,BuildOptions.Development);
        if(report.summary.result!=BuildResult.Succeeded) throw new Exception("Android build "+report.summary.result);
    }
}
