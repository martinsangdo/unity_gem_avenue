using UnityEngine;
using static DioramaMesh;

// Three linked courtyards. The same ring angles and vent footprints draw the
// warnings and decide hits, including the permanently open gap in the wave.
internal sealed class CalderaTrail : ExpeditionMap
{
    static readonly Color Ash=Ink("937A86"), Cool=Ink("A2C7BF"),
        Ember=Ink("FFAC54"), Gold=Ink("FFE6A0"), Dark=Ink("3C3348");
    static readonly Vector3[] Nests={V(3,0,0),V(19,0,-1),V(63,0,-1)};
    static readonly Vector3[] Incubators={V(15,0,0),V(58,0,0),V(106,3,-6)};
    static readonly float[] WaitingStones={5f,12.8f,19.5f,30.3f,63.4f,75.2f};
    const float GapDegrees=32, GapHeading=195;
    const float WavePeriod=7.4f, StompTime=2.4f, WaveSpeed=3.6f, WaveLimit=9;
    readonly Transform[] chicks=new Transform[3], steam=new Transform[2],
        cracks=new Transform[2], salamanders=new Transform[2];
    readonly Transform shell, foot, wave, forecast, sunbird;
    readonly Vector3[] ventCenters={V(9,0,0),V(72,0,0)};
    readonly TrailSignal[] ventSigns=new TrailSignal[2];
    readonly TrailSignal gapSign;
    Vector3 waveCenter;
    float elapsed;
    int currentStage=-1;

    public CalderaTrail(Material material,Transform root) : base(material,root)
    {
        var terrain=new DioramaMesh();
        CalderaLandscape.Build(material,root,terrain);
        for(int i=0;i<3;i++)
        {
            var nest=Incubators[i];
            terrain.Disc(nest+V(0,.07f,0),V(1.5f,.07f,1.5f),Cool);
            for(int k=0;k<8;k++)
            {
                float angle=k*Mathf.PI/4;
                terrain.Oval(nest+V(1.05f*Mathf.Cos(angle),.24f,1.05f*Mathf.Sin(angle)),V(.3f,.18f,.27f),Gold,0,8);
            }
            var hatch=Bird(false);
            for(int k=0;k<3;k++)
                hatch.Disc(V(2+k*.95f,-.22f,.1f),V(.22f,.04f,.16f),Gold,8);
            chicks[i]=hatch.Finish("Lit incubator and hatchling",material,root);
            chicks[i].localPosition=Incubators[i]+Vector3.up*.32f;
        }
        // Waiting stones before each crossing are outside the active strip.
        foreach(float x in WaitingStones)
            terrain.Disc(V(x,.024f,-1.25f),V(1.05f,.025f,.78f),Cool,10);
        for(int i=0;i<ventCenters.Length;i++)
        {
            ventSigns[i]=TrailSignal.Create("Steam crossing sign",material,root,ventCenters[i]+V(0,0,-2.2f));
            var fissures=new DioramaMesh();
            var vapor=new DioramaMesh();
            for(int j=-3;j<=3;j++)
            {
                terrain.Disc(ventCenters[i]+V(0,.025f,j*1.13f),V(.84f,.025f,.54f),Dark,9);
                fissures.Beam(V(-.58f,.10f,j*1.13f-.15f),V(.08f,.1f,j*1.13f+.14f),.07f,Ember);
                fissures.Beam(V(.08f,.1f,j*1.13f+.14f),V(.56f,.1f,j*1.13f),.07f,Gold);
                vapor.Oval(V(.1f*(j%2),.55f,j*1.13f),V(.50f,.56f,.42f),Gold,0,7);
            }
            cracks[i]=fissures.Finish("Glowing vent cracks",material,root);
            steam[i]=vapor.Finish("Vent steam",material,root);
            cracks[i].localPosition=steam[i].localPosition=ventCenters[i];
            var lizard=new DioramaMesh();
            Color skin=Ink("466154"), spot=Ink("DFC375");
            lizard.Oval(V(0,.17f,0),V(.23f,.13f,.55f),skin);
            lizard.Oval(V(0,.20f,-.49f),V(.27f,.15f,.26f),skin);
            lizard.Beam(V(0,.15f,.40f),V(.16f,.10f,.83f),.13f,skin);
            lizard.Beam(V(.16f,.10f,.83f),V(.40f,.07f,1.18f),.075f,skin);
            lizard.Beam(V(.40f,.07f,1.18f),V(.48f,.05f,1.47f),.037f,skin);
            for(int side=-1;side<=1;side+=2)
            {
                lizard.Oval(V(side*.17f,.28f,-.59f),V(.052f,.048f,.055f),Gold);
                lizard.Oval(V(side*.17f,.30f,-.62f),V(.029f,.030f,.03f),Dark);
                for(int stripe=0;stripe<4;stripe++)
                    lizard.Oval(V(side*(.12f+.015f*Mathf.Sin(stripe)),.268f,-.32f+stripe*.19f),V(.061f,.032f,.082f),spot,0,8);
                for(int leg=0;leg<2;leg++)
                {
                    float z=leg*.58f-.31f;
                    Vector3 knee=V(side*.35f,.10f,z-.06f),palm=V(side*.43f,.045f,z+.11f);
                    lizard.Beam(V(side*.13f,.15f,z),knee,.070f,skin);
                    lizard.Beam(knee,palm,.048f,skin);
                    for(int toe=-1;toe<=1;toe++)
                        lizard.Beam(palm,palm+V(side*(.11f+.02f*toe),0,toe*.063f),.017f,spot,5);
                }
            }
            salamanders[i]=lizard.Finish("Ash salamander",material,root);
        }
        terrain.Finish("Ember Caldera sanctuary",material,root);
        var tortoise=new DioramaMesh();
        Color hide=Ink("797E63"),plate=Ink("625D55"),rim=Ink("383E42");
        tortoise.Oval(V(0,.63f,.02f),V(1.58f,.46f,1.20f),rim,0,18);
        // Fitted shell plates follow one dome. Their beveled edges read like cooled basalt.
        Vector3 Dome(float x,float z)=>V(1.68f*x,.58f+1.06f*Mathf.Sqrt(Mathf.Max(0,1-x*x-z*z)),1.28f*z);
        for(int band=0;band<3;band++)
        for(int i=0;i<12;i++)
        {
            float t0=i*Mathf.PI/6,t1=(i+1)*Mathf.PI/6;
            float r0=band==0?0:band==1?.36f:.70f,r1=band==0?.36f:band==1?.70f:1;
            Vector2 uv(float t,float r)=>new Vector2(Mathf.Cos(t)*r,Mathf.Sin(t)*r);
            Vector2[] outline={uv(t0,r0),uv(t1,r0),uv(t1,r1),uv(t0,r1)};
            Vector2 center=uv((t0+t1)*.5f,(r0+r1)*.5f);
            Vector3 crown=Dome(center.x,center.y)+Vector3.up*.045f;
            Color scute=Color.Lerp(plate,Ash,.13f+.10f*Mathf.Sin(i*2+band));
            for(int k=0;k<4;k++)
            {
                Vector2 a=outline[k],b=outline[(k+1)%4];
                if((a-b).sqrMagnitude<.00001f) continue;
                Vector2 innerA=Vector2.Lerp(a,center,.09f),innerB=Vector2.Lerp(b,center,.09f);
                Vector3 va=Dome(a.x,a.y),vb=Dome(b.x,b.y);
                Vector3 ia=Dome(innerA.x,innerA.y),ib=Dome(innerB.x,innerB.y);
                tortoise.Face(va,vb,ia,rim); tortoise.Face(vb,ib,ia,rim);
                tortoise.Face(ia,ib,crown,scute);
            }
        }
        tortoise.Oval(V(0,.62f,-1.10f),V(.37f,.36f,.57f),hide);
        tortoise.Oval(V(0,.72f,-1.54f),V(.44f,.32f,.42f),hide);
        tortoise.Oval(V(0,.60f,-1.79f),V(.33f,.15f,.25f),Ink("9B977D"));
        for(int side=-1;side<=1;side+=2)
        {
            tortoise.Oval(V(side*.35f,.82f,-1.73f),Vector3.one*.083f,Gold);
            tortoise.Oval(V(side*.387f,.83f,-1.77f),Vector3.one*.052f,Dark);
            tortoise.Oval(V(side*1.13f,.31f,.73f),V(.37f,.35f,.41f),hide);
        }
        tortoise.Oval(V(-1.12f,.29f,-.76f),V(.41f,.31f,.39f),hide);
        tortoise.Beam(V(0,.56f,.99f),V(.08f,.24f,1.55f),.15f,hide);
        shell=tortoise.Finish("Basalt tortoise",material,root);
        var paw=new DioramaMesh();
        paw.Oval(Vector3.zero,V(.45f,.34f,.43f),hide);
        for(int toe=-1;toe<=1;toe++)
            paw.Oval(V(toe*.19f,-.16f,-.31f),V(.09f,.095f,.15f),Ink("B7A785"));
        foot=paw.Finish("Stamping foot",material,shell);
        gapSign=TrailSignal.Create("Shockwave gap sign",material,root,Vector3.zero);
        gapSign.Show(true);
        forecast=Ring(material,root,true);
        wave=Ring(material,root,false);
        sunbird=Bird(true).Finish("Caldera sunbird",material,root);
        ShowProgress(0);
        Tick(0,Vector3.zero,0,false);
    }

    static DioramaMesh Bird(bool adult)
    {
        var m=new DioramaMesh();
        m.Oval(V(0,.44f,0),V(.37f,.39f,.45f),Ember);
        m.Oval(V(0,.77f,.27f),V(.26f,.25f,.24f),Gold);
        m.Oval(V(0,.75f,.51f),V(.11f,.08f,.14f),Ember);
        for(int side=-1;side<=1;side+=2)
        {
            m.Oval(V(side*.16f,.81f,.43f),Vector3.one*.041f,Dark);
            m.Oval(V(side*(adult?.71f:.31f),.47f,-.03f),
                V(adult?.78f:.14f,.12f,.31f),Gold,side*(adult?16:0));
        }
        if(adult)
        {
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<4;i++)
                    m.Oval(V(side*(1.22f-i*.13f),.51f-i*.045f,-.11f-i*.15f),
                        V(.43f,.053f,.12f),i%2==0?Ember:Gold,side*(13-i));
                m.Beam(V(side*.12f,.38f,-.31f),V(side*.30f,.18f,-1.32f),.10f,Ember);
                m.Oval(V(side*.30f,.15f,-1.40f),V(.13f,.065f,.32f),Gold,side*9);
            }
            m.Beam(V(0,.76f,.47f),V(0,.71f,.81f),.075f,Dark);
        }
        else
        {
            for(int side=-1;side<=1;side+=2)
                m.Oval(V(side*.14f,.075f,.13f),V(.11f,.06f,.18f),Ember);
            m.Oval(V(.035f,.99f,.22f),V(.07f,.11f,.08f),Ember,18);
        }
        return m;
    }

    static float Bearing(float degrees)=>degrees*Mathf.Deg2Rad;
    static Vector3 Radial(float angle)=>V(Mathf.Sin(Bearing(angle)),0,Mathf.Cos(Bearing(angle)));

    static Transform Ring(Material material,Transform root,bool preview)
    {
        var mesh=new DioramaMesh();
        int layers=preview?2:1;
        for(int band=0;band<layers;band++)
        {
            float radius=preview?4+band*3:1;
            const int segments=40;
            float span=360-2*GapDegrees;
            for(int i=0;i<segments;i++)
            {
                if(preview && i%2==1) continue;
                float angle=GapHeading+GapDegrees+span*i/segments;
                // Build arcs as short flat tiles. Scaling the wave in X/Z keeps its height fixed.
                Vector3 start=Radial(angle)*radius, end=Radial(angle+span/segments)*radius;
                mesh.Block((start+end)*.5f,V(preview?.15f:.10f,.055f,(start-end).magnitude*1.03f),
                    preview?Gold:Ember,Quaternion.LookRotation(end-start));
            }
        }
        return mesh.Finish(preview?"Broken ring warning":"Basalt shockwave",material,root);
    }

    static bool OnWaitingStone(Vector3 position)
    {
        foreach(float x in WaitingStones)
        {
            float dx=(position.x-x)/1.05f, dz=(position.z+1.25f)/.78f;
            if(dx*dx+dz*dz<=1) return true;
        }
        return false;
    }

    public override bool IsChaseSheltered(Vector3 position,int stage)
    {
        if(OnWaitingStone(position)) return true;
        // The rock walls at each bend shelter the courier from a diving drake.
        if(position.x>=30 && position.x<=35 || position.x>=40 && position.x<=51 ||
           position.x>=55 && position.x<=59 || position.x>=75 && position.x<=81 ||
           position.x>=86 && position.x<=98 || position.x>=102) return true;
        if(stage!=1 && Mathf.Abs(position.x-ventCenters[stage==0?0:1].x)<=2) return true;
        if(stage==0) return false;
        Vector3 gap=waveCenter+Radial(GapHeading)*6;
        return new Vector2(position.x-gap.x,position.z-gap.z).sqrMagnitude<=2.5f*2.5f;
    }

    public override Vector3 Pickup(int stage)=>Nests[Mathf.Clamp(stage,0,2)];
    public override Vector3 Goal(int stage)=>Incubators[Mathf.Clamp(stage,0,2)];
    public static Vector3 Waypoint(Vector3 from,Vector3 target)
    {
        // Look a short distance around each bend in either direction. In the broad
        // encounter courts, aim directly at the egg or the approach to the next rise.
        bool east=target.x>from.x;
        float x=Mathf.MoveTowards(from.x,target.x,2.5f);
        if(x==target.x) return target;
        if(x<30 && from.x<30)
            return target.x<30?target:V(30,0,0);
        if(x>56 && x<76 && from.x>=56 && from.x<=76)
            return target.x>=56 && target.x<=76?target:V(east?76:56,0,0);
        return CalderaLandscape.TrailAt(x);
    }

    public override Vector3 Move(Vector3 from,Vector3 delta)
    {
        int steps=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/.3f));
        Vector3 stride=delta/steps;
        for(int i=0;i<steps;i++)
        {
            float x=Mathf.Clamp(from.x+stride.x,CalderaLandscape.West,CalderaLandscape.East);
            float z=from.z+stride.z;
            float center=CalderaLandscape.TrailAt(x).z;
            if(Mathf.Abs(z-center)<=CalderaLandscape.HalfWidth) from=V(x,0,z);
            else
            {
                if(Mathf.Abs(from.z-center)<=CalderaLandscape.HalfWidth) from.x=x;
                center=CalderaLandscape.TrailAt(from.x).z;
                from.z=Mathf.Clamp(z,center-CalderaLandscape.HalfWidth,center+CalderaLandscape.HalfWidth);
            }
        }
        from.y=CalderaLandscape.Height(from.x,from.z);
        return from;
    }

    public override void ShowProgress(int count)
    {
        for(int i=0;i<chicks.Length;i++) chicks[i].gameObject.SetActive(i<count);
        sunbird.gameObject.SetActive(count>=3);
    }

    public override bool Tick(float dt,Vector3 pos,int stage,bool carrying)
    {
        if(stage!=currentStage)
        {
            elapsed=0;
            currentStage=stage;
            waveCenter=V(stage<2?25f:68.5f,0,4.75f);
            shell.localPosition=waveCenter;
            // Anchor the footsteps inside the actual angular opening on the walkable trail.
            gapSign.transform.localPosition=waveCenter+Radial(GapHeading)*6+Vector3.up*1.2f;
            gapSign.gameObject.SetActive(stage==1 || stage==2);
            forecast.localPosition=wave.localPosition=waveCenter+Vector3.up*.14f;
        }
        elapsed+=dt;
        if(sunbird.gameObject.activeSelf)
        {
            float t=elapsed*.27f;
            sunbird.localPosition=V(96+9*Mathf.Cos(t),9+.5f*Mathf.Sin(2*t),-9+5*Mathf.Sin(t));
            sunbird.localRotation=Quaternion.LookRotation(V(-9*Mathf.Sin(t),0,5*Mathf.Cos(t)));
        }

        bool hit=false;
        for(int i=0;i<2;i++)
        {
            bool active=stage==(i==0?0:2);
            float t=(elapsed+i*1.55f)%6.4f;
            bool warning=active && t>=2.4f && t<4.25f;
            bool erupting=active && t>=4.25f && t<5.45f;
            if(ventSigns[i].gameObject.activeSelf!=active) ventSigns[i].gameObject.SetActive(active);
            // The last vent overlaps the shockwave. A walk cue here requires both to be clear.
            float wavePhase=elapsed%WavePeriod;
            bool waveClear=i==0 || wavePhase>StompTime+WaveLimit/WaveSpeed;
            ventSigns[i].Show(!warning && !erupting && waveClear);
            cracks[i].gameObject.SetActive(warning || erupting);
            steam[i].gameObject.SetActive(erupting);
            float retreat=active?Mathf.Clamp01((t-2.4f)/1.2f)*Mathf.Clamp01((6.4f-t)/.95f):0;
            salamanders[i].localPosition=ventCenters[i]+V(-.35f,.12f,Mathf.Lerp(-1.9f,-4.15f,retreat));
            if(erupting)
            {
                steam[i].localScale=V(1,1+.24f*Mathf.Sin(t*12),1);
                hit|=Mathf.Abs(pos.x-ventCenters[i].x)<.8f;
            }
        }
        bool awake=stage==1 || stage==2;
        float cycle=elapsed%WavePeriod;
        float radius=(cycle-StompTime)*WaveSpeed;
        bool announcing=awake && cycle<StompTime;
        bool sweeping=awake && radius>=.4f && radius<=WaveLimit;
        forecast.gameObject.SetActive(announcing);
        wave.gameObject.SetActive(sweeping);
        foot.localPosition=V(1.12f,.3f+(announcing?Mathf.Clamp01(cycle)*.75f:0),-.82f);
        if(sweeping)
        {
            wave.localScale=V(radius,1,radius);
            Vector3 offset=pos-waveCenter;
            float angle=Mathf.Atan2(offset.x,offset.z)*Mathf.Rad2Deg;
            hit|=Mathf.Abs(new Vector2(offset.x,offset.z).magnitude-radius)<.10f+.05f*radius
                  && Mathf.Abs(Mathf.DeltaAngle(angle,GapHeading))>GapDegrees;
        }
        return carrying && hit && !OnWaitingStone(pos);
    }

    public override string Hint(int stage,bool carrying)
    {
        if(stage>=3) return "The sunbird is awake! Follow it back to the ferry.";
        if(!carrying) return "Find the ember egg beside the trail.";
        return stage switch
        {
            0=>"Wait on cool stone. Cross after the steam fades.",
            1=>"Watch the raised foot. Walk through the gap in the ring.",
            _=>"Find the ring's gap, then cross when the salamander returns."
        };
    }
}
