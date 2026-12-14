using System;
using System.Reflection;
using UnityEngine;

internal static class TidalHalfSpeed
{
    public static void Run(EggRaid raid)
    {
        const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
        var type=typeof(EggRaid);
        object Field(string name)=>type.GetField(name,fields).GetValue(raid);
        var runner=(Transform)Field("runner");
        var home=(Vector3)Field("home");
        var counts=(int[])Field("tierCounts");
        var carried=type.GetField("carried",fields);
        int Held()=>(int)carried.GetValue(raid);
        float speed=(float)type.GetProperty("RunSpeed",fields).GetValue(raid);
        if(!(bool)Field("atSea") || (int)Field("speedLevel")!=0 || Held()!=-1 ||
            Vector3.Distance(runner.position,home)>1.7f)
            throw new Exception("Tidal route test needs a fresh arrival with no speed upgrades");

        var islands=Field("islands");
        var map=islands.GetType();
        var tick=(Action<float>)map.GetMethod("Tick").CreateDelegate(typeof(Action<float>),islands);
        var dryBank=(Func<Vector3,Vector3>)map.GetMethod("DryBank").CreateDelegate(typeof(Func<Vector3,Vector3>),islands);
        var move=(Func<Vector3,Vector3,Vector3>)map.GetMethod("Move").CreateDelegate(typeof(Func<Vector3,Vector3,Vector3>),islands);
        var guide=(Func<Vector3,Vector3>)type.GetMethod("GuideBearingTarget",fields).CreateDelegate(typeof(Func<Vector3,Vector3>),raid);
        var hunt=(Action)type.GetMethod("StepHunt",fields).CreateDelegate(typeof(Action),raid);
        var region=(Transform)Field("archipelago");
        var warning=region.Find("Wildlife warning");
        var tidalSign=region.Find("Tidal crossing sign");
        var stop=tidalSign.Find("Wait hand").gameObject;
        var walk=tidalSign.Find("Walk footprints").gameObject;
        var sites=(Transform[])Field("finds");
        const float dt=.04f;
        var west=new Vector3(-12,0,0);
        if(move(west,Vector3.right*3).x>=-10.5f) throw new Exception("Straight walk bypassed the reef");
        west.z=-2.95f;
        if(move(west,Vector3.right*3).x< -9.1f) throw new Exception("Reef opening is blocked");
        for(int site=0;site<sites.Length;site++)
        {
            if(counts[4+site]!=0) throw new Exception("Treasure already delivered before its route");
            bool pickedUp=false,evaded=false;
            float missDistance=0;
            void Step(Vector3 delta)
            {
                var before=runner.position;
                bool warned=warning.gameObject.activeSelf;
                Vector3 aim=warning.position;
                tick(dt);
                // Match Update: half of base speed, then tide recovery, island collision and pickup.
                Vector3 dry=dryBank(before);
                if((dry-before).sqrMagnitude>.0001f)
                    throw new Exception("Courier stranded by tide at "+before);
                runner.position=move(dry,Vector3.ClampMagnitude(delta,speed*.5f*dt));
                hunt();
                if(Held()==site) pickedUp=true;
                if(pickedUp && Held()<0 && counts[4+site]==0)
                    throw new Exception("Lost treasure "+site+" returning from "+before);
                if(warned && !warning.gameObject.activeSelf && Held()==site)
                {
                    Vector3 separation=runner.position-aim;
                    separation.y=0;
                    missDistance=separation.magnitude;
                    evaded=true;
                }
            }
            void Go(float x,float z,bool stopOnPickup=false)
            {
                for(int frame=0;frame<1400;frame++)
                {
                    Vector3 delta=new Vector3(x-runner.position.x,0,z-runner.position.z);
                    if(delta.sqrMagnitude<.0001f || stopOnPickup && pickedUp) return;
                    if(site==0)
                    {
                        delta=guide(new Vector3(x,0,z))-runner.position;
                        delta.y=0;
                    }
                    Step(delta);
                }
                throw new Exception($"Tidal route {site+1} stalled at {runner.position}, aiming for ({x},{z})");
            }
            if(site==1)
            {
                Go(home.x,10);
                Go(-2,10);
                bool sawWait=false;
                for(int frame=0;frame<650;frame++)
                {
                    if(stop.activeInHierarchy) sawWait=true;
                    if(sawWait && walk.activeInHierarchy) break;
                    Step(Vector3.zero);
                }
                if(!sawWait || !walk.activeInHierarchy) throw new Exception("Missing tidal crossing opening");
            }
            if(site>=2) Go(home.x,-10);
            if(site==3)
            {
                Go(45,-10);
                Go(45,15);
            }
            var target=sites[site].position;
            Go(target.x,target.z,true);
            if(!pickedUp) throw new Exception("Did not pick up treasure "+site);
            if(site>=2)
            {
                if(!warning.gameObject.activeInHierarchy) throw new Exception("Missing wildlife attack on pickup");
                // Allow time to notice the marker before steering back toward the bridge.
                for(int frame=0;frame<25;frame++) Step(Vector3.zero);
            }
            if(site==1)
            {
                Go(12,10);
                Go(12,-10);
            }
            if(site==3)
            {
                Go(45,15);
                Go(45,-10);
            }
            if(site>0) Go(home.x,-10);
            Go(home.x,home.z);
            if(Held()!=-1 || counts[site+4]!=1 || site>=2 && (!evaded || missDistance<=.85f))
                throw new Exception("Half-speed delivery or wildlife dodge failed on treasure "+site);
            hunt();
            var pairs=(Transform[])Field("dockPairs");
            if(!pairs[site].gameObject.activeInHierarchy || pairs[site].childCount<2)
                throw new Exception("Missing discovery pair at the dock for treasure "+site);
            Debug.Log($"TIDAL HALF-SPEED: delivered treasure {site+1}" +
                (evaded?$", cleared wildlife landing point by {missDistance:F2} units":""));
        }
    }
}
