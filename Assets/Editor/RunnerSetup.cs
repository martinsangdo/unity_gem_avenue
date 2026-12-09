using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class RunnerSetup
{
    const string Path = "Assets/Scenes/GemAvenue.unity";
    static RunnerSetup() { EditorApplication.delayCall += EnsureScene; }
    public static void EnsureScene()
    {
        if(System.IO.File.Exists(Path)) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        new GameObject("Gem Avenue").AddComponent<CityRunner>();
        EditorSceneManager.SaveScene(scene,Path);
        EditorBuildSettings.scenes = new[]{new EditorBuildSettingsScene(Path,true)};
        PlayerSettings.productName = "Gem Avenue";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        AssetDatabase.SaveAssets();
    }
}
