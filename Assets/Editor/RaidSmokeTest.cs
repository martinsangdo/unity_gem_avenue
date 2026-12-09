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
            var home=runner.position;
            var nest=GameObject.Find("Nest").transform.position;
            runner.position=nest - Vector3.right*1.9f;
            Tick(.02f);
            Expect("Carrying");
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
                for(int frame=0;frame<500 && phase.GetValue(raid).ToString()=="Carrying";frame++)
                {
                    runner.position=Vector3.MoveTowards(runner.position,home,5.4f*.02f);
                    Tick(.02f);
                }
                Expect("Hatching");
                if(!(bool)typeof(EggRaid).GetField("escapedGuard",flags).GetValue(raid))
                    throw new Exception("Guard failed to break pursuit");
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
            runner.position=GameObject.Find("Coral nest").transform.position;
            Tick(.02f); runner.position=home; Tick(.02f); Tick(1.3f);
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
            var payouts=new[]{12,25,45,75};
            var owned=(int[])typeof(EggRaid).GetField("tierCounts",flags).GetValue(raid);
            for(int i=0;i<sites.Length;i++)
            {
                for(int delivery=0;delivery<2;delivery++)
                {
                    int before=Balance();
                    runner.position=sites[i]; hunt.Invoke(raid,null);
                    if(owned[i+4]!=delivery) throw new Exception("Unlocked before delivery");
                    runner.position=home; hunt.Invoke(raid,null);
                    if(owned[i+4]!=1 || Balance()-before!=(delivery==0?0:payouts[i]))
                        throw new Exception("Incorrect treasure reward for site "+i);
                }
            }
            var landscape=typeof(EggRaid).GetField("islands",flags).GetValue(raid);
            var landType=landscape.GetType();
            void Advance(float dt)=>landType.GetMethod("Tick").Invoke(landscape,new object[]{dt});
            var wildlife=(Transform[])landType.GetField("animals",flags).GetValue(landscape);
            var crab=wildlife[15]; var turtle=wildlife[17]; var otter=wildlife[19]; var puffin=wildlife[21];
            Vector3 previous=crab.position;
            float lowest=float.MaxValue,highest=float.MinValue,legMotion=0,stroke=0,flap=0;
            var leg=crab.Find("Walking leg"); var fin=turtle.Find("Front flipper"); var wing=puffin.Find("Flight wing");
            var legRest=leg.localRotation; var finRest=fin.localRotation; var wingRest=wing.localRotation;
            for(int sample=0;sample<192;sample++)
            {
                Advance(.125f);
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
            if(lowest> -1 || highest<.1f || legMotion<15 || stroke<30 || flap<45)
                throw new Exception("Incomplete wildlife animation cycle");
            Debug.Log("WILDLIFE MOTION PASSED: sideways gait, swimming strokes, diving cycle and wingbeats");
            bool Walk(float z)=>(bool)landType.GetMethod("Walkable").Invoke(landscape,new object[]{new Vector3(2.5f,0,z)});
            if(!Walk(10) || !Walk(-10)) throw new Exception("Low tide crossing blocked");
            Advance(15);
            if(Walk(10) || !Walk(-10)) throw new Exception("High tide crossing incorrect");
            runner.position=sites[1]; hunt.Invoke(raid,null);
            var held=typeof(EggRaid).GetField("carried",flags);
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
            if((bool)sea.GetValue(raid) || !GameObject.Find("Coral nest")) throw new Exception("Return ferry failed");
            Debug.Log("TIDEPOOL SMOKE PASSED: ferry gate, four unlocks, four repeat payouts, island save, manual display, return ferry");
            var zoom=typeof(EggRaid).GetField("cameraDistance",flags);
            var pinch=typeof(EggRaid).GetMethod("ApplyPinch",flags);
            void CheckZoom(float oldSpan,float newSpan,float expected)
            {
                pinch.Invoke(raid,new object[]{oldSpan,newSpan});
                if(!Mathf.Approximately((float)zoom.GetValue(raid),expected)) throw new Exception("Pinch distance incorrect");
            }
            CheckZoom(100,100,15);
            CheckZoom(100,150,10);
            CheckZoom(100,500,7);
            CheckZoom(500,100,26);
            CheckZoom(100,200,13);
            typeof(EggRaid).GetMethod("FinishZoom",flags).Invoke(raid,null);
            load.Invoke(restored,null);
            if((bool)sea.GetValue(restored)) throw new Exception("Returned harbor player was sent back to sea");
            if((float)zoom.GetValue(restored)!=13) throw new Exception("Camera distance did not restore");
            foreach(var probe in new[]{legacy,restored})
                typeof(EggRaid).GetField("ready",flags).SetValue(probe,false);
            typeof(EggRaid).GetField("ready",flags).SetValue(raid,false);
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            Debug.Log("RAID SMOKE PASSED: pickup, pursuit, capture, delivery, hatch, repeat");
            EditorApplication.Exit(0);
        }
        catch(Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }
}
