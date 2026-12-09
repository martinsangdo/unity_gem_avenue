using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RaidSmokeTest
{
    const string Key="Sunegg.RunSmokeTest";
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/EggRaid.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Register() => EditorApplication.update += Check;

    static void Check()
    {
        if(!SessionState.GetBool(Key,false) || !EditorApplication.isPlaying || Time.frameCount<3) return;
        SessionState.SetBool(Key,false);
        try
        {
            var raid=UnityEngine.Object.FindFirstObjectByType<EggRaid>();
            var runner=GameObject.Find("Raider").transform;
            var guard=GameObject.Find("Nest guard").transform;
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var step=typeof(EggRaid).GetMethod("StepRaid",flags);
            var phase=typeof(EggRaid).GetField("phase",flags);
            void Tick(float seconds) => step.Invoke(raid,new object[]{seconds});
            void Expect(string state)
            {
                if(phase.GetValue(raid).ToString()!=state) throw new Exception("Expected "+state);
            }
            var getGuide=typeof(EggRaid).GetMethod("GetGuide",flags);
            void ExpectGuide(string icon,Vector3 destination)
            {
                if(getGuide==null) throw new Exception("Missing objective guide");
                object[] result={null,null,null};
                getGuide.Invoke(raid,result);
                Vector3 offset=(Vector3)result[0]-destination;
                if(result[1].ToString()!=icon || new Vector2(offset.x,offset.z).sqrMagnitude>.01f ||
                    string.IsNullOrWhiteSpace((string)result[2]))
                    throw new Exception($"Expected {icon} guide at {destination}, got {result[1]} at {result[0]} with caption '{result[2]}'");
            }
            void CheckCarry(Transform item, System.Action update)
            {
                Quaternion original=runner.rotation;
                foreach(float turn in new[]{0f,90f})
                {
                    runner.rotation=original*Quaternion.Euler(0,turn,0);
                    update();
                    Vector3 offset=runner.InverseTransformPoint(item.position);
                    if(Mathf.Abs(offset.x)>.25f || offset.y<.85f || offset.y>1.5f || offset.z<.3f || offset.z>.8f)
                        throw new Exception(item.name+" outside chest carry position: "+offset);
                }
                runner.rotation=original;
                update();
            }
            void ExpectCrossing(string signName,bool canCross)
            {
                var sign=GameObject.Find(signName);
                if(!sign) throw new Exception("Missing crossing sign: "+signName);
                var wait=sign.transform.Find("Wait hand");
                var walk=sign.transform.Find("Walk footprints");
                if(!wait || !walk || walk.gameObject.activeInHierarchy!=canCross || wait.gameObject.activeInHierarchy==canCross)
                    throw new Exception("Wrong crossing pictures on "+signName+"; expected "+(canCross?"walk":"wait"));
            }
            var home=runner.position;
            var nest=GameObject.Find("Nest").transform.position;
            if(!Resources.Load<Texture2D>("GuidePictures")) throw new Exception("Missing picture guide atlas");
            ExpectGuide("Egg",nest);
            runner.position=nest - Vector3.right*1.9f;
            Tick(.02f);
            Expect("Carrying");
            ExpectGuide("Home",home);
            CheckCarry(GameObject.Find("Sun egg").transform,()=>Tick(0));
            var distance=Vector3.Distance(runner.position,guard.position);
            Tick(1f);
            if(guard.position == runner.position || Mathf.Abs(Vector3.Distance(runner.position,guard.position)-distance)>.001f)
                throw new Exception("Guard moved during pickup grace period");
            Tick(1.7f);
            if(Vector3.Distance(runner.position,guard.position)>=distance) throw new Exception("Guard did not chase");
            guard.position=runner.position;
            Tick(.02f);
            Expect("Exploring");
            if(runner.position!=home) throw new Exception("Caught runner did not respawn");
            runner.position=nest;
            Tick(.02f);
            runner.position=home;
            Tick(.02f);
            Expect("Hatching");
            Tick(1.3f);
            Expect("Exploring");
            if(!GameObject.Find("Hatchling 1")) throw new Exception("Missing hatchling");
            var balance=typeof(EggRaid).GetField("coins",flags);
            var buy = typeof(EggRaid).GetMethod("BuySpeed",flags);
            int Balance() => (int)typeof(EggRaid).GetField("coins",flags).GetValue(raid);
            float Speed() => (float)typeof(EggRaid).GetProperty("RunSpeed",flags).GetValue(raid);
            float initialSpeed = Speed();
            if (Balance()!=0) throw new Exception("Hatching awarded coins");
            balance.SetValue(raid,9);
            buy.Invoke(raid,null);
            if (Balance()!=9 || Speed()!=initialSpeed) throw new Exception("Unaffordable purchase");
            balance.SetValue(raid,10);
            buy.Invoke(raid,null);
            if (Balance()!=0 || Speed()<=initialSpeed) throw new Exception("Speed upgrade failed");
            runner.position=nest;
            Tick(.02f);
            Expect("Carrying");
            string key=(string)typeof(EggRaid).GetField("saveKey",flags).GetValue(raid);
            runner.position=home;
            Tick(.02f);
            Tick(1.3f);
            foreach(var name in new[]{"Jade","Amethyst"})
            {
                var site=GameObject.Find(name+" nest").transform;
                var sentinel=GameObject.Find(name+" guardian").transform;
                runner.position=site.position;
                Tick(.02f);
                Expect("Carrying");
                float grace=name=="Jade"?2.4f:2.1f;
                Tick(grace);
                float before=Vector3.Distance(sentinel.position,runner.position);
                Tick(.1f);
                float moved=before-Vector3.Distance(sentinel.position,runner.position);
                if(Mathf.Abs(moved-(name=="Jade"?.35f:.40f))>.01f) throw new Exception("Wrong guard speed: "+name);
                // A half-second steering pause followed by a sustained escape at starting speed.
                Tick(.5f);
                bool chasedBeyondTwelve=false;
                for(int frame=0;frame<500 && phase.GetValue(raid).ToString()=="Carrying";frame++)
                {
                    runner.position=Vector3.MoveTowards(runner.position,home,5.4f*.02f);
                    float beforeStep=Vector3.Distance(sentinel.position,runner.position);
                    Tick(.02f);
                    if(Vector3.Distance(runner.position,site.position)>12.5f && Vector3.Distance(runner.position,home)>2)
                    {
                        if(Vector3.Distance(sentinel.position,runner.position)>=beforeStep)
                            throw new Exception("Guard abandoned a distant carrier: "+name);
                        chasedBeyondTwelve=true;
                    }
                }
                Expect("Hatching");
                if(!chasedBeyondTwelve) throw new Exception("Long pursuit was not exercised");
                Tick(1.3f);
                runner.position=site.position;
                Tick(.02f);
                Expect("Exploring");
            }
            if (Balance()!=0) throw new Exception("Pets awarded coins during play");
            var load=typeof(EggRaid).GetMethod("LoadProgress",flags);
            var store=PlayerPrefs.GetString(key);
            // Simulate ten elapsed seconds and a fresh game instance using the real save payload.
            var then=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()-10000;
            store=store.Insert(1,"\"settledAt\":"+then+",\"milliCoins\":999,");
            PlayerPrefs.SetString(key,store);
            var restored=new GameObject("Restore check").AddComponent<EggRaid>();
            typeof(EggRaid).GetField("saveKey",flags).SetValue(restored,key);
            typeof(EggRaid).GetField("islandMaterial",flags).SetValue(restored,
                typeof(EggRaid).GetField("islandMaterial",flags).GetValue(raid));
            load.Invoke(restored,null);
            if((int)balance.GetValue(restored)!=Balance())
                throw new Exception("Offline time changed the saved balance");
            PlayerPrefs.SetString(key,"{\"pets\":3,\"balance\":17,\"level\":2,\"settledAt\":"+DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()+"}");
            var legacy=new GameObject("Legacy restore check").AddComponent<EggRaid>();
            typeof(EggRaid).GetField("saveKey",flags).SetValue(legacy,key);
            typeof(EggRaid).GetField("islandMaterial",flags).SetValue(legacy,
                typeof(EggRaid).GetField("islandMaterial",flags).GetValue(raid));
            load.Invoke(legacy,null);
            if(((int[])typeof(EggRaid).GetField("tierCounts",flags).GetValue(legacy))[0]!=3 || (int)balance.GetValue(legacy)!=17 || (float)typeof(EggRaid).GetProperty("RunSpeed",flags).GetValue(legacy)<6.59f)
                throw new Exception("Legacy save conversion failed");
            // A full older base with four hidden Jade pets and eight visible Sun pets.
            PlayerPrefs.SetString(key,"{\"pets\":12,\"counts\":[8,4,0],\"slots\":[0,0,0,0,0,0,0,0],\"balance\":24,\"settledAt\":"+DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()+"}");
            load.Invoke(legacy,null);
            var expand=typeof(EggRaid).GetMethod("BuyBase",flags);
            var capacity=typeof(EggRaid).GetProperty("DisplayCapacity",flags);
            expand.Invoke(legacy,null);
            if((int)capacity.GetValue(legacy)!=8 || (int)balance.GetValue(legacy)!=24)
                throw new Exception("Unaffordable expansion changed the base");
            balance.SetValue(legacy,25);
            expand.Invoke(legacy,null);
            load.Invoke(restored,null);
            var visuals=(Transform[])typeof(EggRaid).GetField("pets",flags).GetValue(restored);
            var tiers=(int[])typeof(EggRaid).GetField("displayTiers",flags).GetValue(restored);
            if((int)capacity.GetValue(restored)!=12 || (int)balance.GetValue(restored)!=0 ||
               Array.FindAll(visuals, pet=>pet!=null).Length!=12 || Array.FindAll(tiers,t=>t==1).Length!=4) throw new Exception("Expanded pet display did not restore");
            var purchase=typeof(EggRaid).GetMethod("Purchase",flags);
            var actionType=purchase.GetParameters()[0].ParameterType;
            void Choose(EggRaid game,string choice)=>purchase.Invoke(game,new[]{Enum.Parse(actionType,choice)});
            Choose(legacy,"MinusSun");
            load.Invoke(restored,null);
            if((int)typeof(EggRaid).GetProperty("Shown",flags).GetValue(restored)!=11) throw new Exception("Custom display did not persist");
            PlayerPrefs.SetString(key,"{\"pets\":16,\"counts\":[8,4,4],\"slots\":[0,0,0,0,0,0,0,0],\"balance\":25,\"settledAt\":"+DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()+"}");
            load.Invoke(legacy,null);
            var deckField=typeof(EggRaid).GetField("deck",flags);
            float DeckSize()=>((Transform)deckField.GetValue(legacy)).GetComponent<Renderer>().bounds.size.z;
            float small=DeckSize();
            Choose(legacy,"Rarest");
            int Count(int tier)=>(int)typeof(EggRaid).GetMethod("VisibleCount",flags).Invoke(legacy,new object[]{tier});
            if(Count(2)!=4 || Count(1)!=4 || Count(0)!=0) throw new Exception("Rarest selection incorrect");
            expand.Invoke(legacy,null);
            if(DeckSize()<=small || Count(0)!=0) throw new Exception("Physical expansion or selection retention failed");
            Choose(legacy,"PlusSun");
            if(Count(0)!=1) throw new Exception("Manual addition failed");
            Choose(legacy,"Auto");
            if(Count(0)!=8) throw new Exception("Automatic display was not restored");
            var travel=typeof(EggRaid).GetMethod("Travel",flags);
            var sea=typeof(EggRaid).GetField("atSea",flags);
            runner.position=new Vector3(-21,0,-10);
            travel.Invoke(raid,null);
            if((bool)sea.GetValue(raid)) throw new Exception("Ferry unlocked with three kinds");
            var coralNest=GameObject.Find("Coral nest").transform.position;
            var coralGuard=GameObject.Find("Coral guardian").transform;
            runner.position=coralNest;
            Tick(.02f);
            Expect("Carrying");
            var windupStart=coralGuard.position;
            Tick(.5f);
            Expect("Carrying");
            var coralBird=coralGuard.GetComponentInChildren<RoosterMotion>();
            coralBird.SendMessage("LateUpdate");
            var updateChargeGuide=typeof(EggRaid).GetMethod("UpdateChargeGuide",flags);
            updateChargeGuide.Invoke(raid,null);
            var lane=GameObject.Find("Coral charge direction");
            if(!lane || Vector3.Angle(lane.transform.forward,runner.position-windupStart)>5f)
                throw new Exception("Missing or misdirected charge warning");
            if(Vector3.Distance(windupStart,coralGuard.position)>.01f ||
                Vector3.Angle(coralBird.transform.forward,runner.position-windupStart)>5f ||
                coralBird.transform.Find("Feathers").localPosition.y>=0)
                throw new Exception("Coral did not plant, crouch and face the carrier during windup");
            for(int frame=0;frame<80 && phase.GetValue(raid).ToString()=="Carrying";frame++) Tick(.02f);
            Expect("Exploring");
            if(runner.position!=home) throw new Exception("Standing in the Coral charge did not respawn the carrier");
            updateChargeGuide.Invoke(raid,null);
            if(lane.activeInHierarchy) throw new Exception("Charge picture remained after capture");

            runner.position=coralNest;
            Tick(.02f);
            Expect("Carrying");
            windupStart=coralGuard.position;
            Vector3 aim=(runner.position-windupStart).normalized;
            Vector3 sideways=Vector3.Cross(aim,Vector3.up);
            for(int frame=0;frame<100;frame++)
            {
                // Use starting movement speed for a short sidestep during the warning.
                if(frame>=10 && frame<30) runner.position+=sideways*(5.4f*.02f);
                Tick(.02f);
                Expect("Carrying");
                Vector3 advance=coralGuard.position-windupStart;
                if(Mathf.Abs(Vector3.Dot(advance,sideways))>.04f)
                    throw new Exception("Coral steered into a dodge after locking its aim");
            }
            if(Vector3.Dot(coralGuard.position-windupStart,aim)<3f)
                throw new Exception("Coral did not charge past the dodging carrier");
            var recoverySpot=coralGuard.position;
            Tick(.1f);
            if(Vector3.Distance(coralGuard.position,recoverySpot)>.01f) throw new Exception("Coral did not recover after missing");
            runner.position=home; Tick(.02f); Expect("Hatching"); Tick(1.3f);
            Debug.Log("CORAL CHARGE PASSED: windup, capture, retry, sideways dodge, recovery and delivery");
            if(!(bool)sea.GetValue(raid) || !GameObject.Find("Tidal Islands") || GameObject.Find("Coral nest"))
                throw new Exception("Fourth hatch did not open Level 2 automatically");
            foreach(string oldProp in new[]{"Sun egg","Jade egg","Amethyst egg","Coral egg","Nest guard","Hatchery mill"})
                if(GameObject.Find(oldProp)) throw new Exception("Harbor prop active on islands: "+oldProp);
            var arrivalCamera=(Camera)typeof(EggRaid).GetField("view",flags).GetValue(raid);
            foreach(string landmark in new[]{"Sea glass","Hermit crab"})
            {
                var subject=GameObject.Find("Tidal Islands/"+landmark);
                if(!subject) throw new Exception("Missing arrival subject "+landmark);
                Vector3 projected=arrivalCamera.WorldToViewportPoint(subject.transform.position);
                if(projected.z<=0 || projected.x<=0 || projected.x>=1 || projected.y<=0 || projected.y>=1)
                    throw new Exception("Outside arrival view: "+landmark);
            }
            string firstArrival=PlayerPrefs.GetString(key);
            string oldHarborSave=firstArrival.Replace("\"tidal\":true","\"tidal\":false").Replace("\"visitedIslands\":true,","");
            PlayerPrefs.SetString(key,oldHarborSave);
            load.Invoke(restored,null);
            if(!(bool)sea.GetValue(restored)) throw new Exception("Completed harbor save did not advance");
            PlayerPrefs.SetString(key,firstArrival);
            var hunt=typeof(EggRaid).GetMethod("StepHunt",flags);
            var sites=new[]{new Vector3(-7,0,0),new Vector3(20,0,10),new Vector3(55,0,-10),new Vector3(61,0,15)};
            ExpectGuide("Treasure",sites[0]);
            var payouts=new[]{12,25,45,75};
            var owned=(int[])typeof(EggRaid).GetField("tierCounts",flags).GetValue(raid);
            var held=typeof(EggRaid).GetField("carried",flags);
            var finds=(Transform[])typeof(EggRaid).GetField("finds",flags).GetValue(raid);
            for(int delivery=0;delivery<2;delivery++)
            {
                for(int i=0;i<sites.Length;i++)
                {
                    int before=Balance();
                    runner.position=sites[i]; hunt.Invoke(raid,null);
                    if((int)held.GetValue(raid)!=i || owned[i+4]!=delivery)
                        throw new Exception("Incorrect pickup for site "+i);
                    ExpectGuide("Home",home);
                    if(delivery==0 && i==0) CheckCarry(finds[i],()=>hunt.Invoke(raid,null));
                    runner.position=home; hunt.Invoke(raid,null);
                    if(owned[i+4]!=1 || Balance()-before!=(delivery==0?0:payouts[i]))
                        throw new Exception("Incorrect treasure reward for site "+i);
                    if(i==0 && delivery==0)
                    {
                        runner.position=sites[0]; hunt.Invoke(raid,null);
                        if(finds[0].gameObject.activeSelf || (int)held.GetValue(raid)!=-1)
                            throw new Exception("Sea glass repeated before collection was complete");
                    }
                }
            }
            var landscape=typeof(EggRaid).GetField("islands",flags).GetValue(raid);
            ExpectGuide("Ferry",new Vector3(-25,0,-9));
            var landType=landscape.GetType();
            void Advance(float dt)=>landType.GetMethod("Tick").Invoke(landscape,new object[]{dt});
            var wildlife=(Transform[])landType.GetField("animals",flags).GetValue(landscape);
            var crab=wildlife[15]; var turtle=wildlife[17]; var otter=wildlife[19]; var puffin=wildlife[21];
            Vector3 previous=crab.position;
            float lowest=float.MaxValue,highest=float.MinValue,legMotion=0,stroke=0,flap=0;
            var leg=crab.Find("Walking leg"); var fin=turtle.Find("Front flipper"); var wing=puffin.Find("Flight wing");
            var gullWing=wildlife[0].Find("Gull wing");
            Quaternion gullRest=gullWing.localRotation;
            float gullFlap=0;
            var legRest=leg.localRotation; var finRest=fin.localRotation; var wingRest=wing.localRotation;
            for(int sample=0;sample<192;sample++)
            {
                Advance(.125f);
                gullFlap=Mathf.Max(gullFlap,Quaternion.Angle(gullRest,gullWing.localRotation));
                Vector3 stepAcross=crab.position-previous;
                if(Mathf.Abs(Vector3.Dot(crab.forward,stepAcross))>.012f) throw new Exception("Crab moving head-first");
                previous=crab.position;
                if(Mathf.Abs(turtle.position.x-20)>3 || Mathf.Abs(turtle.position.z-13.5f)>1.2f)
                    throw new Exception("Turtle left its tide pool");
                if(puffin.position.y<2) throw new Exception("Flying puffin below wreck flight path");
                lowest=Mathf.Min(lowest,otter.position.y); highest=Mathf.Max(highest,otter.position.y);
                legMotion=Mathf.Max(legMotion,Quaternion.Angle(legRest,leg.localRotation));
                stroke=Mathf.Max(stroke,Quaternion.Angle(finRest,fin.localRotation));
                flap=Mathf.Max(flap,Quaternion.Angle(wingRest,wing.localRotation));
            }
            if(gullFlap<15f) throw new Exception("Coastal gull wings did not flap");
            if(lowest> -1 || highest<.1f || legMotion<15 || stroke<30 || flap<45)
                throw new Exception("Incomplete wildlife animation cycle");
            Debug.Log("WILDLIFE MOTION PASSED: sideways gait, swimming strokes, diving cycle and wingbeats");
            bool Walk(float z)=>(bool)landType.GetMethod("Walkable").Invoke(landscape,new object[]{new Vector3(2.5f,0,z)});
            if(!Walk(10) || !Walk(-10)) throw new Exception("Low tide crossing blocked");
            ExpectCrossing("Tidal crossing sign",true);
            Advance(15);
            if(Walk(10) || !Walk(-10)) throw new Exception("High tide crossing incorrect");
            ExpectCrossing("Tidal crossing sign",false);
            ExpectCrossing("Permanent bridge sign",true);
            runner.position=sites[1]; hunt.Invoke(raid,null);
            if((int)held.GetValue(raid)!=-1) throw new Exception("Collected submerged pearl");
            runner.position=sites[2]; hunt.Invoke(raid,null); Advance(2); hunt.Invoke(raid,null);
            if((int)held.GetValue(raid)!=2) throw new Exception("Crab warning ended early");
            Advance(.8f); hunt.Invoke(raid,null);
            if((int)held.GetValue(raid)!=-1 || runner.position!=home) throw new Exception("Crab encounter failed");
            runner.position=sites[3]; hunt.Invoke(raid,null); Advance(2.8f); runner.position+=Vector3.right;
            hunt.Invoke(raid,null);
            if((int)held.GetValue(raid)!=3) throw new Exception("Gull dodge failed");
            runner.position=home; hunt.Invoke(raid,null);
            Choose(raid,"Rarest"); Choose(raid,"Page"); Choose(raid,"MinusCoral");
            load.Invoke(restored,null);
            int Visible(int id)=>(int)typeof(EggRaid).GetMethod("VisibleCount",flags).Invoke(restored,new object[]{id});
            if(!(bool)sea.GetValue(restored) || Visible(4)!=1 || Visible(5)!=1 || Visible(6)!=1 || Visible(7)!=0 ||
                (int)balance.GetValue(restored)!=Balance())
                throw new Exception("Island collection, display or wallet failed to restore");
            runner.position=new Vector3(-25,0,-9); travel.Invoke(raid,null);
            Choose(raid,"Route1");
            if((bool)sea.GetValue(raid) || !GameObject.Find("Coral nest")) throw new Exception("Return ferry failed");
            Debug.Log("TIDEPOOL SMOKE PASSED: ferry gate, four unlocks, four repeat payouts, island save, manual display, return ferry");
            var zoom=typeof(EggRaid).GetField("cameraDistance",flags);
            var pinch=typeof(EggRaid).GetMethod("ApplyPinch",flags);
            void CheckZoom(float oldSpan,float newSpan,float expected)
            {
                pinch.Invoke(raid,new object[]{oldSpan,newSpan});
                if(!Mathf.Approximately((float)zoom.GetValue(raid),expected)) throw new Exception("Pinch distance incorrect");
            }
            CheckZoom(100,100,24);
            CheckZoom(100,120,20);
            CheckZoom(100,500,16);
            CheckZoom(500,100,36);
            CheckZoom(100,200,18);
            typeof(EggRaid).GetMethod("FinishZoom",flags).Invoke(raid,null);
            var currentZoomSave=PlayerPrefs.GetString(key);
            void CheckLegacyZoom(int distance,int expected)
            {
                PlayerPrefs.SetString(key,"{\"zoom\":"+distance+"}");
                load.Invoke(legacy,null);
                if((float)zoom.GetValue(legacy)!=expected)
                    throw new Exception("Legacy camera distance "+distance+" did not restore as "+expected);
            }
            CheckLegacyZoom(15,24);
            CheckLegacyZoom(23,24);
            CheckLegacyZoom(26,26);
            PlayerPrefs.SetString(key,currentZoomSave);
            load.Invoke(restored,null);
            if((bool)sea.GetValue(restored)) throw new Exception("Returned harbor player was sent back to sea");
            if((float)zoom.GetValue(restored)!=18) throw new Exception("Current save lost explicitly chosen near zoom");
            runner.position=new Vector3(-21,0,-10);
            travel.Invoke(raid,null);
            var stepTrail=typeof(EggRaid).GetMethod("StepTrail",flags);
            var region=typeof(EggRaid).GetField("expeditionLevel",flags);
            var bank=typeof(EggRaid).GetField("deliveries",flags);
            var hasParcel=typeof(EggRaid).GetField("holdingParcel",flags);
            Choose(raid,"Route5");
            if((int)region.GetValue(raid)!=0) throw new Exception("Caldera opened early");
            for(int level=3;level<=5;level++)
            {
                Choose(raid,"Route"+level);
                if((int)region.GetValue(raid)!=level) throw new Exception("Ferry failed to reach level "+level);
                var trail=typeof(EggRaid).GetField("trail",flags).GetValue(raid);
                var map=trail.GetType();
                Vector3 Site(string method,int stage)=>(Vector3)map.GetMethod(method).Invoke(trail,new object[]{stage});
                void TrailTick(float dt)=>stepTrail.Invoke(raid,new object[]{dt});
                if(level==3)
                {
                    Vector3 Move(Vector3 from,Vector3 delta)=>(Vector3)map.GetMethod("Move").Invoke(trail,new object[]{from,delta});
                    void AdvanceTurtle(float dt,Vector3 pos)=>map.GetMethod("Tick").Invoke(trail,new object[]{dt,pos,0,false});
                    var bankEdge=new Vector3(5,0,0);
                    if(Move(bankEdge,Vector3.right*6).x>5) throw new Exception("Crossed open water before turtle arrived");
                    ExpectCrossing("Turtle crossing sign",false);
                    AdvanceTurtle(2.6f,bankEdge);
                    ExpectCrossing("Turtle crossing sign",true);
                    var onShell=Move(bankEdge,Vector3.right*2.5f);
                    AdvanceTurtle(7,onShell);
                    if(onShell.x<7 || Move(onShell,Vector3.right*4).x<10) throw new Exception("Turtle left before crossing finished");
                    AdvanceTurtle(7,Vector3.zero);
                    foreach(float z in new[]{8f,-5f})
                        if(Move(new Vector3(11,0,z),Vector3.left*7).x>5) throw new Exception("Alternative crossing blocked");
                }
                for(int stage=0;stage<3;stage++)
                {
                    string pickupIcon=level==3 && stage==0 ? "Feather" : level==3 && stage==1 ? "Shell" : "Egg";
                    ExpectGuide(pickupIcon,Site("Pickup",stage));
                    runner.position=Site("Pickup",stage);
                    TrailTick(.02f);
                    if(!(bool)hasParcel.GetValue(raid)) throw new Exception("Missing parcel "+level+"/"+stage);
                    ExpectGuide("Home",Site("Goal",stage));
                    if(level==3 && stage==1)
                    {
                        TrailTick(.1f);
                        ExpectCrossing("Crocodile ford sign",false);
                        ExpectCrossing("Dry root sign",true);
                        TrailTick(3.1f);
                        ExpectCrossing("Crocodile ford sign",true);
                    }
                    if(level>=4 && stage==0)
                    {
                        string sign=level==4?"Wind crossing sign":"Steam crossing sign";
                        TrailTick(2.65f);
                        ExpectCrossing(sign,false);
                        TrailTick(3.1f);
                        ExpectCrossing(sign,true);
                    }
                    if(level==5 && stage==2)
                    {
                        runner.position=new Vector3(44,0,0);
                        for(int frame=0;frame<350 && (bool)hasParcel.GetValue(raid);frame++) TrailTick(.02f);
                        if((bool)hasParcel.GetValue(raid) || runner.position!=Site("Goal",1) ||
                            ((int[])bank.GetValue(raid))[2]!=2) throw new Exception("Capture lost the caldera checkpoint");
                        ExpectGuide("Egg",Site("Pickup",stage));
                        runner.position=Site("Pickup",stage);
                        TrailTick(.02f);
                        if(!(bool)hasParcel.GetValue(raid)) throw new Exception("Retry pickup failed");
                    }
                    runner.position=Site("Goal",stage);
                    TrailTick(.02f);
                    load.Invoke(restored,null);
                    if((int)region.GetValue(restored)!=level || ((int[])bank.GetValue(restored))[level-3]!=stage+1)
                        throw new Exception("Delivery checkpoint failed to restore "+level+"/"+stage);
                }
                ExpectGuide("Ferry",Vector3.zero);
                runner.position=Vector3.zero;
                travel.Invoke(raid,null);
            }
            Choose(raid,"Route1");
            Debug.Log("EXPEDITIONS PASSED: locked ferry, three maps, nine deliveries, saved checkpoints, capture and retry");
            Debug.Log("PICTURE GUIDES PASSED: pickup, home, ferry, hazard warnings and safe crossings");
            foreach(var probe in new[]{legacy,restored})
                typeof(EggRaid).GetField("ready",flags).SetValue(probe,false);
            typeof(EggRaid).GetField("ready",flags).SetValue(raid,false);
            bool Flag(string name)=>(bool)typeof(EggRaid).GetField(name,flags).GetValue(raid);
            var audio=raid.GetComponent<AudioSource>();
            if(!audio || !Flag("soundOn") || !Flag("showMinimap")) throw new Exception("Incorrect initial settings");
            foreach(var cue in new[]{"Pickup","Success","Lost"})
                if(!Resources.Load<AudioClip>("Sounds/"+cue)) throw new Exception("Missing cue "+cue);
            string progress=PlayerPrefs.GetString(key);
            Choose(raid,"Settings");
            if(!Flag("settingsOpen") || Time.timeScale!=0) throw new Exception("Settings failed to pause game");
            Choose(raid,"Sound"); Choose(raid,"Minimap");
            if(!audio.mute || Flag("soundOn") || Flag("showMinimap") ||
                PlayerPrefs.GetInt(key+".Sound")!=0 || PlayerPrefs.GetInt(key+".Minimap")!=0)
                throw new Exception("Preferences failed to persist");
            Choose(raid,"Reset");
            if(!Flag("confirmingReset") || PlayerPrefs.GetString(key)!=progress) throw new Exception("Reset did not wait for consent");
            Choose(raid,"CancelReset");
            if(Flag("confirmingReset") || PlayerPrefs.GetString(key)!=progress) throw new Exception("Cancel deleted progress");
            Choose(raid,"Reset");
            var back=typeof(EggRaid).GetMethod("HandleBack",flags);
            back.Invoke(raid,null);
            if(Flag("confirmingReset") || !Flag("settingsOpen")) throw new Exception("Back failed to cancel reset");
            back.Invoke(raid,null);
            if(Flag("settingsOpen") || Time.timeScale!=1) throw new Exception("Back failed to close settings");
            Choose(raid,"Settings"); Choose(raid,"Reset"); Choose(raid,"ConfirmReset");
            if(PlayerPrefs.HasKey(key) || PlayerPrefs.GetInt(key+".Sound",1)!=0 || PlayerPrefs.GetInt(key+".Minimap",1)!=0)
                throw new Exception("Confirmed reset did not clear just gameplay progress");
            PlayerPrefs.DeleteKey(key+".Sound"); PlayerPrefs.DeleteKey(key+".Minimap");
            Debug.Log("SETTINGS PASSED: pause, sound, minimap, persistent preferences, confirmation, cancellation, Back and reset");
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            Debug.Log("RAID SMOKE PASSED: pickup, pursuit, capture, delivery, hatch, repeat");
            EditorApplication.Exit(0);
        }
        catch(Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }
}
