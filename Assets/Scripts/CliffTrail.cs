using UnityEngine;
using static DioramaMesh;

// The cliff tops and movement share footprints. A gust sends the courier to a lower
// shelf with a ramp back to the trail. Only a collision with a charging ram costs an egg.
internal sealed class CliffTrail : ExpeditionMap
{
    static readonly Color Shale=Ink("697789"), Ochre=Ink("C29766"), Moss=Ink("A4B678"),
        Straw=Ink("E7C67F"), Cream=Ink("F6E7CB"), Dark=Ink("4E424B"), Rust=Ink("C86846");
    static readonly Rect[] Terraces={
        new Rect(-3,-3,8,6), new Rect(4,-1.5f,9,3), new Rect(12,-3,8,8),
        new Rect(19,-1.8f,9,4), new Rect(24,-2.8f,5,6),
        new Rect(13,4,6,21), new Rect(12,20,9,6), new Rect(20,21.5f,9,4),
        new Rect(25,19.5f,5,8), new Rect(5,21.5f,8,3), new Rect(1,20.5f,5,35)
    };
    internal const float UpperPass=23f;
    // Positions are authored on a straight ridge strip and bent together with its mesh.
    internal static float Bend(float z)=>-9*Mathf.InverseLerp(33,40,z)+5*Mathf.InverseLerp(44,50,z);
    internal static float Rise(float z)=>3.6f*Mathf.InverseLerp(4,13,z)+4.5f*Mathf.InverseLerp(32,51,z);
    internal static Vector3 Stand(float x,float z)=>V(x+Bend(z),Rise(z),z);
    static readonly Vector3[] Eggs={Stand(26,0),Stand(27,23),Stand(3,53)};
    static readonly Vector3 Nest=V(1.5f,0,1.6f);
    readonly Transform[] grasses=new Transform[8], chicks=new Transform[3], rams=new Transform[2],
        ramTracks=new Transform[2], pikas=new Transform[2];
    readonly Transform glider, basket;
    static readonly Vector3[] RamOrigins={Stand(13,15), Stand(1.4f,29)};
    static readonly float[] RamDistances={6,4};
    const float Cycle=7.8f, WindWarning=2f, GustStart=3.6f, GustEnd=4.9f;
    readonly TrailSignal[] windSigns=new TrailSignal[2], ramSigns=new TrailSignal[2];
    float elapsed, slideTime;
    Vector3 slideStart, slideEnd;

    public CliffTrail(Material material, Transform root) : base(material,root)
    {
        var land=new DioramaMesh();
        WindwardLandscape.Build(land,Terraces);
        land.Finish("Windward alpine strata",Resources.Load<Material>("BiomeGround"),root);
        land=new DioramaMesh();
        WindwardLandscape.Landmarks(land);
        for(int i=0;i<2;i++)
        {
            float z=i==0?0:UpperPass;
            windSigns[i]=TrailSignal.Create("Wind crossing sign",material,root,Stand(8.7f,z-1.55f));
            windSigns[i].Show(true);
            for(int j=0;j<4;j++)
            {
                var tuft=new DioramaMesh();
                for(int blade=0;blade<4;blade++)
                    tuft.Beam(V((blade-1.5f)*.13f,0,0),V((blade-1.5f)*.23f,.7f,0),.065f,Straw,4);
                tuft.Beam(V(0,0,0),V(0,1.4f,0),.055f,Dark);
                tuft.Block(V(0,1.25f,-.24f),V(.07f,.31f,.48f),Rust);
                var grass=tuft.Finish("Wind grass and pennant",material,root);
                grass.localPosition=Stand(5.5f+j*2,z+1.3f);
                grasses[i*4+j]=grass;
            }
        }
        for(int i=0;i<3;i++)
        {
            land.Disc(Eggs[i]+V(0,.03f,0),V(1.18f,.055f,.96f),Ochre,12);
            for(int j=0;j<7;j++)
            {
                float a=j*2*Mathf.PI/7;
                land.Oval(Eggs[i]+V(Mathf.Cos(a)*.96f,.11f,Mathf.Sin(a)*.8f),V(.34f,.13f,.24f),Straw,0,6);
            }
        }
        // A brass telescope marks home from the lower saddle.
        Vector3 scope=V(-1.6f,0,1.8f);
        land.Disc(scope+V(0,.4f,0),V(.8f,.4f,.8f),Shale);
        land.Beam(scope+V(0,.8f,0),scope+V(0,2.1f,0),.16f,Dark);
        land.Beam(scope+V(-.6f,1.72f,0),scope+V(.8f,2.45f,0),.27f,Straw);
        land.Oval(scope+V(.8f,2.45f,0),V(.24f,.3f,.31f),Ink("80BBC8"));
        land.Disc(Nest+V(0,.09f,0),V(1.2f,.14f,.94f),Straw,12);
        // Shelter stones sit outside the walkable lane, framing safe waiting points.
        foreach(var rock in new[]{V(4.5f,0,2.7f),V(13,0,-2.7f),Stand(4,21.1f),Stand(1.1f,26)})
            land.Oval(rock+Vector3.up*.61f,V(.73f,1.04f,.57f),Shale,-12,7);
        land.Finish("Windward switchbacks and observatory",material,root);

        for(int i=0;i<rams.Length;i++)
        {
            ramSigns[i]=TrailSignal.Create("Ram crossing sign",material,root,RamOrigins[i]+V(RamDistances[i]+.3f,0,0));
            ramSigns[i].gameObject.SetActive(false);
            rams[i]=BuildRam(material,root);
            var warning=new DioramaMesh();
            for(int j=0;j<7;j++)
                warning.Block(V(RamDistances[i]*j/6f,.055f,0),V(.37f,.055f,.62f),Rust);
            ramTracks[i]=warning.Finish("Ram hoof marks",material,root);
            ramTracks[i].localPosition=RamOrigins[i];
            rams[i].gameObject.SetActive(false);
            ramTracks[i].gameObject.SetActive(false);

            var pika=new DioramaMesh();
            pika.Oval(V(0,.25f,0),V(.32f,.26f,.22f),Ochre);
            pika.Oval(V(.23f,.46f,0),V(.2f,.18f,.16f),Ochre);
            for(int side=-1;side<=1;side+=2)
            {
                pika.Oval(V(.18f,.63f,side*.09f),V(.085f,.13f,.065f),Cream);
                pika.Oval(V(.34f,.49f,side*.12f),V(.038f,.04f,.035f),Dark);
            }
            pikas[i]=pika.Finish("Lookout pika",material,root);
        }
        var flight=new DioramaMesh();
        flight.Oval(V(0,0,0),V(.30f,.28f,.72f),Dark);
        flight.Oval(V(0,.16f,.46f),V(.27f,.20f,.25f),Cream);
        flight.Oval(V(0,.21f,.67f),V(.17f,.17f,.25f),Rust);
        flight.Beam(V(0,.22f,.84f),V(0,.17f,1f),.07f,Ochre,7);
        flight.Beam(V(0,.17f,1f),V(0,.09f,1.03f),.035f,Ochre,6);
        flight.Oval(V(0,-.05f,-.70f),V(.29f,.065f,.38f),Dark);
        for(int side=-1;side<=1;side+=2)
        {
            flight.Oval(V(side*.15f,.24f,.75f),V(.035f,.036f,.038f),Dark);
            flight.Oval(V(side*.75f,.08f,0),V(.82f,.095f,.38f),Dark,side*8);
            flight.Oval(V(side*.86f,.135f,.095f),V(.64f,.09f,.21f),Cream,side*8);
            for(int feather=0;feather<5;feather++)
            {
                Vector3 joint=V(side*1.20f,.15f,.16f-feather*.08f);
                Vector3 tip=V(side*(2.14f-feather*.12f),.20f+feather*.012f,.18f-feather*.20f);
                var quill=Quaternion.FromToRotation(Vector3.up,(tip-joint).normalized);
                flight.Rings((tip+joint)*.5f,V(.10f,(tip-joint).magnitude*.5f,.11f),
                    new[]{-1f,0f,1f},new[]{.55f,1f,.08f},6,feather%2==0?Dark:Ink("444454"),quill);
            }
        }
        glider=flight.Finish("Soaring condor",material,root);
        var woven=new DioramaMesh();
        woven.Disc(V(0,.22f,0),V(.42f,.19f,.3f),Ochre,9);
        woven.Disc(V(0,.39f,0),V(.46f,.04f,.34f),Straw,9);
        woven.Disc(V(0,.437f,0),V(.35f,.013f,.25f),Dark,9);
        basket=woven.Finish("Empty wind basket",material,root);
        for(int i=0;i<chicks.Length;i++)
        {
            var chick=new DioramaMesh();
            chick.Oval(V(0,.25f,0),V(.28f,.3f,.23f),Cream);
            chick.Oval(V(0,.54f,.11f),V(.22f,.2f,.2f),Shale);
            chick.Oval(V(0,.5f,.29f),V(.09f,.07f,.13f),Ochre);
            for(int s=-1;s<=1;s+=2)
                chick.Oval(V(s*.13f,.57f,.24f),V(.04f,.04f,.04f),Dark);
            chicks[i]=chick.Finish("Rescued condor chick",material,root);
            chicks[i].localPosition=Nest+V((i-1)*.62f,.15f,(i%2)*.34f);
        }
        ShowProgress(0);
    }

    static Transform BuildRam(Material material,Transform root)
    {
        var m=new DioramaMesh();
        var wool=Ink("AF987E"); var muzzle=Ink("CABB9F"); var horn=Ink("BC986A");
        m.Oval(V(-.07f,.71f,0),V(.77f,.42f,.36f),wool);
        m.Oval(V(.38f,.76f,0),V(.41f,.47f,.37f),Ink("887562"));
        m.Oval(V(-.53f,.76f,0),V(.33f,.34f,.32f),Cream);
        m.Oval(V(.64f,.98f,0),V(.33f,.35f,.24f),wool,-12);
        m.Oval(V(.89f,.89f,0),V(.28f,.185f,.17f),muzzle,-12);
        m.Oval(V(1.10f,.89f,0),V(.083f,.075f,.138f),Dark);
        m.Oval(V(-.79f,.74f,0),V(.13f,.16f,.12f),Cream,15);
        for(int side=-1;side<=1;side+=2)
        {
            m.Oval(V(.78f,1.055f,side*.207f),V(.048f,.045f,.039f),Dark);
            m.Oval(V(.48f,1.105f,side*.27f),V(.13f,.078f,.14f),muzzle);
            // Ridged spiral horn narrows as it turns forward by the cheek.
            Vector3 previous=V(.63f,1.245f,side*.15f);
            for(int j=1;j<=12;j++)
            {
                float t=j/12f,a=(.33f+t*1.62f)*Mathf.PI;
                float radius=.27f-.10f*t;
                Vector3 next=V(.55f+radius*Mathf.Cos(a),1.12f+radius*Mathf.Sin(a),side*(.21f+.16f*t));
                float girth=.13f*(1-t)+.026f;
                m.Beam(previous,next,girth,j%3==0?Ink("94724E"):horn,9);
                previous=next;
            }
            for(int leg=-1;leg<=1;leg+=2)
            {
                var hip=V(leg*.48f,.54f,side*.24f);
                var knee=V(leg*.46f-.07f,.29f,side*.24f);
                var foot=V(leg*.50f,.07f,side*.245f);
                m.Beam(hip,knee,.107f,wool);
                m.Beam(knee,foot,.075f,muzzle);
                m.Oval(foot+V(.04f,-.015f,0),V(.122f,.07f,.083f),Dark,0,8);
            }
        }
        return m.Finish("Windward ram",material,root);
    }

    public override bool IsChaseSheltered(Vector3 position,int stage)
    {
        // Wind can put the courier on the lower shelf. Give them room to climb back.
        if(position.y<Rise(position.z)-.05f || position.x>=3 && position.x<=14 &&
            (Mathf.Abs(position.z)<=2.4f || Mathf.Abs(position.z-UpperPass)<=2.4f)) return true;
        for(int i=0;i<stage && i<RamOrigins.Length;i++)
        {
            var offset=position-RamOrigins[i];
            if(offset.x>=-1.5f && offset.x<=RamDistances[i]+1.5f && Mathf.Abs(offset.z)<=2) return true;
        }
        return false;
    }

    // Ordered branches from the observatory. Match the nearest trail segment, then
    // point toward the next junction in either direction, including around ridge bends.
    static readonly Vector3[] Junctions={Stand(0,0),Stand(16,0),Eggs[0],Stand(16,UpperPass),
        Eggs[1],Stand(3,UpperPass),Stand(3,33),Stand(3,40),Stand(3,44),Stand(3,50),Eggs[2]};
    static readonly int[] Parents={-1,0,1,1,3,3,5,6,7,8,9};
    static int NearestSegment(Vector3 p)
    {
        float nearest=float.PositiveInfinity;
        int segment=1;
        for(int i=1;i<Junctions.Length;i++)
        {
            Vector3 start=Junctions[Parents[i]], span=Junctions[i]-start, offset=p-start;
            span.y=offset.y=0;
            float u=Mathf.Clamp01(Vector3.Dot(offset,span)/span.sqrMagnitude);
            float d=(offset-u*span).sqrMagnitude;
            if(d<nearest) { nearest=d; segment=i; }
        }
        return segment;
    }

    public static Vector3 Waypoint(Vector3 p,Vector3 target)
    {
        if(p.y<Rise(p.z)-.05f)
        {
            float ramp=p.z>8?12.5f:4.5f, saddle=p.z>8?UpperPass:0;
            return Stand(ramp,Mathf.Abs(p.x-ramp)>.48f?saddle-4:saddle);
        }
        int from=NearestSegment(p), to=NearestSegment(target);
        if(from==to) return target;
        int next=to;
        while(Parents[next]>0 && Parents[next]!=from) next=Parents[next];
        int corner=Parents[next]==from?from:Parents[from];
        Vector3 delta=Junctions[corner]-p; delta.y=0;
        if(delta.sqrMagnitude>.16f) return Junctions[corner];
        // At a shared endpoint pick the next segment explicitly, so ties never stall the arrow.
        int branch=to;
        while(Parents[branch]>=0 && Parents[branch]!=corner) branch=Parents[branch];
        if(Parents[branch]==corner) return branch==to?target:Junctions[branch];
        return Parents[corner]>=0?Junctions[Parents[corner]]:target;
    }

    public override Vector3 Pickup(int stage)=>Eggs[Mathf.Clamp(stage,0,2)];
    public override Vector3 Goal(int stage)=>Nest;
    public override void ShowProgress(int count)
    {
        for(int i=0;i<chicks.Length;i++) chicks[i].gameObject.SetActive(i<count);
    }

    public override string Hint(int stage,bool carrying)
    {
        if(stage>=3) return "Three chicks are home! Return to the ferry.";
        if(carrying) return "Bring the egg to the telescope nest. Wait for the flags to settle.";
        if(stage==0) return "Find the first egg over the windy bridge. Watch the flags!";
        if(stage==1) return "Follow the bend. Wait for the ram to run past.";
        return "Cross the second bridge. Rest by the rocks before the last ram.";
    }

    static bool In(Rect rect,Vector3 p)=>rect.Contains(new Vector2(p.x,p.z));
    static bool Walkable(Vector3 p)
    {
        p.x-=Bend(p.z);
        foreach(Rect terrace in Terraces) if(In(terrace,p)) return true;
        for(int i=0;i<2;i++)
        {
            float z=i==0?0:UpperPass, rampX=i==0?4.5f:12.5f;
            if(In(new Rect(4,z-5,9,2),p) || In(new Rect(rampX-.75f,z-3.4f,1.5f,2.3f),p)) return true;
        }
        return false;
    }

    static float GroundHeight(Vector3 p)
    {
        p.x-=Bend(p.z);
        foreach(Rect terrace in Terraces) if(In(terrace,p)) return Rise(p.z);
        float z=p.z>8?UpperPass:0;
        return Rise(p.z)-.65f*(1-Mathf.InverseLerp(z-3.4f,z-1.5f,p.z));
    }

    public override Vector3 Move(Vector3 from,Vector3 delta)
    {
        if(slideTime>0) return Vector3.Lerp(slideStart,slideEnd,1-slideTime/.48f);
        int steps=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/.32f));
        Vector3 step=delta/steps;
        for(int i=0;i<steps;i++)
        {
            var x=from+V(step.x,0,0);
            if(Walkable(x)) from=x;
            var z=from+V(0,0,step.z);
            if(Walkable(z)) from=z;
        }
        from.y=GroundHeight(from);
        return from;
    }

    public override bool Tick(float dt,Vector3 pos,int stage,bool carrying)
    {
        elapsed+=dt;
        float phase=elapsed%Cycle;
        bool gust=phase>=GustStart && phase<GustEnd;
        foreach(var sign in windSigns) sign.Show(phase<WindWarning || phase>=GustEnd);
        if(slideTime>0)
        {
            // Keep the last interpolation step alive for Move, even on a slow frame.
            if(slideTime<=.001f) slideTime=0;
            else slideTime=Mathf.Max(.001f,slideTime-dt);
        }
        if(slideTime==0 && gust && pos.x>5.5f && pos.x<12 && (Mathf.Abs(pos.z)<1.5f || Mathf.Abs(pos.z-UpperPass)<1.5f))
        {
            slideTime=.48f;
            slideStart=pos;
            float shelfZ=pos.z>8?UpperPass-4:-4;
            slideEnd=V(pos.x,Rise(shelfZ)-.65f,shelfZ);
        }
        float bend=gust?64:phase>=WindWarning && phase<GustStart?Mathf.Lerp(6,48,(phase-WindWarning)/(GustStart-WindWarning)):6;
        for(int i=0;i<grasses.Length;i++) grasses[i].localRotation=Quaternion.Euler(-bend,0,0);
        float sweep=Mathf.Clamp01((phase-GustStart)/.9f);
        basket.localPosition=V(8.6f,.05f+.28f*Mathf.Sin(sweep*Mathf.PI),1-sweep*5);
        basket.gameObject.SetActive(phase<GustEnd+.7f);
        glider.localPosition=V(10+Mathf.Cos(elapsed*.2f)*7,4.8f,9+Mathf.Sin(elapsed*.2f)*5);
        glider.localRotation=Quaternion.Euler(0,-elapsed*.2f*Mathf.Rad2Deg,12);
        for(int i=0;i<pikas.Length;i++)
        {
            float peek=Mathf.Clamp01((Mathf.Sin(elapsed*1.2f+i*2)+.4f)*2);
            pikas[i].localPosition=(i==0?V(4.3f,.02f,2.3f):Stand(3.4f,26)+Vector3.up*.02f)+V(.4f*peek,-.43f*(1-peek),0);
        }
        bool hit=false;
        for(int i=0;i<rams.Length;i++)
        {
            bool active=stage>=i+1 && stage<3;
            if(rams[i].gameObject.activeSelf!=active) rams[i].gameObject.SetActive(active);
            float t=(elapsed+i*1.4f)%6;
            bool paw=t>=1.6f && t<3.1f, charge=t>=3.1f && t<3.95f;
            ramTracks[i].gameObject.SetActive(active && (paw || charge));
            if(ramSigns[i].gameObject.activeSelf!=active) ramSigns[i].gameObject.SetActive(active);
            ramSigns[i].Show(!paw && !charge);
            if(!active) continue;
            float run=charge?(t-3.1f)/.85f:t<3.1f?0:1-Mathf.InverseLerp(4.65f,5.95f,t);
            Vector3 origin=RamOrigins[i], target=origin+Vector3.right*(RamDistances[i]*run);
            rams[i].localPosition=target+Vector3.up*(paw?.09f*Mathf.Abs(Mathf.Sin(t*17)):0);
            rams[i].localRotation=Quaternion.Euler(0,t>=4.65f && t<5.95f?180:0,paw?-12:0);
            if(charge && carrying && (target-pos).sqrMagnitude<1.05f) hit=true;
        }
        return hit;
    }
}
