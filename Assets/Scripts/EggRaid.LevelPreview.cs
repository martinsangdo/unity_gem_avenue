#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed partial class EggRaid
{
    const string PreviewMenu="Sunegg/Play Level/";
    const string PreviewKey="Sunegg.LevelPreview.SaveKey";
    const string PreviewLevel="Sunegg.LevelPreview.Level";
    const string PreviousStart="Sunegg.LevelPreview.PreviousStartScene";

    [MenuItem(PreviewMenu+"1 - Home Harbor",false,1)]
    static void PreviewHarbor()=>StartPreview(1);
    [MenuItem(PreviewMenu+"2 - Tidal Islands",false,2)]
    static void PreviewIslands()=>StartPreview(2);
    [MenuItem(PreviewMenu+"3 - Lantern Mangroves",false,3)]
    static void PreviewMangroves()=>StartPreview(3);
    [MenuItem(PreviewMenu+"4 - Windward Cliffs",false,4)]
    static void PreviewCliffs()=>StartPreview(4);
    [MenuItem(PreviewMenu+"5 - Ember Caldera",false,5)]
    static void PreviewCaldera()=>StartPreview(5);
    [MenuItem(PreviewMenu+"6 - Beaver Bend",false,6)]
    static void PreviewBeaver()=>StartPreview(6);
    [MenuItem(PreviewMenu+"7 - Snowcap Rookery",false,7)]
    static void PreviewSnowcap()=>StartPreview(7);
    [MenuItem(PreviewMenu+"8 - Moonflower Cavern",false,8)]
    static void PreviewCavern()=>StartPreview(8);

    [MenuItem(PreviewMenu+"1 - Home Harbor",true)]
    [MenuItem(PreviewMenu+"2 - Tidal Islands",true)]
    [MenuItem(PreviewMenu+"3 - Lantern Mangroves",true)]
    [MenuItem(PreviewMenu+"4 - Windward Cliffs",true)]
    [MenuItem(PreviewMenu+"5 - Ember Caldera",true)]
    [MenuItem(PreviewMenu+"6 - Beaver Bend",true)]
    [MenuItem(PreviewMenu+"7 - Snowcap Rookery",true)]
    [MenuItem(PreviewMenu+"8 - Moonflower Cavern",true)]
    static bool CanStartPreview()=>!EditorApplication.isPlayingOrWillChangePlaymode &&
        !EditorApplication.isCompiling && !EditorApplication.isUpdating;

    static void StartPreview(int level)
    {
        if(!CanStartPreview()) return;
        var scene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/EggRaid.unity");
        if(!scene) throw new InvalidOperationException("Could not find the EggRaid scene for the level preview.");

        // This changes the scene Unity launches in Play Mode. The open editing
        // scenes, unsaved scene changes, selections and scene files stay in place.
        EndPreview();
        var original=EditorSceneManager.playModeStartScene;
        string previous=original ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(original)) : "";
        string key="Sunegg.LevelPreview."+Guid.NewGuid().ToString("N");
        SessionState.SetString(PreviousStart,previous);
        SessionState.SetString(PreviewKey,key);
        SessionState.SetInt(PreviewLevel,level);
        PlayerPrefs.SetInt(key+".Sound",PlayerPrefs.GetInt(ProgressKey+".Sound",1));
        PlayerPrefs.SetInt(key+".Minimap",PlayerPrefs.GetInt(ProgressKey+".Minimap",1));
        EditorSceneManager.playModeStartScene=scene;
        try {EditorApplication.EnterPlaymode();}
        catch {EndPreview();throw;}
    }

    void SelectEditorSave()
    {
        string key=SessionState.GetString(PreviewKey,"");
        if(key.Length==0)
        {
            saveKey=Application.isBatchMode ? ProgressKey+".test."+Guid.NewGuid() : ProgressKey;
            return;
        }
        saveKey=key;
        if(PlayerPrefs.HasKey(key)) return;

        // A reset inside the preview starts the selected level again. All
        // subsequent deliveries, scene reloads and preferences use this key.
        int level=SessionState.GetInt(PreviewLevel,1);
        var start=new SaveData { counts=new int[tierCounts.Length], deliveries=new int[deliveries.Length] };
        if(level>=2)
        {
            start.pets=level==2 ? nests.Length : tierCounts.Length;
            for(int i=0;i<start.pets;i++) start.counts[i]=1;
        }
        // With four eggs and no prior visit, LoadProgress runs the normal first ferry arrival.
        if(level>=3)
        {
            start.visitedIslands=true;
            start.expeditionLevel=level;
            for(int i=0;i<level-3;i++) start.deliveries[i]=3;
            if(level>6) start.beaverParts=7;
        }
        PlayerPrefs.SetString(key,JsonUtility.ToJson(start));
    }

    [InitializeOnLoadMethod]
    static void WatchPreview()
    {
        EditorApplication.playModeStateChanged-=PreviewModeChanged;
        EditorApplication.playModeStateChanged+=PreviewModeChanged;
        EditorApplication.quitting-=EndPreview;
        EditorApplication.quitting+=EndPreview;
    }
    static void PreviewModeChanged(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredEditMode) EndPreview();
    }
    static void EndPreview()
    {
        string key=SessionState.GetString(PreviewKey,"");
        if(key.Length==0) return;
        string previous=SessionState.GetString(PreviousStart,"");
        EditorSceneManager.playModeStartScene=previous.Length==0 ? null :
            AssetDatabase.LoadAssetAtPath<SceneAsset>(AssetDatabase.GUIDToAssetPath(previous));
        SessionState.EraseString(PreviewKey);
        SessionState.EraseString(PreviousStart);
        SessionState.EraseInt(PreviewLevel);
        PlayerPrefs.DeleteKey(key);
        PlayerPrefs.DeleteKey(key+".Ads");
        PlayerPrefs.DeleteKey(key+".Sound");
        PlayerPrefs.DeleteKey(key+".Minimap");
        PlayerPrefs.Save();
    }
}
#endif
