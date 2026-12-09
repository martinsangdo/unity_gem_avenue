using UnityEngine;
using static DioramaMesh;

// Three linked courtyards. The same ring angles and vent footprints draw the
// warnings and decide hits, including the permanently open gap in the wave.
internal sealed class CalderaTrail : ExpeditionMap
{
    static readonly Color Rock=Ink("514758"), Ash=Ink("937A86"), Cool=Ink("A2C7BF"),
        Ember=Ink("FFAC54"), Gold=Ink("FFE6A0"), Dark=Ink("3C3348"), Green=Ink("64BC9B");
    static readonly Vector3[] Nests={V(3,0,0),V(19,0,-1),V(35,0,-1)};
    static readonly Vector3[] Incubators={V(15,0,0),V(31,0,0),V(48,0,0)};
    static readonly float[] WaitingStones={5f,12.8f,19.5f,30.3f,35.4f,47.2f};
    const float HalfWidth=3.9f, GapDegrees=32, GapHeading=195;
    const float WavePeriod=7.4f, StompTime=2.4f, WaveSpeed=3.6f, WaveLimit=9;
    readonly Transform[] chicks=new Transform[3], steam=new Transform[2],
        cracks=new Transform[2], salamanders=new Transform[2];
    readonly Transform shell, foot, wave, forecast, sunbird;
    readonly Vector3[] ventCenters={V(9,0,0),V(44,0,0)};
    readonly TrailSignal[] ventSigns=new TrailSignal[2];
    readonly TrailSignal gapSign;
    Vector3 waveCenter;
    float elapsed;
    int currentStage=-1;

    public CalderaTrail(Material material,Transform root) : base(material,root)
    {
        var terrain=new DioramaMesh();
        terrain.Block(V(24,-1.58f,0),V(160,.5f,110),Ink("B56659"));
        terrain.Block(V(24,-.57f,0),V(55,1.05f,HalfWidth*2+.8f),Rock);
        terrain.Block(V(24,-.05f,0),V(55,.1f,HalfWidth*2+.8f),Ash);
        for(int i=0;i<3;i++)
        {
            float x=Incubators[i].x;
            terrain.Disc(V(x,.07f,0),V(1.5f,.07f,1.5f),Cool);
            for(int k=0;k<8;k++)
            {
                float angle=k*Mathf.PI/4;
                terrain.Oval(V(x+1.05f*Mathf.Cos(angle),.24f,1.05f*Mathf.Sin(angle)),V(.3f,.18f,.27f),Gold,0,8);
            }
            var hatch=Bird(false);
            for(int k=0;k<3;k++)
                hatch.Disc(V(2+k*.95f,-.22f,.1f),V(.22f,.04f,.16f),Gold,8);
            chicks[i]=hatch.Finish("Lit incubator and hatchling",material,root);
            chicks[i].localPosition=Incubators[i]+Vector3.up*.32f;
        }
        // Basalt columns and ash orchard mark the trail edges without hiding crossings.
        for(int i=0;i<24;i++)
        {
            float x=-3+i*2.35f;
            int side=i%2==0?1:-1;
            float height=.55f+(i%5)*.25f;
            terrain.Disc(V(x,-.45f,side*(5.4f+i%3)),V(.92f,height,.88f),Rock,6);
            if(i<7)
            {
                var trunk=V(x,height-.4f,side*(5.4f+i%3));
                terrain.Beam(trunk,trunk+V(0,1,0),.12f,Dark);
                terrain.Oval(trunk+V(0,1.05f,0),V(.72f,.62f,.64f),Ink("CB7757"),0,8);
            }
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
            lizard.Oval(V(0,.18f,0),V(.26f,.19f,.56f),Green);
            lizard.Oval(V(0,.24f,-.48f),V(.26f,.21f,.24f),Green);
            lizard.Beam(V(0,.15f,.38f),V(.24f,.11f,.99f),.11f,Green);
            for(int side=-1;side<=1;side+=2)
            {
                lizard.Oval(V(side*.15f,.37f,-.57f),V(.045f,.05f,.05f),Dark);
                for(int leg=0;leg<2;leg++)
                    lizard.Beam(V(side*.14f,.16f,leg*.48f-.22f),V(side*.42f,.07f,leg*.48f-.35f),.075f,Green);
            }
            salamanders[i]=lizard.Finish("Ash salamander",material,root);
        }
        terrain.Finish("Ember Caldera sanctuary",material,root);
        var tortoise=new DioramaMesh();
        tortoise.Oval(V(0,.88f,0),V(1.75f,.94f,1.23f),Rock,0,12);
        tortoise.Disc(V(0,1.7f,0),V(.74f,.10f,.54f),Ash,6);
        tortoise.Oval(V(0,.64f,-1.32f),V(.58f,.47f,.63f),Green);
        for(int side=-1;side<=1;side+=2)
        {
            tortoise.Oval(V(side*.37f,.83f,-1.67f),Vector3.one*.10f,Dark);
            tortoise.Oval(V(side*1.15f,.29f,.75f),V(.41f,.30f,.39f),Green);
        }
        tortoise.Oval(V(-1.12f,.29f,-.76f),V(.41f,.31f,.39f),Green);
        shell=tortoise.Finish("Basalt tortoise",material,root);
        var paw=new DioramaMesh();
        paw.Oval(Vector3.zero,V(.45f,.34f,.43f),Green);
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

    public override Vector3 Pickup(int stage)=>Nests[Mathf.Clamp(stage,0,2)];
    public override Vector3 Goal(int stage)=>Incubators[Mathf.Clamp(stage,0,2)];
    public override Vector3 Move(Vector3 from,Vector3 delta)
    {
        Vector3 next=from+delta;
        return V(Mathf.Clamp(next.x,-3,51),0,Mathf.Clamp(next.z,-HalfWidth,HalfWidth));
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
            waveCenter=V(stage<2?25f:40.5f,0,4.75f);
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
            sunbird.localPosition=V(25+22*Mathf.Cos(t),3.2f+.5f*Mathf.Sin(2*t),1.4f*Mathf.Sin(t));
            sunbird.localRotation=Quaternion.LookRotation(V(-22*Mathf.Sin(t),0,1.4f*Mathf.Cos(t)));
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
        if(!carrying || !hit) return false;
        foreach(float x in WaitingStones)
        {
            float dx=(pos.x-x)/1.05f, dz=(pos.z+1.25f)/.78f;
            if(dx*dx+dz*dz<=1) return false;
        }
        return true;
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
