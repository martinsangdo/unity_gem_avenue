using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Check the actual movement boundaries separately from scripted encounters.
// Run in a landscape batch player with -executeMethod ScenicRoutes.Run.
public static class ScenicRoutes
{
    const string Pending="Sunegg.CheckScenicRoutes";
    const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;

    public static void Run()
    {
        if(!Application.isBatchMode) throw new InvalidOperationException("This test needs the batch save slot.");
        EditorSceneManager.OpenScene("Assets/Scenes/EggRaid.unity");
        SessionState.SetBool(Pending,true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Register()=>EditorApplication.update+=Check;

    static void Check()
    {
        if(!SessionState.GetBool(Pending,false) || !EditorApplication.isPlaying || Time.frameCount<3) return;
        SessionState.EraseBool(Pending);
        var raid=UnityEngine.Object.FindFirstObjectByType<EggRaid>();
        var game=typeof(EggRaid);
        FieldInfo Field(string name)=>game.GetField(name,Private);
        int result=1;
        try
        {
            var scenic=game.Assembly.GetType("ScenicTrail",true);
            var player=(Transform)Field("runner").GetValue(raid);
            for(int level=1;level<=8;level++)
            {
                Field("atSea").SetValue(raid,level==2);
                Field("expeditionLevel").SetValue(raid,level>=3?level:0);
                game.GetMethod("ApplyRegion",Private).Invoke(raid,null);
                var visitor=(Transform)Field("visitor").GetValue(raid);
                var path=(Vector3[])scenic.GetMethod("Points").Invoke(null,new object[]{level});
                object region=level==1?null:Field(level==2?"islands":"trail").GetValue(raid);
                var move=region==null?game.GetMethod("MoveHarbor",BindingFlags.NonPublic|BindingFlags.Static)
                    :region.GetType().GetMethod("Move");
                var reveal=game.GetMethod("RevealVisitor",Private);
                reveal.Invoke(raid,null);
                if(visitor.gameObject.activeSelf) throw new Exception($"Visitor visible at arrival in {level}");
                var foot=(Vector3)scenic.GetMethod("Ground").Invoke(null,new object[]{level,path[0]});
                for(int step=1;step<=2*(path.Length-1);step++)
                {
                    int index=step<path.Length?step:2*(path.Length-1)-step;
                    for(int frame=0;;frame++)
                    {
                        var delta=path[index]-foot;
                        delta.y=0;
                        if(delta.magnitude<.11f) break;
                        if(frame>=180) throw new Exception($"Level {level} blocked at {foot} toward {path[index]}");
                        foot=(Vector3)move.Invoke(region,new object[]{foot,delta.normalized*(2.7f*.04f)});
                    }
                    if(index!=path.Length/2) continue;
                    player.position=foot;
                    reveal.Invoke(raid,null);
                    if(!visitor.gameObject.activeInHierarchy) throw new Exception($"Visitor missing in {level}");
                }
            }
            Debug.Log("SCENIC ROUTES PASSED: eight round trips and visitor reveals");
            result=0;
        }
        catch(Exception error) { Debug.LogException(error); }
        finally
        {
            if(raid)
            {
                Field("ready").SetValue(raid,false);
                PlayerPrefs.DeleteKey((string)Field("saveKey").GetValue(raid));
                PlayerPrefs.Save();
            }
            EditorApplication.Exit(result);
        }
    }
}
