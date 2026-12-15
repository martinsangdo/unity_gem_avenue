using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Runs the three discovery regions through the same Move and StepTrail entry
// points as joystick play. Batch mode supplies a separate PlayerPrefs save.
public static class DiscoveryRoutes
{
    const string Pending="Sunegg.DiscoveryRoutes.Pending";
    const BindingFlags Fields=BindingFlags.Instance|BindingFlags.NonPublic;
    const float Frame=.04f, HalfStick=5.4f*.5f;

    public static void Run()
    {
        if(!Application.isBatchMode) throw new InvalidOperationException("Use an isolated batch-mode project for this save fixture.");
        EditorSceneManager.OpenScene("Assets/Scenes/EggRaid.unity");
        SessionState.SetBool(Pending,true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Register()=>EditorApplication.update+=Check;

    static void Check()
    {
        if(!SessionState.GetBool(Pending,false) || !EditorApplication.isPlaying || Time.frameCount<3) return;
        SessionState.SetBool(Pending,false);
        var raid=UnityEngine.Object.FindAnyObjectByType<EggRaid>();
        try
        {
            CheckTrips(raid);
            CheckTrips(raid,true);
            Debug.Log("DISCOVERY ROUTES PASSED: both ferry orders and reloads, half-stick deliveries, captures and retries, downhill braking, orchestra responses.");
            EditorApplication.Exit(0);
        }
        catch(Exception error) {Debug.LogException(error);EditorApplication.Exit(1);}
        finally
        {
            typeof(EggRaid).GetField("ready",Fields).SetValue(raid,false);
            PlayerPrefs.DeleteKey((string)typeof(EggRaid).GetField("saveKey",Fields).GetValue(raid));
            PlayerPrefs.Save();
        }
    }

    public static void CheckTrips(EggRaid raid,bool bellFirst=false)
    {
        Type game=typeof(EggRaid);
        object Field(string name)=>game.GetField(name,Fields).GetValue(raid);
        void Call(string method,params object[] args)=>game.GetMethod(method,Fields).Invoke(raid,args);
        bool Held()=>(bool)Field("holdingParcel");
        var runner=(Transform)Field("runner");
        string key=(string)Field("saveKey");
        PlayerPrefs.SetString(key,"{\"pets\":8,\"counts\":[1,1,1,1,1,1,1,1],\"visitedIslands\":true,\"expeditionLevel\":6,\"deliveries\":[3,3,3,0,0,0]}");
        Call("LoadProgress");Call("ApplyRegion");
        void Require(bool condition,string msg)
        { if(!condition) throw new Exception(msg+" at "+runner.position); }
        for(int level=6;level<=(bellFirst?6:8);level++)
        {
            if(level>6) Call("SailTo",level);
            if((bool)Field("adShowing"))
            {
                Require(level==7,"Unexpected ad before level "+level);
                Call("FinishAd",false);
            }
            Require((int)Field("expeditionLevel")==level,"Failed to enter level "+level);
            object map=Field("trail");
            Type type=map.GetType();
            object Use(string method,params object[] args)=>type.GetMethod(method).Invoke(map,args);
            var move=type.GetMethod("Move");
            var tick=game.GetMethod("StepTrail",Fields);
            var bank=(int[])Field("deliveries");
            var root=(Transform)Field("trailRoot");
            void Step(Vector3 delta)
            {
                delta.y=0;
                runner.position=(Vector3)move.Invoke(map,new object[]{runner.position,Vector3.ClampMagnitude(delta,HalfStick*Frame)});
                tick.Invoke(raid,new object[]{Frame});
            }
            void Walk(float x,float z,bool mayLose=false,float margin=.26f)
            {
                var target=new Vector3(x,0,z);
                bool held=Held();
                for(int i=0;i<650;i++)
                {
                    Vector3 d=target-runner.position;d.y=0;
                    if(d.sqrMagnitude<margin*margin || held && !Held() && (mayLose || bank[level-3]>0 && runner.position.sqrMagnitude<2.11f)) return;
                    Step(d);
                    if(held && !Held() && runner.position.sqrMagnitude<.001f && !mayLose)
                        throw new Exception($"Unexpected capture in {level}, walking toward {target}");
                }
                throw new Exception($"Level {level} stalled at {runner.position} walking toward {target}");
            }
            void WaitForClearCycle(string sign)
            {
                var feet=root.Find(sign+"/Walk footprints");
                Require(feet!=null,"Missing crossing cue "+sign);
                for(int frame=0;frame<350 && feet.gameObject.activeInHierarchy;frame++) Step(Vector3.zero);
                Require(!feet.gameObject.activeInHierarchy,sign+" warning never appeared");
                for(int frame=0;frame<350 && !feet.gameObject.activeInHierarchy;frame++) Step(Vector3.zero);
                Require(feet.gameObject.activeInHierarchy,sign+" never cleared");
            }
            void Play(int s,int i)
            {
                Require((bool)Use("CanPlay",s,Held(),runner.position),"Instrument unavailable");
                Use("Play",s,Held(),i,false);
            }
            void WaitForCapture(int s)
            {
                for(int i=0;i<450 && Held();i++) Step(Vector3.zero);
                Require(!Held() && bank[level-3]==s && runner.position.sqrMagnitude<.001f,"Capture did not preserve progress in level "+level);
            }
            void FerryOut(int side)
            {
                Walk(0,3.2f);Walk(side*8,9.4f);Walk(side*8,11.5f);
            }
            void FerryBack(int side)
            {
                Walk(side*8,11);Walk(side*8,9);Walk(0,2.35f);Walk(0,0);
            }
            for(int s=0;s<3;s++)
            {
                if(level==6)
                {
                    if(s==0)
                    {
                        Walk(-14.8f,0);Walk(-14.8f,5.4f);Walk(-18,6);
                        Require(Held(),"Paddle pickup failed");
                        Walk(-15,5);Walk(-12,6);Walk(-10.5f,5.6f);
                        var feet=root.Find("Trunk crossing 1/Walk footprints");
                        for(int frame=0;frame<200 && !feet.gameObject.activeInHierarchy;frame++) Step(Vector3.zero);
                        Require(feet.gameObject.activeInHierarchy,"First trunk never settled");
                        Walk(-10.5f,.3f);Walk(0,0);
                    }
                    else
                    {
                        int side=(s==1 ? 1 : -1)*(bellFirst ? -1 : 1);
                        // Reach the bank first, then slide sideways into the berth.
                        Walk(0,3.2f);
                        for(int i=0;i<60;i++) Step(Vector3.forward);
                        bool Riding()=>(bool)type.GetProperty("Aboard").GetValue(map);
                        Require(Riding(),"Ferry did not board");
                        for(int i=0;i<75 && Riding();i++) Step(Vector3.right*side - Vector3.forward*(s==2?.01f:0));
                        Require(!Riding() && runner.position.x*side>6,"Missed sideways island landing");
                        for(int i=0;i<80;i++) Step(Vector3.back);
                        Require(Riding(),"Ferry did not reboard");
                        for(int i=0;i<75 && Riding();i++) Step(Vector3.left*side + Vector3.forward*(s==2?.01f:0));
                        Require(!Riding() && runner.position.z<1,"Missed sideways home landing");
                        void Fetch()
                        {
                            FerryOut(side);
                            if(side>0) {Walk(11.8f,12);Walk(11.8f,15);}
                            if(side<0)
                            {
                                Walk(-8.7f,11.4f);
                                var feet=root.Find("Trunk crossing 2/Walk footprints");
                                for(int frame=0;frame<340 && !feet.gameObject.activeInHierarchy;frame++) Step(Vector3.zero);
                                Walk(-8.7f,13.6f);
                            }
                            if(side>0) {Walk(9,15);Walk(10,19);Walk(13,21);Walk(16,18);}
                            else {Walk(-8,15);Walk(-8,19);Walk(-11,21);Walk(-14,19);}
                            Require(Held(),"Ferry find unavailable");
                        }
                        Fetch();
                        if(side>0)
                        {
                            Walk(12,15);Walk(9,15);Walk(8.3f,12.5f,true);
                            WaitForCapture(s);
                            Fetch();Walk(11.8f,15);Walk(11.8f,12);
                        }
                        if(side<0)
                        {
                            // The broad stump on the east side is outside the crown.
                            Walk(-8,15);Walk(-9.47f,13.65f);
                            WaitForClearCycle("Trunk crossing 2");
                            Walk(-8.7f,13.65f);Walk(-8.7f,11.1f);
                        }
                        FerryBack(side);
                        int expected=s==2 ? 7 : bellFirst ? 3 : 5;
                        Require((int)type.GetProperty("PartsMask").GetValue(map)==expected,"Lost ferry fitting choice");
                        if(s==1)
                        {
                            Call("LoadProgress");
                            Call("ApplyRegion");
                            map=Field("trail");
                            root=(Transform)Field("trailRoot");
                            bank=(int[])Field("deliveries");
                            Require(bank[3]==2 && (int)type.GetProperty("PartsMask").GetValue(map)==expected,
                                "Ferry fitting lost on reload");
                        }
                    }
                }
                else if(level==7)
                {
                    void Uphill()
                    {
                        Walk(-5,4);Walk(-8,8);Walk(-6,13);
                        if(s==0) Walk(-12,14);
                        if(s==1) {Walk(-5,18);Walk(0,19);Walk(7,18);Walk(12,17);Walk(13,21);}
                        if(s==2) {Walk(-5,18);Walk(-4,28);Walk(0,32);}
                        Require(Held(),"Fossil pickup failed");
                    }
                    Uphill();
                    if(s==1)
                    {
                        Walk(7,18);Walk(5.8f,16.2f,true);WaitForCapture(s);Uphill();Walk(7,18);
                        Walk(0,19);Walk(-5,18);
                    }
                    if(s==2)
                    {
                        Walk(4,28);Walk(0,24);Walk(4,21);Walk(7,18);Walk(3.8f,17);Walk(3.6f,16.25f);
                        WaitForClearCycle("Puff crossing");
                        Walk(5.1f,13);Walk(6,9.25f);
                        Vector3 stopped=runner.position;
                        for(int frame=0;frame<25;frame++) Step(Vector3.zero);
                        Require(Held() && Vector3.Distance(stopped,runner.position)<.01f,"Drift in snow pocket");
                        WaitForClearCycle("Penguin lane");
                        Walk(6,5);Walk(0,0);
                    }
                    else
                    {
                        Walk(-6,13);
                        Walk(-8,8);Walk(-5,4);Walk(0,0);
                    }
                }
                else
                {
                    void FindInstrument()
                    {
                        if(s==0) {Walk(-6,3);Walk(-10.5f,7.5f);Walk(-12,11);Walk(-16,8);Walk(-16,12);}
                        if(s==1) {Walk(-4,6);Walk(-7,10);Walk(-5.8f,15.5f);Walk(0,20);Walk(-4,24);Walk(0,27);}
                        if(s==2) {Walk(8.5f,4);Walk(12.3f,8.4f);Walk(16,8);Walk(16,12);}
                        Require(Held(),"Instrument pickup failed");
                    }
                    FindInstrument();
                    if(s==0)
                    {
                        Walk(-12,11);Walk(-7.8f,10.4f);Play(s,s);WaitForCapture(s);
                        FindInstrument();
                    }
                    Play(s,s);
                    for(int i=0;i<85;i++) Step(Vector3.zero);
                    if(s==0)
                    {
                        Walk(-12,11);Walk(-10.5f,7.5f);Walk(-6,3);
                    }
                    if(s==1)
                    {
                        Require(root.Find("Gathering moths").gameObject.activeSelf,"Flute missed the moths");
                        Walk(0,20);Walk(-5.8f,15.5f);Walk(-7,10);Walk(-4,6);
                    }
                    if(s==2)
                    {
                        Require(root.Find("Revealed upper bend").gameObject.activeSelf,"Final bend stayed covered");
                        Walk(12,15);Walk(10,12);Walk(8.7f,16);Walk(4.4f,16);Walk(6.2f,10);Walk(4,5);
                    }
                    Walk(0,0);
                }
                Require(!Held() && bank[level-3]==s+1,"Delivery failed "+level+"/"+s);
            }
            if(level==6)
            {
                Transform ferry=root.Find("Fitting ferry");
                Vector3 start=ferry.position;
                for(int frame=0;frame<60;frame++) Step(Vector3.zero);
                Require((ferry.position-start).sqrMagnitude>9 && Vector3.Distance(runner.position,ferry.position)<.75f,
                    "Completed ferry missed its celebration ride");
                for(int frame=0;frame<185;frame++) Step(Vector3.zero);
                Require(Vector3.Distance(start,ferry.position)<.25f && runner.position.sqrMagnitude<1.5f,
                    "Celebration failed to return to the dock");
            }
            if(level==8)
            {
                for(int i=0;i<3;i++)
                {
                    for(int frame=0;frame<10;frame++) Step(Vector3.zero);
                    Play(3,i);
                    var beats=(float[])type.GetField("beat",Fields).GetValue(map);
                    float now=(float)type.GetField("clock",Fields).GetValue(map);
                    Require(Mathf.Abs(beats[i]-now)<.01f,"Final instrument failed "+i);
                }
            }
            Debug.Log($"DISCOVERY HALF-STICK Level {level}: completed all three routes and capture/retry.");
        }
    }
}
