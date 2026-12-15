using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RaidSmokeTest
{
    const string Key="Sunegg.RunSmokeTest";
    const string HalfSpeedKey="Sunegg.RunHalfSpeedTest";

    public static void RunHalfSpeed()
    {
        SessionState.SetBool(HalfSpeedKey,true);
        Run();
    }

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
            if(SessionState.GetBool(HalfSpeedKey,false))
            {
                SessionState.SetBool(HalfSpeedKey,false);
                try
                {
                    HarborHalfSpeed.Run(raid);
                    TidalHalfSpeed.Run(raid);
                }
                finally
                {
                    if(Application.isBatchMode)
                    {
                        const BindingFlags flagsForCleanup=BindingFlags.Instance|BindingFlags.NonPublic;
                        typeof(EggRaid).GetField("ready",flagsForCleanup).SetValue(raid,false);
                        PlayerPrefs.DeleteKey((string)typeof(EggRaid).GetField("saveKey",flagsForCleanup).GetValue(raid));
                        PlayerPrefs.Save();
                    }
                }
                Debug.Log("HALF-SPEED PASSED: all four harbor eggs and all four island treasures");
                EditorApplication.Exit(0);
                return;
            }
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
            if(!Resources.Load<Texture2D>("PocketStickers")) throw new Exception("Missing picture guide atlas");
            var maps=Resources.Load<Texture2D>("DestinationMaps");
            if(!maps || maps.format==TextureFormat.Alpha8 || maps.width%8!=0)
                throw new Exception("Destination popup requires a color atlas with eight equal map cells");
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
            if((int)typeof(EggRaid).GetField("coins",flags).GetValue(raid)!=0) throw new Exception("Capture awarded coins");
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
            const int reward=5;
            if(Balance()!=reward) throw new Exception("No coins at hatch");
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
            var harborTurn=typeof(EggRaid).GetMethod("GuideBearingTarget",flags);
            var harborStep=typeof(EggRaid).GetMethod("MoveHarbor",BindingFlags.NonPublic|BindingFlags.Static);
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
                if(Mathf.Abs(moved-(name=="Jade"?.35f:.265f))>.01f) throw new Exception("Wrong guard speed: "+name);
                // A half-second steering pause followed by a sustained escape at starting speed.
                Tick(.5f);
                bool chasedBeyondTwelve=false;
                for(int frame=0;frame<500 && phase.GetValue(raid).ToString()=="Carrying";frame++)
                {
                    Vector3 turn=(Vector3)harborTurn.Invoke(raid,new object[]{home});
                    runner.position=(Vector3)harborStep.Invoke(null,new object[]{runner.position,Vector3.ClampMagnitude(turn-runner.position,5.4f*.02f)});
                    Vector3 beforeStep=sentinel.position;
                    Tick(.02f);
                    if(Vector3.Distance(runner.position,site.position)>12.5f && Vector3.Distance(runner.position,home)>2)
                    {
                        if(Vector3.Distance(sentinel.position,beforeStep)<.015f)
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
            if(Balance()!=3*reward) throw new Exception("Unexpected balance after three more hatches");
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
            void Choose(EggRaid game,string choice)
            {
                purchase.Invoke(game,new[]{Enum.Parse(actionType,choice)});
                if(!(bool)typeof(EggRaid).GetField("adShowing",flags).GetValue(game)) return;
                if(choice!="Route5" && choice!="Route7") throw new Exception("Unexpected ad at "+choice);
                typeof(EggRaid).GetMethod("FinishAd",flags).Invoke(game,new object[]{false});
            }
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
                    if(owned[i+4]!=1 || Balance()-before!=(delivery==0?reward:payouts[i]))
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
            var pursuitField=typeof(EggRaid).GetField("pursuer",flags);
            Transform ActivePursuer()
            {
                var encounter=pursuitField.GetValue(raid);
                if(encounter==null) return null;
                var actor=(Transform)encounter.GetType().GetProperty("Actor").GetValue(encounter);
                return actor && actor.gameObject.activeInHierarchy ? actor : null;
            }
            void ExpectGroveLanterns(int deliveries)
            {
                var grove=(Transform)typeof(EggRaid).GetField("trailRoot",flags).GetValue(raid);
                if(!grove || !grove.gameObject.activeInHierarchy) throw new Exception("Missing active mangrove map");
                var objects=grove.GetComponentsInChildren<Transform>(true);
                string[] names={"Feather lantern lit","Shell lantern lit","Hatchling lantern lit"};
                for(int i=0;i<names.Length;i++)
                {
                    var lamp=Array.Find(objects,t=>t.name==names[i]);
                    if(!lamp || lamp.gameObject.activeInHierarchy!=(i<deliveries))
                        throw new Exception($"Wrong lamp '{names[i]}' after {deliveries} deliveries");
                }
            }
            Transform previousAnimal=null;
            Choose(raid,"Route5");
            if((int)region.GetValue(raid)!=0) throw new Exception("Caldera opened early");
            for(int level=3;level<=5;level++)
            {
                Choose(raid,"Route"+level);
                if(previousAnimal && previousAnimal.gameObject.activeInHierarchy || ActivePursuer())
                    throw new Exception("A chase remained active after arrival in region "+level);
                if((int)region.GetValue(raid)!=level) throw new Exception("Ferry failed to reach level "+level);
                var trail=typeof(EggRaid).GetField("trail",flags).GetValue(raid);
                var map=trail.GetType();
                Vector3 Site(string method,int stage)=>(Vector3)map.GetMethod(method).Invoke(trail,new object[]{stage});
                void TrailTick(float dt)=>stepTrail.Invoke(raid,new object[]{dt});
                var move=map.GetMethod("Move");
                var bearing=typeof(EggRaid).GetMethod("GuideBearingTarget",flags);
                bool sawFordWarning=false, sawFordOpen=false;
                Vector3 TrailMove(Vector3 from,Vector3 delta)=>(Vector3)move.Invoke(trail,new object[]{from,delta});
                if(level>=4)
                {
                    // Check the actual HUD bearing against the movement surface independently of hazard timing.
                    Vector3 arrival=runner.position;
                    float FollowGuide(Vector3 target)
                    {
                        float distance=0;
                        for(int frame=0;frame<3000;frame++)
                        {
                            Vector3 before=runner.position;
                            if(Vector3.Distance(before,target)<=1.25f) return distance;
                            Vector3 aim=(Vector3)bearing.Invoke(raid,new object[]{target})-before;
                            aim.y=0;
                            runner.position=TrailMove(before,Vector3.ClampMagnitude(aim,.108f));
                            distance+=Vector3.Distance(before,runner.position);
                            if((runner.position-before).sqrMagnitude<.0000001f) break;
                        }
                        throw new Exception($"Level {level} guide stalled at {runner.position} toward {target}");
                    }
                    for(int trip=0;trip<3;trip++)
                    {
                        float outbound=FollowGuide(Site("Pickup",trip));
                        float delivery=FollowGuide(Site("Goal",trip));
                        Debug.Log($"Level {level} trip {trip+1}: guided approach {outbound:F1} units, delivery {delivery:F1} units");
                    }
                    FollowGuide(arrival);
                    runner.position=arrival;
                }
                void WalkMangrove(Vector3 target,Func<bool> arrived,bool forceCapture=false,float stick=1f,int returnStage=0)
                {
                    const float dt=.04f;
                    int waited=0, cleared=0;
                    float nearest=float.PositiveInfinity;
                    bool sheltered=false;
                    float sampleRemaining=0;
                    var shelterTest=map.GetMethod("IsChaseSheltered");
                    for(int frame=0;frame<1800 && !arrived();frame++)
                    {
                        Vector3 p=runner.position;
                        Vector3 next=(Vector3)bearing.Invoke(raid,new object[]{target});
                        if(forceCapture && p.x<=32.2f && p.x>=27 && Mathf.Abs(p.z-4)<2)
                            next=new Vector3(29.5f,0,4);
                        bool wait=false;
                        foreach(var gate in new[]{(15f,20f,-3f,"Turtle crossing sign"),(27f,32f,4f,"Crocodile ford sign")})
                        {
                            bool entering=next.x>p.x && p.x<=gate.Item1 && p.x>=gate.Item1-.6f ||
                                          next.x<p.x && p.x>=gate.Item2 && p.x<=gate.Item2+.6f;
                            if(entering && Mathf.Abs(p.z-gate.Item3)<1.5f && !(forceCapture && gate.Item1==27f))
                            {
                                string sign=gate.Item1==15f && next.x<p.x ? "Return turtle crossing" : gate.Item4;
                                bool stop=GameObject.Find(sign).transform.Find("Wait hand").gameObject.activeInHierarchy;
                                ExpectCrossing(sign,!stop);
                                if(gate.Item1==27f && (bool)hasParcel.GetValue(raid))
                                {
                                    sawFordWarning|=stop;
                                    sawFordOpen|=!stop;
                                }
                                if(returnStage>0 && next.x<p.x)
                                {
                                    int bit=gate.Item1==15f?1:2;
                                    // Stay on the bank through a red hand, then take the next opening.
                                    if(stop) waited|=bit;
                                    wait|=(waited&bit)==0;
                                }
                                wait|=stop;
                            }
                        }
                        runner.position=TrailMove(p,wait ? Vector3.zero : Vector3.ClampMagnitude(next-p,5.4f*stick*dt));
                        TrailTick(dt);
                        if(returnStage>0 && !arrived())
                        {
                            var bird=ActivePursuer();
                            if(!(bool)hasParcel.GetValue(raid))
                                throw new Exception($"Lost parcel on half-stick mangrove return {returnStage+1} near {p}");
                            bool safe=(bool)shelterTest.Invoke(trail,new object[]{runner.position,returnStage});
                            if(sheltered && !safe)
                            {
                                cleared|=runner.position.x<15?1:2;
                                sampleRemaining=2f;
                            }
                            sheltered=safe;
                            if(sampleRemaining>0 && bird)
                            {
                                Vector3 offset=bird.position-runner.position;
                                offset.y=0;
                                nearest=Mathf.Min(nearest,offset.magnitude);
                                sampleRemaining-=dt;
                            }
                        }
                    }
                    if(returnStage>0)
                    {
                        int expected=returnStage==1?1:3;
                        if(waited!=expected || cleared!=expected || nearest<1.5f)
                            throw new Exception($"Half-stick return {returnStage+1}: waits {waited}, exits {cleared}, clearance {nearest:F2}");
                        Debug.Log($"MANGROVE HALF-STICK return {returnStage+1}: waited and exited crossings {cleared}, minimum post-shelter gap {nearest:F2}");
                    }
                    if(!arrived()) throw new Exception("Mangrove guide stalled at "+runner.position+" on the way to "+target);
                }
                if(level==3)
                {
                    ExpectGroveLanterns(0);
                    var groveRoot=(Transform)typeof(EggRaid).GetField("trailRoot",flags).GetValue(raid);
                    var water=groveRoot.Find("Mangrove creek water").GetComponent<Renderer>().sharedMaterial;
                    var land=groveRoot.Find("Mangrove banks and dry root crossing").GetComponent<Renderer>().sharedMaterial;
                    if(water==land || !water.IsKeywordEnabled("MANGROVE_WATER") ||
                        !land.IsKeywordEnabled("BIOME_GROUND") || land.IsKeywordEnabled("MANGROVE_WATER") ||
                        water.renderQueue>=land.renderQueue)
                        throw new Exception("Mangrove water and dry land must draw with separate shader variants");
                    var terrain=map.Assembly.GetType("MangroveTerrain");
                    var height=terrain.GetMethod("Height");
                    // These points lie inside separate rolling banks, between their flat exhibit beds.
                    foreach(var ground in new[]{new Vector3(1.75f,0,6.25f),new Vector3(11.35f,0,-3.7f),new Vector3(23.6f,0,3.2f)})
                    {
                        Vector3 where=TrailMove(ground-Vector3.right*.2f,Vector3.right*.2f);
                        float surface=(float)height.Invoke(null,new object[]{ground.x,ground.z});
                        if(surface<.1f || Mathf.Abs(where.y-surface)>.035f ||
                            Mathf.Abs(where.x-ground.x)>.01f || Mathf.Abs(where.z-ground.z)>.01f)
                            throw new Exception($"Courier at {where} failed to follow mangrove bank at {ground}, height {surface}");
                    }
                    if(Mathf.Abs(TrailMove(Vector3.zero,Vector3.zero).y-runner.position.y)>.12f)
                        throw new Exception("Mangrove arrival dock and walking surface disagree");
                    foreach(var creek in new[]{(4f,8f),(15f,20f),(27f,32f)})
                    {
                        foreach(float z in new[]{-7f,7f})
                        {
                            Vector3 near=new Vector3(creek.Item1-1.5f,0,z);
                            Vector3 far=TrailMove(near,Vector3.right*(creek.Item2+1.5f-near.x));
                            if(far.x>=(creek.Item1+creek.Item2)*.5f)
                                throw new Exception("Crossed a creek away from its landing at "+far);
                        }
                    }
                    foreach(var edge in new[]{(4f,8f),(15f,20f),(27f,32f)})
                    {
                        foreach(int sign in new[]{-1,1})
                        {
                            var p=new Vector3(sign>0?edge.Item1:edge.Item2,0,0);
                            for(int i=0;i<50;i++) p=TrailMove(p,sign*Vector3.right*.2f);
                            if(sign>0?p.x>edge.Item1+.05f:p.x<edge.Item2-.05f)
                                throw new Exception("Walked into open mangrove water at "+p);
                        }
                    }
                    if(TrailMove(new Vector3(9,0,0),Vector3.right*2).x>=10 ||
                       TrailMove(new Vector3(9,0,-1.3f),Vector3.right*2).x<10.9f)
                        throw new Exception("Mangrove root wall or its hidden gap is invalid");
                    ExpectCrossing("Dry root sign",true);
                    var rider=new Vector3(15,0,-3);
                    for(int frame=0;frame<800 && rider.x<18.8f;frame++)
                    {
                        map.GetMethod("Tick").Invoke(trail,new object[]{.04f,rider,0,false});
                        bool board=GameObject.Find("Turtle crossing sign").transform.Find("Walk footprints").gameObject.activeInHierarchy;
                        rider=TrailMove(rider,rider.x<15.9f && board ? Vector3.right*.108f : Vector3.zero);
                    }
                    if(rider.x<18.8f) throw new Exception("Turtle did not carry a stationary rider to the east bank");
                    TrailMove(rider,Vector3.right);

                }
                for(int stage=0;stage<3;stage++)
                {
                    int expectedBalance=Balance()+reward;
                    string pickupIcon=level==3 && stage==0 ? "Feather" : level==3 && stage==1 ? "Shell" : "Egg";
                    ExpectGuide(pickupIcon,Site("Pickup",stage));
                    if(level==3)
                        WalkMangrove(Site("Pickup",stage),()=>(bool)hasParcel.GetValue(raid));
                    else
                    {
                        runner.position=Site("Pickup",stage);
                        TrailTick(.02f);
                    }
                    if(!(bool)hasParcel.GetValue(raid)) throw new Exception("Missing parcel "+level+"/"+stage);
                    if(ActivePursuer()) throw new Exception("Pursuit began at the nest before the open return stretch");
                    ExpectGuide("Home",Site("Goal",stage));
                    if(level==3 && stage==2)
                    {
                        WalkMangrove(Site("Goal",stage),()=>!(bool)hasParcel.GetValue(raid),true);
                        if(runner.position!=Site("Goal",1) || ((int[])bank.GetValue(raid))[0]!=2)
                            throw new Exception("Mangrove ford capture failed to keep the previous delivery");
                        ExpectGroveLanterns(2);
                        ExpectGuide("Egg",Site("Pickup",stage));
                        WalkMangrove(Site("Pickup",stage),()=>(bool)hasParcel.GetValue(raid));
                    }
                    if(level==5 && stage==0)
                    {
                        string sign=level==4?"Wind crossing sign":"Steam crossing sign";
                        // Advance only the crossing clock for these phase-specific sign checks.
                        map.GetMethod("Tick").Invoke(trail,new object[]{2.65f,runner.position,stage,true});
                        ExpectCrossing(sign,false);
                        map.GetMethod("Tick").Invoke(trail,new object[]{3.1f,runner.position,stage,true});
                        ExpectCrossing(sign,true);
                    }
                    if(stage==2 && level<=4)
                    {
                        runner.position=level==3 ? new Vector3(24,0,1) : new Vector3(-4,6,40);
                        TrailTick(.04f);
                        previousAnimal=ActivePursuer();
                        if(!previousAnimal) throw new Exception("Missing final return pursuit");
                        for(int i=0;i<1200 && (bool)hasParcel.GetValue(raid);i++) TrailTick(.04f);
                        if((bool)hasParcel.GetValue(raid) || runner.position!=Site("Goal",1) || ActivePursuer())
                            throw new Exception("Open-bank pursuit failed to return courier to checkpoint");
                        runner.position=Site("Pickup",stage);
                        TrailTick(.04f);
                    }
                    if(level==5 && stage==2)
                    {
                        runner.position=GameObject.Find("Steam crossing sign").transform.position;
                        runner.position+=new Vector3(0,-1.2f,2.2f);
                        for(int frame=0;frame<350 && (bool)hasParcel.GetValue(raid);frame++) TrailTick(.02f);
                        if((bool)hasParcel.GetValue(raid) || runner.position!=Site("Goal",1) ||
                            ((int[])bank.GetValue(raid))[2]!=2) throw new Exception("Capture lost the caldera checkpoint");
                        ExpectGuide("Egg",Site("Pickup",stage));
                        runner.position=Site("Pickup",stage);
                        TrailTick(.02f);
                        if(!(bool)hasParcel.GetValue(raid)) throw new Exception("Retry pickup failed");
                    }
                    if(level==3)
                    {
                        Vector3 perch=GameObject.Find("Kingfisher").transform.position;
                        if(stage==0 && GameObject.Find("River otter") || GameObject.Find("River turtle hatchling"))
                            throw new Exception("Mangrove wildlife appeared early");
                        // Follow the return route at half stick, waiting through each timed crossing.
                        WalkMangrove(Site("Goal",stage),()=>((int[])bank.GetValue(raid))[0]==stage+1,stick:.5f,returnStage:stage);
                        ExpectGroveLanterns(stage+1);
                        string animal=new[]{"Kingfisher","River otter","River turtle hatchling"}[stage];
                        if(!GameObject.Find(animal)) throw new Exception("Missing rescued mangrove animal "+animal);
                        if(stage==0 && (GameObject.Find("Kingfisher").transform.position-perch).sqrMagnitude<1)
                            throw new Exception("Kingfisher did not fly home with feather");
                    }
                    else if(stage>0)
                    {
                        void MoveDelta(Vector3 delta)=>runner.position=TrailMove(runner.position,delta);
                        bool Carrying()=>(bool)hasParcel.GetValue(raid);
                        if(level==4)
                            ExpeditionHalfSpeedCliffs.Walk(stage,()=>runner.position,MoveDelta,TrailTick,Carrying,Site("Goal",stage));
                        else
                            ExpeditionHalfSpeedCaldera.Walk(stage,()=>runner.position,MoveDelta,TrailTick,Carrying,Site("Goal",stage),
                                target=>(Vector3)bearing.Invoke(raid,new object[]{target}));
                    }
                    else
                    {
                        runner.position=Site("Goal",stage);
                        TrailTick(.02f);
                    }
                    if(ActivePursuer()) throw new Exception("Chase continued after delivery "+level+"/"+stage);
                    load.Invoke(restored,null);
                    if(Balance()!=expectedBalance || (int)balance.GetValue(restored)!=expectedBalance)
                        throw new Exception("Delivery wallet mismatch "+level+"/"+stage);
                    if((int)region.GetValue(restored)!=level || ((int[])bank.GetValue(restored))[level-3]!=stage+1)
                        throw new Exception("Delivery checkpoint failed to restore "+level+"/"+stage);
                }
                if(level==3)
                {
                    if(!sawFordWarning || !sawFordOpen) throw new Exception("Retry did not exercise both ford signals");
                    if(!(bool)typeof(EggRaid).GetProperty("OfferCliffs",flags).GetValue(raid))
                        throw new Exception("The three lit lanterns did not offer the child a choice");
                    Choose(raid,"Stay");
                    if((int)region.GetValue(raid)!=3 || (bool)typeof(EggRaid).GetProperty("OfferCliffs",flags).GetValue(raid))
                        throw new Exception("Staying at the lantern dock changed destination");
                    Debug.Log("MANGROVE WALK PASSED: guided crossings, three rescues, ford capture and retry");
                }
                ExpectGuide("Ferry",Vector3.zero);
                runner.position=Vector3.zero;
                travel.Invoke(raid,null);
            }
            var applyRegion=typeof(EggRaid).GetMethod("ApplyRegion",flags);
            for(int level=6;level<=8;level++)
            {
                Choose(raid,"Route"+level);
                var discovery=typeof(EggRaid).GetField("trail",flags).GetValue(raid);
                var type=discovery.GetType();
                var owns=typeof(EggRaid).GetMethod("OwnsOutfit",flags);
                for(int stage=0;stage<3;stage++)
                {
                    int expectedBalance=Balance()+reward;
                    if(level==6 && stage==1)
                    {
                        runner.position=new Vector3(8,0,10.9f);
                        stepTrail.Invoke(raid,new object[]{.04f});
                    }
                    runner.position=(Vector3)type.GetMethod("Pickup").Invoke(discovery,new object[]{stage});
                    stepTrail.Invoke(raid,new object[]{.04f});
                    if(!(bool)hasParcel.GetValue(raid)) throw new Exception("Missing discovery cargo "+level+"/"+stage);
                    if(level==8) Choose(raid,new[]{"Drum","Flute","Chime"}[stage]);
                    runner.position=Vector3.zero;
                    stepTrail.Invoke(raid,new object[]{.04f});
                    load.Invoke(restored,null);
                    if(Balance()!=expectedBalance || (int)balance.GetValue(restored)!=expectedBalance)
                        throw new Exception("Delivery wallet mismatch "+level+"/"+stage);
                    if(((int[])bank.GetValue(restored))[level-3]!=stage+1 ||
                        (bool)owns.Invoke(restored,new object[]{level-5})!=(stage==2))
                        throw new Exception("Saved delivery or outfit incorrect "+level+"/"+stage);
                    if(level==6 && stage==1 && (int)typeof(EggRaid).GetField("beaverParts",flags).GetValue(restored)!=5)
                        throw new Exception("Ferry lost the lifebuoy-first landing choice");
                    if(stage>=1)
                    {
                        load.Invoke(raid,null);
                        applyRegion.Invoke(raid,null);
                        discovery=typeof(EggRaid).GetField("trail",flags).GetValue(raid);
                        if((int)region.GetValue(raid)!=level || runner.position!=Vector3.zero ||
                            (bool)hasParcel.GetValue(raid) || (bool)owns.Invoke(raid,new object[]{level-5})!=(stage==2))
                            throw new Exception("Incorrect resumed region or outfit at "+level+"/"+stage);
                    }
                }
                travel.Invoke(raid,null);
            }
            Choose(raid,"Route3");
            ExpectGroveLanterns(3);
            if(!runner.gameObject.activeInHierarchy || runner.position.sqrMagnitude>.15f*.15f)
                throw new Exception("Returning to the completed mangrove misplaced the courier at the dock");
            // Reload a pre-sculpted Level 3 save using only the progression fields that existed then.
            string completedSave=PlayerPrefs.GetString(key);
            PlayerPrefs.SetString(key,"{\"pets\":8,\"counts\":[1,1,1,1,1,1,1,1],\"visitedIslands\":true,\"expeditionLevel\":3,\"deliveries\":[2,0,0]}");
            load.Invoke(raid,null);
            applyRegion.Invoke(raid,null);
            ExpectGroveLanterns(2);
            if((int)region.GetValue(raid)!=3 || ((int[])bank.GetValue(raid))[0]!=2 ||
                runner.position!=Vector3.zero || (bool)hasParcel.GetValue(raid) || ActivePursuer())
                throw new Exception("Older mangrove save did not resume the third delivery at the dock");
            PlayerPrefs.SetString(key,completedSave);
            load.Invoke(raid,null);
            applyRegion.Invoke(raid,null);
            travel.Invoke(raid,null);
            Choose(raid,"Route1");
            if(ActivePursuer() || previousAnimal && previousAnimal.gameObject.activeInHierarchy)
                throw new Exception("A pursuer travelled back to the harbor");
            runner.position=home;
            for(int outfit=1;outfit<=3;outfit++)
            {
                Choose(raid,"Outfit");
                load.Invoke(restored,null);
                if((int)typeof(EggRaid).GetField("equippedOutfit",flags).GetValue(restored)!=outfit)
                    throw new Exception("Harbor wardrobe did not save outfit "+outfit);
            }
            Debug.Log("EXPEDITION CHASES PASSED: quiet pickups, final return pursuit, capture and retry");
            Debug.Log("EXPEDITIONS PASSED: locked ferry, six maps, eighteen deliveries, saved checkpoints, capture and retry");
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
