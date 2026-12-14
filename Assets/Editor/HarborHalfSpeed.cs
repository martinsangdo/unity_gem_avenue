using System;
using System.Reflection;
using UnityEngine;

internal static class HarborHalfSpeed
{
    internal static void Run(EggRaid raid)
    {
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
        const float dt=.02f;
        var type=typeof(EggRaid);
        object Read(string name)=>type.GetField(name,flags).GetValue(raid);
        var step=type.GetMethod("StepRaid",flags);
        var guide=(Func<Vector3,Vector3>)type.GetMethod("GuideBearingTarget",flags).CreateDelegate(typeof(Func<Vector3,Vector3>),raid);
        var move=(Func<Vector3,Vector3,Vector3>)type.GetMethod("MoveHarbor",BindingFlags.NonPublic|BindingFlags.Static)
            .CreateDelegate(typeof(Func<Vector3,Vector3,Vector3>));
        var updateLane=type.GetMethod("UpdateChargeGuide",flags);
        var runner=(Transform)Read("runner");
        var home=(Vector3)Read("home");
        var lane=(Transform)Read("chargeLane");
        var sites=(Array)Read("nests");
        var counts=(int[])Read("tierCounts");
        string Phase()=>Read("phase").ToString();
        float halfSpeed=.5f*(float)type.GetProperty("RunSpeed",flags).GetValue(raid);
        if((int)Read("speedLevel")!=0 || (bool)Read("atSea") || Array.Exists(counts,c=>c!=0))
            throw new Exception("Harbor half-stick route requires a fresh unupgraded courier");

        void WalkFrame(Vector3 direction)
        {
            runner.position=move(runner.position,Vector3.ClampMagnitude(direction,halfSpeed*dt));
            step.Invoke(raid,new object[]{dt});
        }

        foreach(var wall in new[]{(-2f,-2.7f),(8.5f,3.2f)})
        {
            var west=new Vector3(wall.Item1-2,0,0);
            if(move(west,Vector3.right*4).x>=wall.Item1) throw new Exception("Straight walk bypassed the hedge");
            west.z=wall.Item2;
            if(move(west,Vector3.right*4).x<wall.Item1+1.9f) throw new Exception("Flower opening is blocked");
        }
        for(int tier=0;tier<sites.Length;tier++)
        {
            var site=sites.GetValue(tier);
            var nest=(Vector3)site.GetType().GetField("position").GetValue(site);
            string name=(string)site.GetType().GetField("name").GetValue(site);
            float length=0;
            for(int frame=0;frame<1500 && Phase()=="Exploring";frame++)
            {
                var before=runner.position;
                WalkFrame(guide(nest)-runner.position);
                length+=Vector3.Distance(before,runner.position);
            }
            if(tier==0 && length<35) throw new Exception("Sun pickup bypassed the orchard bends");
            if(Phase()!="Carrying" || (int)Read("activeTier")!=tier)
                throw new Exception("Half-stick pickup failed at "+name);

            if(tier==1 && !(Transform)Read("companion"))
                throw new Exception("First chick failed to follow the courier into the next raid");
            bool sawCharge=false, madeDodge=false;
            int windupFrames=0;
            Vector3 sidestep=Vector3.zero;
            for(int frame=0;frame<1600 && Phase()=="Carrying";frame++)
            {
                Vector3 direction=guide(home)-runner.position;
                if(name=="Coral")
                {
                    updateLane.Invoke(raid,null);
                    string attack=Read("coralAttack").ToString();
                    if(attack=="Windup" && lane.gameObject.activeSelf)
                    {
                        if(windupFrames++==0)
                        {
                            sidestep=Vector3.Cross(lane.forward,Vector3.up);
                            if(Vector3.Dot(sidestep,direction)<0) sidestep=-sidestep;
                        }
                        // Allow time to notice the warning, then leave the marked lane.
                        if(windupFrames*dt<.3f) direction=Vector3.zero;
                        else if(Mathf.Abs(Vector3.Dot(runner.position-lane.position,sidestep))<1.5f)
                        {
                            direction=sidestep;
                            madeDodge=true;
                        }
                    }
                    else
                    {
                        windupFrames=0;
                        sawCharge|=attack=="Charge";
                    }
                }
                WalkFrame(direction);
            }
            if(Phase()!="Hatching" || name=="Coral" && !(sawCharge && madeDodge))
                throw new Exception("Half-stick return failed for "+name+" at "+runner.position);
            step.Invoke(raid,new object[]{1.3f});
            if(tier==0 && (!(Transform)Read("companion") || (int)Read("favorite")!=0))
                throw new Exception("First hatchling did not join the courier");
            if(counts[tier]!=1 || (int)Read("speedLevel")!=0)
                throw new Exception("Half-stick hatch failed for "+name);
            Debug.Log("HARBOR HALF-STICK PASSED: "+name+" egg returned and hatched with zero upgrades");
        }
    }
}
