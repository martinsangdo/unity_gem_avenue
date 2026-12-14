using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FriendsCheck
{
    const string Pending="Sunegg.FriendsCheck";
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static int start;
    static bool errors;

    public static void Run()
    {
        if(!Application.isBatchMode) throw new InvalidOperationException("Use a batch save.");
        EditorSceneManager.OpenScene("Assets/Scenes/EggRaid.unity");
        SessionState.SetBool(Pending,true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Register()=>EditorApplication.update+=Check;

    static void Check()
    {
        if(!SessionState.GetBool(Pending,false) || !EditorApplication.isPlaying || Time.frameCount<4) return;
        var game=UnityEngine.Object.FindFirstObjectByType<EggRaid>();
        object Get(string key)=>typeof(EggRaid).GetField(key,Private).GetValue(game);
        void Set(string key,object value)=>typeof(EggRaid).GetField(key,Private).SetValue(game,value);
        object Call(string key,params object[] args)=>typeof(EggRaid).GetMethod(key,Private).Invoke(game,args);
        void Require(bool value,string reason) { if(!value) throw new Exception(reason); }
        var key=(string)Get("saveKey");
        try
        {
            if(start==0)
            {
                Application.logMessageReceived+=(message,trace,type)=>errors|=type==LogType.Exception || type==LogType.Error;
                PlayerPrefs.SetString(key,"{\"pets\":8,\"counts\":[1,1,1,1,1,1,1,1],\"visitedIslands\":true,\"deliveries\":[3,3,3,3,3,3]}");
                Call("LoadProgress");
                Require((int)Get("favorite")==0,"Legacy pet selection");
                for(int i=0;i<8;i++)
                {
                    Set("atSea",i==1);
                    Set("expeditionLevel",i>1?i+1:0);
                    Call("ApplyRegion");
                    Call("ChooseFriend",i);
                    var runner=(Transform)Get("runner");
                    runner.position=(Vector3)Get("lookout");
                    Call("TickCompanion");
                    var pet=(Transform)Get("companion");
                    Require(pet && pet.gameObject.activeInHierarchy && Vector3.Distance(pet.position,runner.position)<2,"Companion "+i);
                    Call("RevealVisitor");
                    Call("RevealVisitor");
                    Require((int)Get("albumMask")==((2<<i)-1),"Visitor "+i);
                    Call("SetFriends",true);
                    Require(Time.timeScale==0,"Menu pause");
                    Call("PlaceGift",i%6,i+1);
                    Call("HandleBack");
                    Require(Time.timeScale==1,"Back");
                }
                ((string[])Get("petNames"))[7]="Bubbles";
                for(int i=0;i<3;i++) { Call("SetFriends",true); Call("CareForFriend",i); }
                Require(((Transform)Get("companionBow")).gameObject.activeSelf,"Bow");
                Set("albumMask",0);
                Set("favorite",-1);
                ((string[])Get("petNames"))[7]="";
                ((int[])Get("villagePlots"))[1]=0;
                ((int[])Get("friendship"))[7]=0;
                Call("LoadProgress");
                Require((int)Get("favorite")==7 && ((int[])Get("friendship"))[7]==3 && ((string[])Get("petNames"))[7]=="Bubbles","Pet restore");
                Require((int)Get("albumMask")==255,"Album restore");
                Set("expeditionLevel",0);
                Call("ApplyRegion");
                Require(((int[])Get("builtPlots"))[1]==8 && ((Transform[])Get("residents"))[1],"Village restore");
                Set("splashEndsAt",0d);
                Call("SetFriends",true);
                start=Time.frameCount;
            }
            int frame=Time.frameCount-start;
            if(frame<18)
            {
                Set("friendPage",frame/6);
                if(frame%6==3) ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(System.IO.Path.GetTempPath(),"SuneggFriends"+frame/6+".png"));
                return;
            }
            Call("HandleBack");
            Call("ChooseFriend",-1);
            Call("SaveProgress");
            Call("LoadProgress");
            Require((int)Get("favorite")==-1 && !(Transform)Get("companion"),"Rest");
            Require(!errors,"Play Mode logged errors");
            Debug.Log("FRIENDS PASSED: eight regions, album, care, pause, village and save migration");
            Exit(0);
        }
        catch(Exception error) { Debug.LogException(error); Exit(1); }
        void Exit(int status)
        {
            SessionState.EraseBool(Pending);
            Set("ready",false);
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            EditorApplication.Exit(status);
        }
    }
}
