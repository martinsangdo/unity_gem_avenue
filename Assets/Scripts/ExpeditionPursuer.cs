using UnityEngine;
using static DioramaMesh;

internal sealed class ExpeditionPursuer
{
    const float CaptureRadius=.62f;
    readonly int level;
    readonly Transform[] wings=new Transform[2];
    readonly float speed, pickupGrace, exitGrace, spawnGap, shelterGap;
    float grace, clock, orbitAngle;
    bool wasSheltered, leavingShelter;
    Vector3 lastCourierPosition;

    public Transform Actor { get; }

    public ExpeditionPursuer(int level, Material mat, Transform root)
    {
        this.level=level;
        bool heron=level==3, drake=level==5;
        // Give beginners room to turn on the creek banks and escape at half stick.
        speed=heron?2.25f:drake?4.4f:2.45f;
        pickupGrace=heron?2.3f:1.25f;
        exitGrace=drake?1f:1.8f;
        spawnGap=heron?7f:4f;
        shelterGap=heron?7f:drake?3.8f:6f;
        Color body=Ink(heron?"A5C8C4":drake?"B64C36":"865737");
        Color edge=Ink(heron?"355F69":drake?"603849":"493848");
        Color accent=Ink(heron?"F6C778":drake?"FFC065":"F1E0A8");
        var model=new DioramaMesh();
        model.Oval(V(0,0,0),V(.34f,.32f,.64f),body);
        Vector3 head=heron?V(0,.55f,.70f):V(0,.23f,.61f);
        if(heron)
        {
            model.Beam(V(0,.12f,.27f),V(0,.45f,.16f),.15f,body);
            model.Beam(V(0,.45f,.16f),head,.12f,body);
        }
        model.Oval(head,V(.24f,.23f,.28f),drake?body:accent);
        for(int side=-1;side<=1;side+=2)
        {
            model.Oval(head+V(side*.18f,.07f,.19f),V(.045f,.054f,.046f),edge);
            if(heron)
            {
                model.Beam(V(side*.12f,-.14f,-.22f),V(side*.2f,-.24f,-1.12f),.04f,accent);
                model.Beam(V(side*.2f,-.24f,-1.12f),V(side*.25f,-.20f,-1.33f),.028f,accent);
            }
            else if(drake)
                model.Beam(head+V(side*.14f,.13f,-.08f),head+V(side*.28f,.46f,-.31f),.075f,accent);
            else
                model.Oval(V(side*.12f,-.06f,-.68f),V(.14f,.07f,.41f),accent,side*9);
        }
        if(drake)
        {
            model.Oval(head+V(0,-.025f,.25f),V(.20f,.13f,.22f),body);
            model.Beam(V(0,0,-.33f),V(.14f,-.03f,-.88f),.16f,body);
            model.Beam(V(.14f,-.03f,-.88f),V(.31f,.08f,-1.36f),.085f,body);
            for(int k=0;k<4;k++) model.Point(V(0,.28f-k*.035f,.21f-k*.23f),V(.1f,.15f,.13f),accent);
        }
        else
        {
            Vector3 tip=head+V(0,heron?0:-.04f,heron?.76f:.45f);
            model.Beam(head+V(0,0,.16f),tip,heron?.055f:.09f,Ink("D89743"));
            if(!heron) model.Beam(tip,tip+V(0,-.13f,-.02f),.049f,Ink("D89743"));
        }
        Actor=model.Finish(heron?"Mangrove heron":drake?"Ember drake":"Cliff eagle",mat,root);
        for(int i=0;i<wings.Length;i++)
        {
            int side=i*2-1;
            var wing=new DioramaMesh();
            wing.Oval(V(side*.49f,0,0),V(.62f,.11f,.38f),body,side*6);
            for(int k=0;k<4;k++)
            {
                float reach=drake?1.46f-k*.18f:1.30f-k*.115f;
                Vector3 end=V(side*reach,-.035f,.17f-k*.19f);
                Vector3 joint=V(side*.63f,0,.15f);
                if(drake)
                {
                    wing.Oval((end+joint)*.5f,V((reach-.48f)*.57f,.052f,.22f),body);
                    wing.Beam(joint,end,.043f,accent);
                }
                else
                    wing.Oval(end,V(heron?.44f:.37f,.055f,.13f),k%2==0?edge:body);
            }
            wings[i]=wing.Finish("Flight feathers",mat,Actor);
            wings[i].localPosition=V(side*.19f,.09f,-.04f);
        }
        End();
    }

    public void Begin(Vector3 pos,Vector3 goal,int stage)
    {
        Vector3 heading=goal-pos;
        heading.y=0;
        heading=heading.sqrMagnitude>.0001f?heading.normalized:Vector3.forward;
        grace=pickupGrace;
        leavingShelter=false;
        lastCourierPosition=pos;
        clock=stage*.31f;
        wasSheltered=false;
        Actor.position=pos-heading*spawnGap+Vector3.up*2.7f;
        Actor.rotation=Quaternion.LookRotation(heading);
        Pose(true);
        Actor.gameObject.SetActive(true);
    }

    public bool Tick(float dt,Vector3 pos,bool sheltered)
    {
        if(!Actor.gameObject.activeSelf || dt<=0) return false;
        Vector3 stride=pos-lastCourierPosition;
        stride.y=0;
        lastCourierPosition=pos;
        clock+=dt;
        Vector3 location=Actor.position;
        Vector3 offset=location-pos;
        offset.y=0;
        if(sheltered)
        {
            if(!wasSheltered) orbitAngle=Mathf.Atan2(offset.z,offset.x);
            orbitAngle+=dt*.72f;
            Vector3 radial=V(Mathf.Cos(orbitAngle),0,Mathf.Sin(orbitAngle));
            // Keep distant pursuers distant on shelter entry; a close pursuer veers away.
            float radius=Mathf.MoveTowards(Mathf.Max(shelterGap,offset.magnitude),shelterGap,speed*dt);
            location=pos+radial*radius;
            location.y=pos.y+2.7f+.12f*Mathf.Sin(clock*3);
            Actor.position=location;
            Actor.rotation=Quaternion.LookRotation(V(-radial.z,0,radial.x));
            wasSheltered=true;
            grace=exitGrace;
            Pose(true);
            return false;
        }

        if(wasSheltered) leavingShelter=level!=5;
        wasSheltered=false;
        float held=Mathf.Min(dt,grace);
        grace-=held;
        float chaseTime=dt-held;
        // Finish the shelter loop behind a moving courier. A bird that happened
        // to circle in front must yield the exit even when the child turns.
        if(leavingShelter && held>0 && stride.sqrMagnitude>.000001f)
        {
            float behind=Mathf.Atan2(-stride.z,-stride.x)*Mathf.Rad2Deg;
            orbitAngle=Mathf.MoveTowardsAngle(orbitAngle*Mathf.Rad2Deg,behind,150f*held)*Mathf.Deg2Rad;
            float radius=Mathf.Max(shelterGap,(offset+stride).magnitude);
            location=pos+V(Mathf.Cos(orbitAngle)*radius,location.y-pos.y,Mathf.Sin(orbitAngle)*radius);
        }
        if(grace<=0) leavingShelter=false;
        Vector3 ground=V(location.x,pos.y,location.z);
        Vector3 next=Vector3.MoveTowards(ground,pos,speed*chaseTime);
        if(offset.sqrMagnitude>.0001f) Actor.rotation=Quaternion.LookRotation(-offset);
        float distance=(next-pos).magnitude;
        // Drop from the high, flared warning pose into a low swoop as the gap closes.
        float flightHeight=grace>0?2.7f:Mathf.Lerp(.84f,2.3f,Mathf.InverseLerp(.65f,3.5f,distance));
        next.y=Mathf.MoveTowards(location.y,pos.y+flightHeight,3.4f*dt);
        Actor.position=next;
        Pose(grace>0);
        return chaseTime>0 && distance<=CaptureRadius && next.y-pos.y<1.55f;
    }

    void Pose(bool flared)
    {
        float beat=Mathf.Sin(clock*(level==3?5f:level==4?6f:7f));
        float lift=flared?42f+beat*8f:beat*30f;
        wings[0].localRotation=Quaternion.Euler(0,0,-lift);
        wings[1].localRotation=Quaternion.Euler(0,0,lift);
    }

    public void End()
    {
        Actor.gameObject.SetActive(false);
        wasSheltered=false;
    }
}
