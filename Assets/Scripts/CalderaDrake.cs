using UnityEngine;
using static DioramaMesh;

// The courier can lure a charge into either gate. Direction locks when the pale line appears.
internal sealed class CalderaDrake
{
    readonly Vector3[] gates=new Vector3[3];
    readonly Transform[] walls=new Transform[3], rubble=new Transform[3];
    readonly ExpeditionPursuer drake;
    readonly Transform actor, lane;
    int site=-1;
    float clock;
    bool charging;
    Vector3 origin, direction;
    const float Warning=1.5f, Run=.75f, Rest=1.25f, Distance=7.8f;

    public int OpenMask { get; private set; }

    public CalderaDrake(Material material,Transform root)
    {
        for(int i=0;i<3;i++)
        {
            float x=i==0?5.9f:i==1?29.4f:96.5f;
            float z=-2.7f;
            if(i>0) CalderaLandscape.Shortcut(x,out z,out _);
            gates[i]=V(x,CalderaLandscape.Height(x,z),z);
            var gate=new DioramaMesh();
            for(int k=-2;k<=2;k++)
                gate.Disc(V(0,.62f,k*.57f),V(.39f,.72f-.055f*Mathf.Abs(k),.43f),Ink("534954"),6);
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 a=V(side*.40f,1.32f,-.62f), b=V(side*.40f,.88f,.08f), c=V(side*.40f,.61f,-.2f);
                gate.Beam(a,b,.074f,Ink("FFD894"));
                gate.Beam(b,c,.074f,Ink("FFB760"));
                gate.Beam(c,V(side*.40f,.13f,.39f),.065f,Ink("FFB760"));
            }
            walls[i]=gate.Finish("Cracked basalt gate",material,root);
            walls[i].localPosition=gates[i];
            var pieces=new DioramaMesh();
            for(int k=0;k<6;k++)
                pieces.Oval(V((k-2.5f)*.27f,.09f,(k%2==0?-1:1)*(1.12f+.16f*(k%3))),V(.35f,.2f,.27f),Ink("655A63"),k*9,6);
            rubble[i]=pieces.Finish("Broken basalt",material,root);
            rubble[i].localPosition=gates[i];
        }
        drake=new ExpeditionPursuer(5,material,root);
        actor=drake.Actor;
        var marks=new DioramaMesh();
        for(int i=1;i<=8;i++)
        {
            float at=i*Distance/8;
            marks.Beam(V(-.25f,.06f,at-.3f),V(0,.06f,at),.047f,Ink("FFCF83"));
            marks.Beam(V(.25f,.06f,at-.3f),V(0,.06f,at),.047f,Ink("FFCF83"));
        }
        lane=marks.Finish("Drake charge warning",material,root);
        lane.gameObject.SetActive(false);
        Restore(0);
    }

    public void Restore(int mask)
    {
        OpenMask=mask & 7;
        for(int i=0;i<3;i++)
        {
            bool broken=(OpenMask & (1<<i))!=0;
            walls[i].gameObject.SetActive(!broken);
            rubble[i].gameObject.SetActive(broken);
        }
    }

    public bool Blocks(Vector3 p)
    {
        for(int i=0;i<3;i++)
            if(walls[i].gameObject.activeSelf && Mathf.Abs(p.x-gates[i].x)<.64f &&
                Mathf.Abs(p.z-gates[i].z)<1.72f) return true;
        return false;
    }

    static float DistanceToSegment(Vector3 p,Vector3 from,Vector3 to)
    {
        p.y=from.y=to.y=0;
        Vector3 line=to-from;
        float t=Mathf.Clamp01(Vector3.Dot(p-from,line)/Mathf.Max(.00001f,line.sqrMagnitude));
        return (p-from-line*t).sqrMagnitude;
    }

    public bool Tick(float dt,Vector3 pos,int stage)
    {
        if(stage!=site)
        {
            site=stage;
            charging=false;
            actor.gameObject.SetActive(false);
            lane.gameObject.SetActive(false);
        }
        if(stage>=3 || !walls[stage].gameObject.activeSelf)
        {
            actor.gameObject.SetActive(false);
            lane.gameObject.SetActive(false);
            return false;
        }
        Vector3 gate=gates[stage];
        int side=stage==2?1:-1;
        origin=gate+V(side*5.4f,0,0);
        origin.y=CalderaLandscape.Height(origin.x,origin.z);
        // The demonstration begins above the ferry's raised gunwale.
        // Ease back to the open-air flight height as the drake launches.
        float clearance=stage==0?.38f:0;
        actor.gameObject.SetActive(true);
        drake.AnimateWings(dt,charging && clock<Warning);
        if(!charging)
        {
            actor.localPosition=origin+Vector3.up*(.82f+clearance+.047f*Mathf.Sin(Time.time*3.4f));
            actor.localRotation=Quaternion.LookRotation(gate-origin);
            if(stage==0 && pos.x<1.7f || (pos-gate).sqrMagnitude>(stage==0?58:23)) return false;
            direction=(stage==0?gate:pos)-origin;
            direction.y=0;
            if(direction.sqrMagnitude<.01f) direction=gate-origin;
            direction=direction.normalized;
            clock=0;
            charging=true;
            lane.localPosition=origin+Vector3.up*.12f;
            lane.localRotation=Quaternion.LookRotation(direction);
            lane.gameObject.SetActive(true);
        }
        float previous=clock;
        clock+=dt;
        float progress=Mathf.Clamp01((clock-Warning)/Run);
        Vector3 start=origin+direction*(Distance*Mathf.Clamp01((previous-Warning)/Run));
        Vector3 end=origin+direction*(Distance*progress);
        end.y=CalderaLandscape.Height(end.x,end.z);
        // Coil along the lit lane, then extend through the first wingbeat.
        float coil=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.23f,clock))*
            (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(Warning,Warning+.11f,clock)));
        actor.localPosition=end+Vector3.up*(.82f-.14f*coil+clearance*(1-Mathf.SmoothStep(0,1,progress*3)));
        actor.localRotation=Quaternion.LookRotation(direction)*Quaternion.Euler(14*coil,0,0);
        if(clock<Warning) return false;
        lane.gameObject.SetActive(false);
        bool moving=previous<Warning+Run;
        if(moving && DistanceToSegment(gate,start,end)<1.3f)
        {
            Restore(OpenMask | (1<<stage));
            actor.gameObject.SetActive(false);
        }
        if(clock>=Warning+Run+Rest) charging=false;
        return moving && stage>0 && DistanceToSegment(pos,start,end)<.57f*.57f;
    }
}
