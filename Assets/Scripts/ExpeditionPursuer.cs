using UnityEngine;
using static DioramaMesh;

internal sealed class ExpeditionPursuer
{
    const float CaptureRadius=.62f;
    readonly int level;
    readonly Transform[] wings=new Transform[2], tips=new Transform[2];
    readonly Transform tail;
    const float ExitGrace=1.8f;
    readonly float speed, pickupGrace, spawnGap, shelterGap;
    float grace, clock, orbitAngle;
    bool wasSheltered, leavingShelter;
    Vector3 lastCourierPosition;
    const float DepartureDuration=1.25f;
    bool departing;
    float departureTime;
    Vector3 departureStart, departureBend, departureEnd;

    public Transform Actor { get; }
    public bool Chasing=>Actor.gameObject.activeSelf && !departing;

    public ExpeditionPursuer(int level, Material mat, Transform root)
    {
        this.level=level;
        bool heron=level==3, drake=level==5;
        // Give beginners room to turn on the creek banks and escape at half stick.
        speed=heron?2.1f:drake?2.55f:2.2f;
        pickupGrace=heron?2.6f:drake?1.25f:2f;
        spawnGap=heron?7f:drake?4f:6f;
        shelterGap=heron?7f:6f;
        Color body=Ink(heron?"99D3DA":drake?"D95F45":"A96B3E");
        Color edge=Ink(heron?"386680":drake?"793953":"5D4160");
        Color accent=Ink(heron?"F6C778":drake?"FFC065":"F1E0A8");
        var model=new DioramaMesh();
        model.Profile(body,24,(-.319f,.09f,.164f,.09f),(-.211f,.271f,.522f,.06f),
            (-.03f,.353f,.682f,-.036f),(.149f,.323f,.571f,-.011f),(.275f,.198f,.413f,.041f),
            (.318f,.08f,.186f,.048f));
        model.Oval(V(0,-.138f,.21f),V(.273f,.194f,.364f),accent);
        Vector3 head=heron?V(0,.55f,.70f):V(0,.23f,.61f);
        if(heron)
        {
            model.Beam(V(0,.12f,.27f),V(0,.45f,.16f),.15f,body);
            model.Beam(V(0,.45f,.16f),head,.12f,body);
        }
        model.Oval(head,V(.307f,.284f,.315f),drake?body:accent,0,20);
        var plume=new DioramaMesh();
        for(int side=-1;side<=1;side+=2)
        {
            AnimalArt.Eye(model,head+V(side*.212f,.063f,.226f),V(side*.78f,0,1),.072f);
            model.Oval(head+V(side*.252f,-.059f,.179f),V(.061f,.032f,.039f),Ink("FF987A"),side*15);
            model.Oval(V(side*.139f,-.18f,.28f),V(.11f,.135f,.208f),accent,side*17);
            if(heron)
                model.Oval(head+V(side*.116f,.145f,-.204f),V(.067f,.059f,.31f),edge,side*17);
            else if(drake)
                model.Oval(head+V(side*.091f,.031f,.446f),V(.029f,.021f,.03f),edge);
            else
                model.Oval(head+V(side*.168f,.157f,.198f),V(.091f,.034f,.062f),body,side*9);
            if(heron)
            {
                plume.Beam(V(side*.12f,-.14f,.11f),V(side*.2f,-.24f,-.79f),.04f,accent);
                plume.Oval(V(side*.21f,-.232f,-.87f),V(.048f,.043f,.162f),accent,0,10);
            }
            else if(drake)
            {
                model.Rings(head+V(side*.21f,.291f,-.195f),V(.105f,.237f,.11f),
                    new[]{-1f,-.74f,.24f,.91f,1f},new[]{0f,1,.73f,.32f,0},14,accent,
                    Quaternion.FromToRotation(Vector3.up,V(side*.14f,.33f,-.23f)));
                model.Oval(head+V(side*.26f,.096f,-.104f),V(.147f,.085f,.126f),edge,side*21);
            }
            else
                plume.Oval(V(side*.12f,-.06f,-.35f),V(.169f,.07f,.41f),accent,side*9);
        }
        if(drake)
        {
            model.Oval(head+V(0,-.025f,.25f),V(.20f,.13f,.22f),body);
            plume.Sculpt(14,18,(j,a)=>{
                float t=j/17f,r=j==0?0:.188f*(1-t*t);
                var arc=V(.21f*t*t,.20f*t*t-.081f*Mathf.Sin(t*Mathf.PI),-1.15f*t);
                return (arc+r*V(Mathf.Cos(a),Mathf.Sin(a),0),Color.Lerp(body,accent,t*t));
            });
            plume.Oval(V(.204f,.188f,-1.119f),V(.091f,.115f,.179f),accent);
            for(int k=0;k<4;k++) model.Oval(V(0,.28f-k*.035f,.21f-k*.23f),V(.09f,.148f,.108f),accent);
        }
        else
        {
            Vector3 tip=head+V(0,heron?0:-.04f,heron?.76f:.45f);
            var bill=tip-head-V(0,0,.16f);
            model.Rings(tip-bill*.5f,V(heron?.088f:.119f,bill.magnitude*.5f,heron?.08f:.123f),
                new[]{-1f,-.56f,.75f,.94f,1f},new[]{1f,.94f,.45f,.26f,0f},16,Ink("EAA244"),
                Quaternion.FromToRotation(Vector3.up,bill));
            if(!heron) model.Beam(tip,tip+V(0,-.13f,-.02f),.049f,Ink("D89743"));
        }
        Actor=model.Finish(heron?"Mangrove heron":drake?"Ember drake":"Cliff eagle",mat,root);
        tail=plume.Finish(drake?"Ember tail":heron?"Trailing legs":"Eagle fan",mat,Actor);
        tail.localPosition=V(0,0,-.33f);
        for(int i=0;i<wings.Length;i++)
        {
            int side=i*2-1;
            var wing=new DioramaMesh();
            wing.Oval(V(side*.49f,0,0),V(.62f,.11f,.38f),body,side*6);
            // A row of overlapping coverts forms a species-specific shoulder band.
            Color bar=heron?Ink("E5FEF3"):drake?Ink("FFAF4B"):Ink("F4D8A1");
            for(int j=0;j<5;j++)
            {
                float x=.26f+.134f*j;
                float z=.145f-.026f*j;
                wing.Oval(V(side*x,.086f,z),V(.113f,.053f,.189f),
                    Color.Lerp(bar,body,.12f*j),-side*19,8);
            }
            var outer=new DioramaMesh();
            var wrist=V(side*.68f,.05f,0);
            for(int k=0;k<4;k++)
            {
                float reach=drake?1.46f-k*.18f:1.30f-k*.115f;
                Vector3 end=V(side*reach,-.035f,.17f-k*.19f)-wrist;
                Vector3 joint=V(side*.63f,0,.15f)-wrist;
                if(drake)
                {
                    outer.Oval((end+joint)*.5f,V((reach-.48f)*.57f,.052f,.22f),body);
                    outer.Beam(joint,end,.043f,accent);
                }
                else
                {
                    outer.Oval(end,V(heron?.44f:.37f,.055f,.13f),k%2==0?edge:body);
                    outer.Oval(V(side*(reach-.41f),.066f,.16f-k*.15f)-wrist,V(.242f,.059f,.106f),
                        Color.Lerp(edge,body,.65f),side*6,9);
                }
            }
            wings[i]=wing.Finish("Flight feathers",mat,Actor);
            wings[i].localPosition=V(side*.19f,.09f,-.04f);
            tips[i]=outer.Finish("Wingtip",mat,wings[i]);
            tips[i].localPosition=wrist;
        }
        End();
    }

    public void Begin(Vector3 pos,Vector3 goal,int stage)
    {
        Vector3 heading=goal-pos;
        heading.y=0;
        heading=heading.sqrMagnitude>.0001f?heading.normalized:Vector3.forward;
        departing=false;
        Actor.localScale=Vector3.one;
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
        if(departing)
        {
            Leave(dt,pos);
            return false;
        }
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
            grace=ExitGrace;
            Pose(true);
            return false;
        }

        if(wasSheltered) leavingShelter=true;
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

    // The gate drake has its own movement logic but uses this same wing rig.
    public void AnimateWings(float dt,bool flared)
    {
        clock+=dt;
        Pose(flared);
    }

    void Pose(bool flared)
    {
        float phase=clock*(level==3?5f:level==4?6f:7f);
        float beat=Mathf.Sin(phase);
        // The eagle rides the wind between bursts of flapping.
        float glide=level==4 && !flared?Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Cos(clock*1.65f)*2)):0;
        float lift=flared?42f+beat*8f:Mathf.Lerp(beat*30f,8,glide);
        float sweep=flared?0:9+7*Mathf.Cos(phase);
        // Wrists lag the shoulder on the downstroke, then fold on recovery.
        float flex=flared?-9+beat*4:-14*Mathf.Cos(phase)-5;
        for(int i=0;i<2;i++)
        {
            int side=i*2-1;
            wings[i].localRotation=Quaternion.Euler(beat*6*(1-glide),side*Mathf.Lerp(sweep,5,glide),side*lift);
            tips[i].localRotation=Quaternion.Euler(0,side*(flared?3:6-6*beat*(1-glide)),side*Mathf.Lerp(flex,-4,glide));
        }
        tail.localRotation=Quaternion.Euler(-7*Mathf.Cos(phase),level==5?18*Mathf.Sin(phase*.61f):4*beat,0);
    }

    public void Leave(float dt,Vector3 courier)
    {
        if(!Actor.gameObject.activeSelf) return;
        if(!departing)
        {
            departing=true;
            departureTime=0;
            departureStart=Actor.position;
            Vector3 outward=Vector3.ProjectOnPlane(departureStart-courier,Vector3.up);
            outward=outward.sqrMagnitude>.001f?outward.normalized:-Actor.forward;
            Vector3 side=Vector3.Cross(Vector3.up,outward)*(level==3?1:-1);
            departureBend=departureStart+side*2.2f+Actor.forward*.65f+Vector3.up*.8f;
            departureEnd=departureStart+side*5f+outward*3.5f+Vector3.up*4.5f;
        }
        departureTime+=Mathf.Max(0,dt);
        float t=Mathf.Clamp01(departureTime/DepartureDuration);
        Vector3 first=Vector3.Lerp(departureStart,departureBend,t);
        Vector3 second=Vector3.Lerp(departureBend,departureEnd,t);
        Actor.position=Vector3.Lerp(first,second,t);
        float bank=(level==3?-1:1)*32f*Mathf.Sin(t*Mathf.PI);
        Actor.rotation=Quaternion.LookRotation(second-first)*Quaternion.Euler(0,0,bank);
        Actor.localScale=Vector3.one*(1-.68f*Mathf.SmoothStep(0,1,t));
        clock+=dt;
        Pose(true);
        if(t>=1) End();
    }

    public void End()
    {
        Actor.gameObject.SetActive(false);
        wasSheltered=false;
        departing=false;
    }
}
