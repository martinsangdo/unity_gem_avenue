using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AdCheck
{
    const string Pending="Sunegg.AdCheck";
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;

    public static void Run()
    {
        if(!Application.isBatchMode) throw new InvalidOperationException("Use a batch save.");
        EditorSceneManager.OpenScene("Assets/Scenes/EggRaid.unity");
        SessionState.SetBool(Pending,true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Register()=>EditorApplication.update+=Check;

    static void Require(bool condition,string reason)
    {
        if(!condition) throw new Exception(reason);
    }

    static void Check()
    {
        if(!SessionState.GetBool(Pending,false) || !EditorApplication.isPlaying || Time.frameCount<4) return;
        var game=UnityEngine.Object.FindAnyObjectByType<EggRaid>();
        string key=null;
        int status=1;
        try
        {
            Require(game,"EggRaid missing");
            key=(string)typeof(EggRaid).GetField("saveKey",Private).GetValue(game);
            Require(key.StartsWith("Sunegg.Progress.v1.test.",StringComparison.Ordinal),"Expected isolated batch save");
            Exercise(game);
            Debug.Log("AD CHECK PASSED");
            status=0;
        }
        catch(Exception error) { Debug.LogException(error); }
        finally
        {
            SessionState.EraseBool(Pending);
            if(game) typeof(EggRaid).GetField("ready",Private).SetValue(game,false);
            if(key!=null && key.StartsWith("Sunegg.Progress.v1.test.",StringComparison.Ordinal))
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
            EditorApplication.Exit(status);
        }
    }

    static void Exercise(EggRaid game)
    {
        var adapter=typeof(EggRaid).Assembly.GetType("SuneggAdMob");
        Require(!(bool)adapter.GetProperty("LiveUnits",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null),"Editor selected production units");
        object Get(string name)=>typeof(EggRaid).GetField(name,Private).GetValue(game);
        void Set(string name,object value)=>typeof(EggRaid).GetField(name,Private).SetValue(game,value);
        object Call(string name,object arg)=>typeof(EggRaid).GetMethod(name,Private).Invoke(game,new[]{arg});
        bool Allowed(int kind)=>(bool)Call("AdAllowed",kind);
        void Show(int kind)
        {
            Require(Allowed(kind),"Unexpected restriction for kind "+kind);
            Call("BeginAd",kind);
            Require((bool)Get("adShowing"),"Editor simulation did not start");
            for(int i=0;i<3;i++) Require(!Allowed(i),"Overlapping ad allowed");
        }
        void Finish(bool earned)
        {
            Call("FinishAd",earned);
            Require(!(bool)Get("adShowing"),"Simulation did not close");
        }

        const int Full=0, Gift=1, Delivery=2;
        Set("adMinutes",0f);
        Require(Allowed(Full),"First eligible transition blocked at launch");
        Set("coins",20);
        object Bonus()
        {
            var rect=(Rect)typeof(EggRaid).GetProperty("AdRect",Private).GetValue(game);
            var action=Call("ShopAt",rect.center);
            Require(action.ToString()=="Bonus","Bonus touch target");
            return action;
        }
        for(int level=1;level<=8;level++)
        {
            Set("expeditionLevel",level>=3 ? level : 0);
            Set("atSea",level==2);
            Require(Allowed(Gift),"Fresh gift missing in level "+level);
            Bonus();
        }
        Set("expeditionLevel",0);
        Set("atSea",false);
        Set("simulateOffline",true);
        Require(!(bool)Call("BeginAd",Gift) && (int)Get("adAttempts")==0,"Offline consumed reward");
        Require((string)Call("RewardState",Gift)=="Offline","Missing offline status");
        Set("simulateOffline",false);
        void Watch(string name)
        {
            var action=Bonus();
            Call("Purchase",action);
            Require((bool)Get("bonusOpen") && Time.timeScale==0,"Bonus menu did not pause");
            var target=(Rect)Call("SettingsRow",name=="AdGift"?1:2);
            var watch=Call("ShopAt",target.center);
            Require(watch.ToString()==name,"Wrong bonus target "+watch);
            Call("Purchase",watch);
            Require((bool)Get("adShowing") && Time.timeScale==0,"Video did not pause");
        }
        Show(Gift);
        typeof(EggRaid).GetMethod("PresentationFailed",Private).Invoke(game,null);
        Require((int)Get("adAttempts")==0 && Allowed(Gift) && Time.timeScale==1,"Failed presentation charged");
        Watch("AdGift");
        Finish(true);
        Require((int)Get("coins")==35 && (bool)Get("adGiftClaimed") && !Allowed(Gift),"Daily gift");
        Finish(true);
        Require((int)Get("coins")==35,"Duplicate dismissal granted coins twice");
        Require(!Allowed(Full),"Reward should delay interstitial");

        Set("adDeliveryOffer",true);
        Watch("AdDelivery");
        Finish(false);
        Require((int)Get("coins")==35 && (int)Get("adAttempts")==2,"Skipped video payout or attempts");
        Set("adDeliveryOffer",true);
        Show(Delivery);
        Finish(true);
        Require((int)Get("coins")==40,"Delivery bonus");
        Set("coins",0);
        typeof(EggRaid).GetMethod("LoadProgress",Private).Invoke(game,null);
        Require((int)Get("coins")==40,"Daily and delivery bonuses did not survive reload");
        for(int attempt=4;attempt<=6;attempt++)
        {
            Set("adDeliveryOffer",true);
            Show(Delivery);
            Finish(false);
            Require((int)Get("adAttempts")==attempt,"Shared attempt count");
        }
        Set("adGiftClaimed",false);
        Set("adDeliveryOffer",true);
        Require(!Allowed(Delivery) && !Allowed(Gift),"Shared daily reward cap");
        Set("adGiftClaimed",true);

        for(int count=1;count<=2;count++)
        {
            Set("adMinutes",2.99f);
            Require(!Allowed(Full),"Interstitial cooldown");
            Set("adMinutes",3f);
            Show(Full);
            Require((int)Get("adDailyFull")==count && (int)Get("adInterstitials")==count,"Full ad counts");
            Finish(false);
        }
        Set("adMinutes",3f);
        Require(!Allowed(Full),"Session cap");
        Set("adInterstitials",0);
        Require(Allowed(Full),"Next session");
        Set("adDailyFull",4);
        Require(Allowed(Full),"Fifth daily interstitial blocked");
        Set("adDailyFull",5);
        Require(!Allowed(Full),"Daily interstitial cap");
        Require((int)Get("coins")==40,"Interstitial changed coins");

        var runner=(Transform)Get("runner");
        int[] tiers=(int[])Get("tierCounts");
        for(int i=0;i<7;i++) tiers[i]=1;
        Set("hatched",7);
        Set("adDailyFull",0);
        Set("adAttempts",0);
        Set("adDeliveryOffer",false);
        Set("adMinutes",3f);
        runner.position=new Vector3(-21,0,-10);
        Call("SailTo",2);
        Require((bool)Get("atSea") && !(bool)Get("adShowing"),"Ordinary ferry interrupted");
        void Deliver(int item)
        {
            Set("carried",item);
            typeof(EggRaid).GetMethod("StepHunt",Private).Invoke(game,null);
        }
        int PendingDestination()=>(int)Get("pendingAdDestination");
        Require(PendingDestination()==0,"Unexpected initial destination");
        Deliver(3);
        Require((int)Get("coins")==45,"First discovery payout");
        Require(Allowed(Delivery) && !Allowed(Gift) && PendingDestination()==3 && !(bool)Get("adShowing"),
            "Final discovery offer, shared gift or destination");
        Set("pendingAdDestination",0);
        typeof(EggRaid).GetMethod("LoadProgress",Private).Invoke(game,null);
        Require(PendingDestination()==3 && !(bool)Get("adShowing"),"Pending crossing lost or shown on reload");
        Set("adDeliveryOffer",false);
        Deliver(0);
        Require(Allowed(Delivery) && (int)Get("coins")==57 && PendingDestination()==3 && !(bool)Get("adShowing"),
            "Repeat payout or pending departure lost");
        runner.position=new Vector3(-25,0,-9);
        Call("SailTo",2);
        Require(PendingDestination()==3 && !(bool)Get("adShowing"),"Same destination consumed opportunity");
        Call("SailTo",3);
        Require((bool)Get("adShowing") && (bool)Get("atSea"),"Missing first 2 to 3 departure break");
        Finish(false);
        Require((int)Get("expeditionLevel")==3 && (int)Get("coins")==57 && Time.timeScale==1 &&
            PendingDestination()==0,"Departure failed");

        Set("adMinutes",3f);
        runner.position=Vector3.zero;
        Call("SailTo",2);
        Require((bool)Get("atSea") && !(bool)Get("adShowing"),"Return trip interrupted");
        Deliver(0);
        Require(PendingDestination()==0,"Repeat rearmed transition");
        runner.position=new Vector3(-25,0,-9);
        Call("SailTo",3);
        Require((int)Get("expeditionLevel")==3 && !(bool)Get("adShowing"),"Replay interrupted");

        var deliveries=(int[])Get("deliveries");
        for(int level=3;level<=6;level++)
        {
            deliveries[level-3]=3;
            if(level==6) Set("beaverParts",7);
            Set("adMinutes",level==4 ? 2.99f : 3f);
            Set("simulateOffline",level==6);
            Call("RecordDelivery",true);
            Require(PendingDestination()==(level%2==0 ? level+1 : 0) && !(bool)Get("adShowing"),
                "Wrong completion eligibility in level "+level);
            runner.position=Vector3.zero;
            Call("SailTo",level+1);
            Require((int)Get("expeditionLevel")==level+1 && !(bool)Get("adShowing") &&
                (int)Get("adInterstitials")==1 && PendingDestination()==0 && Time.timeScale==1,
                "Unexpected interruption or charge leaving level "+level);
        }
        Set("simulateOffline",false);

        Call("SetSettingsOpen",true);
        var header=(Rect)Call("SettingsRow",0);
        for(int tap=1;tap<=5;tap++)
        {
            var info=Call("SettingsActionAt",header.center);
            Require(info.ToString()=="AdInfo","Diagnostic header target");
            Call("Purchase",info);
            Require((bool)Get("adDiagnostics")==(tap==5),"Diagnostic gesture tap "+tap);
        }
        void Back()=>typeof(EggRaid).GetMethod("HandleBack",Private).Invoke(game,null);
        Back();
        Require(!(bool)Get("adDiagnostics") && (bool)Get("settingsOpen"),"Diagnostics Back");
        Back();
        Require(!(bool)Get("settingsOpen") && Time.timeScale==1,"Settings Back");
        Set("adDay",-1);
        typeof(EggRaid).GetMethod("RefreshAdDay",Private).Invoke(game,null);
        Require(Allowed(Gift) && (int)Get("adAttempts")==0 && (int)Get("adDailyFull")==0,"Daily reset");
    }
}
