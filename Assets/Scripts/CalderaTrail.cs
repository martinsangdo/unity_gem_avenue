using UnityEngine;
using static DioramaMesh;

// Three linked courtyards. The same ring angles and vent footprints draw the
// warnings and decide hits, including the permanently open gap in the wave.
internal sealed class CalderaTrail : ExpeditionMap
{
    static readonly Color Ash=Ink("937A86"), Cool=Ink("A2C7BF"),
        Ember=Ink("FFAC54"), Gold=Ink("FFE6A0"), Dark=Ink("3C3348");
    // The north edge of the gangway remains near the arrival point. The canopy sits
    // down the south bank, clear of the first egg and the drake's demonstration lane.
    public static Vector3 FerryLanding=>V(-.5f,0,-2.65f);
    static readonly Vector3[] Nests={V(3,0,0),V(19,0,-1),V(104,3,-6)};
    static readonly Vector3[] Incubators={V(15,0,0),V(58,0,0),V(61,0,1.5f)};
    static readonly float[] WaitingStones={5f,12.8f,19.5f,30.3f,63.4f,75.2f};
    const float GapDegrees=32, GapHeading=195;
    const float WavePeriod=7.4f, StompTime=2.4f, WaveSpeed=3.6f, WaveLimit=9;
    readonly Transform[] chicks=new Transform[3], steam=new Transform[3],
        cracks=new Transform[3], salamanders=new Transform[3];
    readonly Transform shell, foot, wave, forecast, sunbird, tortoiseHead;
    readonly Transform[] sunWings=new Transform[2], tails=new Transform[3];
    readonly Vector3[] ventCenters={V(9,0,0),CalderaLandscape.TrailAt(82),CalderaLandscape.TrailAt(39)};
    readonly TrailSignal[] ventSigns=new TrailSignal[3];
    readonly TrailSignal gapSign;
    Vector3 waveCenter;
    readonly CalderaDrake drake;
    public int OpenWallMask=>drake.OpenMask;
    public void RestoreWalls(int mask)=>drake.Restore(mask);

    float elapsed;
    int currentStage=-1;

    public CalderaTrail(Material material,Transform root) : base(material,root)
    {
        var terrain=new DioramaMesh();
        CalderaLandscape.Build(material,root,terrain);
        drake=new CalderaDrake(material,root);
        for(int i=0;i<3;i++)
        {
            var nest=Incubators[i];
            terrain.Oval(nest+V(0,.035f,0),V(1.5f,.109f,1.5f),Cool,0,24);
            for(int k=0;k<8;k++)
            {
                float angle=k*Mathf.PI/4;
                var radial=V(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var setting=nest+radial*1.08f;
                StorybookStone.Build(terrain,setting+Vector3.up*.105f,V(.38f,.17f,.34f),Ink("637E84"));
                terrain.Oval(setting+Vector3.up*.24f,V(.284f,.16f,.26f),Gold,0,14);
                if(k%2==1)
                    StorybookPlants.Rosette(terrain,setting+radial*.29f+Vector3.up*.059f,
                        angle,.42f,Ink("308581"),Ink("A6E1BA"),5);
            }
            var hatch=Bird(false);
            for(int k=0;k<3;k++)
                hatch.Oval(V(2+k*.95f,-.22f,.1f),V(.22f,.04f,.16f),Gold,0,12);
            chicks[i]=hatch.Finish("Lit incubator and hatchling",material,root);
            chicks[i].localPosition=Incubators[i]+Vector3.up*.32f;
        }
        // Waiting stones before each crossing are outside the active strip.
        foreach(float x in WaitingStones)
            terrain.Oval(V(x,.009f,-1.25f),V(1.05f,.043f,.78f),Cool,0,18);
        for(int i=0;i<ventCenters.Length;i++)
        {
            ventSigns[i]=TrailSignal.Create("Steam crossing sign",material,root,ventCenters[i]+V(0,0,-2.2f));
            var fissures=new DioramaMesh();
            var vapor=new DioramaMesh();
            for(int j=-3;j<=3;j++)
            {
                var vent=ventCenters[i]+V(0,.025f,j*1.13f);
                terrain.Oval(vent,V(.84f,.036f,.54f),Dark,0,16);
                for(int side=-1;side<=1;side+=2)
                    StorybookStone.Build(terrain,vent+V(.18f*side,.003f,side*.44f),
                        V(.26f,.075f,.118f),Ink("645062"));
                fissures.Beam(V(-.58f,.10f,j*1.13f-.15f),V(.08f,.1f,j*1.13f+.14f),.07f,Ember);
                fissures.Beam(V(.08f,.1f,j*1.13f+.14f),V(.56f,.1f,j*1.13f),.07f,Gold);
                vapor.Oval(V(.1f*(j%2),.55f,j*1.13f),V(.50f,.56f,.42f),Gold,0,7);
            }
            cracks[i]=fissures.Finish("Glowing vent cracks",material,root);
            steam[i]=vapor.Finish("Vent steam",material,root);
            cracks[i].localPosition=steam[i].localPosition=ventCenters[i];
            var lizard=new DioramaMesh();
            Color skin=Ink("33857B"), spot=Ink("FFD283");
            lizard.Oval(V(0,.17f,0),V(.23f,.13f,.55f),skin);
            lizard.Oval(V(0,.20f,-.49f),V(.29f,.167f,.275f),skin);
            lizard.Oval(V(0,.127f,-.572f),V(.258f,.084f,.194f),spot);
            var tail=new DioramaMesh();
            tail.Sculpt(12,16,(j,a)=>{
                float t=j/15f;
                float width=j==0?0:.147f*(1-t*t);
                var point=V(.48f*t+.057f*Mathf.Sin(5*t)+width*Mathf.Cos(a),
                    -.093f*t-width*Mathf.Sin(a),1.1f*t);
                return (point,Color.Lerp(skin,spot,t*t*.75f));
            });
            tails[i]=tail.Finish("Salamander tail",material,root);
            for(int side=-1;side<=1;side+=2)
            {
                lizard.Oval(V(side*.17f,.294f,-.61f),V(.074f,.076f,.068f),Gold);
                AnimalArt.Eye(lizard,V(side*.18f,.308f,-.654f),V(side*.43f,0,-1),.052f);
                lizard.Oval(V(side*.226f,.218f,-.628f),V(.043f,.024f,.039f),Ink("FFAF86"));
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
            tails[i].SetParent(salamanders[i],false);
            tails[i].localPosition=V(0,.15f,.37f);
        }
        // Nest houses sit just beyond the cool walking surface. Their
        // shallow teal domes distinguish the two delivery stops from vents.
        Nursery(terrain,15f);
        Nursery(terrain,59f);
        terrain.Finish("Ember Caldera sanctuary",material,root);
        var tortoise=new DioramaMesh();
        Color hide=Ink("82A16D"),plate=Ink("805F58"),rim=Ink("493D4F");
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
            // Amber cores fade into cooled slate at the rim of the shell.
            Color scute=Color.Lerp(plate,Ash,.13f+.10f*Mathf.Sin(i*2+band));
            Color core=band==0?Gold:band==1?Ink("E08046"):Ink("BC7351");
            for(int k=0;k<4;k++)
            {
                Vector2 a=outline[k],b=outline[(k+1)%4];
                if((a-b).sqrMagnitude<.00001f) continue;
                Vector2 innerA=Vector2.Lerp(a,center,.09f),innerB=Vector2.Lerp(b,center,.09f);
                Vector3 va=Dome(a.x,a.y),vb=Dome(b.x,b.y);
                Vector3 ia=Dome(innerA.x,innerA.y),ib=Dome(innerB.x,innerB.y);
                tortoise.Face(va,vb,ia,rim); tortoise.Face(vb,ib,ia,rim);
                Vector3 a1=Vector3.Lerp(ia,crown,.58f),b1=Vector3.Lerp(ib,crown,.58f);
                tortoise.SmoothFace(ia,ib,a1,scute,scute,plate);
                tortoise.SmoothFace(ib,b1,a1,scute,plate,plate);
                tortoise.SmoothFace(a1,b1,crown,core,core,Color.Lerp(core,Gold,.42f));
            }
        }
        tortoise.Oval(V(0,.62f,-1.10f),V(.37f,.36f,.57f),hide);
        var face=new DioramaMesh();
        face.Oval(Vector3.zero,V(.473f,.359f,.463f),hide,0,22);
        face.Oval(V(0,-.127f,-.254f),V(.39f,.196f,.268f),Ink("DADE9A"));
        for(int side=-1;side<=1;side+=2)
        {
            AnimalArt.Eye(face,V(side*.318f,.112f,-.297f),V(side*.82f,0,-1),.094f);
            face.Oval(V(side*.373f,-.042f,-.228f),V(.081f,.044f,.061f),Ink("FFAC83"));
            face.Oval(V(side*.09f,-.063f,-.503f),V(.024f,.019f,.021f),Dark,0,8);
            tortoise.Oval(V(side*1.13f,.31f,.73f),V(.37f,.35f,.41f),hide);
        }
        tortoise.Oval(V(-1.12f,.29f,-.76f),V(.41f,.31f,.39f),hide);
        tortoise.Beam(V(0,.56f,.99f),V(.08f,.24f,1.55f),.15f,hide);
        shell=tortoise.Finish("Basalt tortoise",material,root);
        tortoiseHead=face.Finish("Tortoise gaze",material,shell);
        var paw=new DioramaMesh();
        paw.Oval(Vector3.zero,V(.45f,.34f,.43f),hide);
        for(int toe=-1;toe<=1;toe++)
            paw.Oval(V(toe*.19f,-.16f,-.31f),V(.09f,.095f,.15f),Ink("B7A785"));
        for(int k=-1;k<=1;k++)
            paw.Oval(V(k*.20f,.09f,-.386f+.05f*Mathf.Abs(k)),V(.105f,.106f,.058f),Gold,0,8);
        foot=paw.Finish("Stamping foot",material,shell);
        gapSign=TrailSignal.Create("Shockwave gap sign",material,root,Vector3.zero);
        gapSign.Show(true);
        forecast=Ring(material,root,true);
        wave=Ring(material,root,false);
        sunbird=Bird(true).Finish("Caldera sunbird",material,root);
        for(int i=0;i<2;i++)
        {
            int side=i*2-1;
            var wing=new DioramaMesh();
            wing.Oval(V(side*.57f,0,0),V(.74f,.13f,.34f),Gold,side*10);
            for(int j=0;j<5;j++)
            {
                var quill=V(side*(1.03f-j*.115f),.09f-j*.04f,-.08f-j*.132f);
                wing.Oval(quill,V(.48f,.069f,.137f),j%2==0?Ink("F17A46"):Ember,side*(14-j));
                wing.Oval(quill+V(-side*.23f,.071f,.044f),V(.28f,.065f,.127f),Gold,side*12,10);
            }
            sunWings[i]=wing.Finish("Sunbird wing",material,sunbird);
            sunWings[i].localPosition=V(side*.18f,.48f,0);
        }
        ShowProgress(0);
        Tick(0,Vector3.zero,0,false);
    }

    static void Nursery(DioramaMesh m,float x)
    {
        const float z=5.46f;
        var at=V(x,CalderaLandscape.Height(x,z),z);
        var clay=Ink("CF8463");var shell=Ink("FCE4B9");
        m.Rings(at,Vector3.one,new[]{-2f,.35f,.57f,1.45f,1.83f,2.05f},
            new[]{1.28f,1.24f,1.13f,1.11f,1.05f,.86f},24,clay);
        m.Oval(at+V(0,1.86f,0),V(1.38f,.16f,1.38f),Ink("347B80"),0,24);
        m.Rings(at,Vector3.one,new[]{1.9f,2.03f,2.22f,2.54f,2.71f,2.82f},
            new[]{1.32f,1.33f,1.17f,.83f,.57f,.16f},24,Ink("60B6AF"));
        m.DomeTiles(at+Vector3.up*1.98f,1.34f,.87f,Ink("44A59F"),shell);
        for(int j=0;j<12;j++)
        {
            float a=(j+.5f)*Mathf.PI/6;
            var ledge=at+V(Mathf.Cos(a)*1.24f,1.86f,Mathf.Sin(a)*1.24f);
            m.Oval(ledge,V(.145f,.158f,.145f),j%2==0?shell:Gold,0,10);
        }
        // The sunbird crest spreads across the view from either direction.
        // Both houses carry the egg, while the second has a pair of kiln flues.
        var bronze=Ink("AD503A");
        var glaze=Ink("235A64");
        var crown=at+Vector3.up*2.86f;
        m.Disc(crown,V(.41f,.09f,.41f),bronze,14);
        m.Disc(crown+Vector3.up*.09f,V(.37f,.047f,.37f),Gold,14);
        m.Rings(crown,Vector3.one,new[]{.1f,.18f,.35f,.59f,.81f,.95f,1f},
            new[]{.13f,.286f,.35f,.323f,.24f,.126f,0f},16,shell);
        m.Disc(crown+V(0,.36f,0),V(.366f,.045f,.366f),Ember,16);
        for(int side=-1;side<=1;side+=2)
        {
            for(int i=0;i<3;i++)
            {
                var root=crown+V(0,.14f,.22f*side);
                var tip=crown+V(0,1.01f-.34f*i,(1.24f-.105f*i)*side);
                m.Rings((root+tip)*.5f,V(.105f,(tip-root).magnitude*.5f,.18f),
                    new[]{-1f,-.43f,.2f,.77f,1f},new[]{.38f,1,.95f,.43f,0},8,
                    i==0?Gold:i==1?Ember:bronze,Quaternion.FromToRotation(Vector3.up,tip-root));
            }
            if(side>0 && x<20) continue;
            var stack=at+V(side*.81f,0,.68f);
            float height=side<0?3.22f:2.96f;
            m.Rings(stack,Vector3.one,new[]{1.89f,2.21f,height-.34f,height-.14f,height},
                new[]{.32f,.28f,.202f,.25f,.25f},12,bronze);
            m.Disc(stack+Vector3.up*(height-.19f),V(.278f,.061f,.278f),shell,12);
            m.Disc(stack+Vector3.up*height,V(.313f,.094f,.313f),glaze,12);
            m.Disc(stack+Vector3.up*(height+.096f),V(.218f,.012f,.218f),Dark,12);
        }
        m.SoftBox(at+V(0,.99f,-1.04f),V(.87f,1.01f,.22f),shell,.1f);
        m.Oval(at+V(0,1.44f,-1.04f),V(.44f,.32f,.12f),shell);
        m.Oval(at+V(0,1.16f,-1.14f),V(.33f,.48f,.12f),Dark,0,16);
        m.Oval(at+V(0,1.12f,-1.23f),V(.20f,.27f,.10f),Cool);
        for(int side=-1;side<=1;side+=2)
        {
            var ledge=at+V(side*1.11f,1.23f,0);
            m.Oval(ledge,V(.1f,.36f,.36f),shell);
            m.Oval(ledge+V(side*.08f,0,0),V(.07f,.28f,.28f),Dark);
            m.Oval(ledge+V(side*.12f,.04f,0),V(.055f,.17f,.17f),Cool);
            m.SoftBox(ledge+V(0,-.4f,0),V(.46f,.16f,.89f),shell,.074f);
            // Rounded shutters and a striped eyebrow frame the side windows.
            for(int edge=-1;edge<=1;edge+=2)
            {
                var shutter=ledge+V(-side*.064f,0,edge*.49f);
                m.SoftBox(shutter,V(.134f,.54f,.21f),glaze,.046f);
                m.Beam(shutter+V(0,-.12f,0),shutter+V(0,.12f,0),.075f,Ink("559F99"),6);
            }
            for(int stripe=-2;stripe<=2;stripe++)
            {
                var anchor=ledge+V(-side*.12f,.52f,stripe*.192f);
                m.Beam(anchor,anchor+V(side*.48f,-.15f,0),.108f,stripe%2==0?glaze:shell,8);
            }
        }
    }

    internal static DioramaMesh Bird(bool adult)
    {
        var m=new DioramaMesh();
        m.Oval(V(0,.44f,0),V(.37f,.39f,.45f),Ember);
        m.Oval(V(0,.77f,.27f),V(.3f,.283f,.271f),Gold);
        m.Oval(V(0,.75f,.51f),V(.11f,.08f,.14f),Ember);
        for(int side=-1;side<=1;side+=2)
        {
            AnimalArt.Eye(m,V(side*.178f,.815f,.478f),V(side*.65f,0,1),.064f);
            m.Oval(V(side*.223f,.713f,.436f),V(.061f,.029f,.038f),Ink("FF916A"),side*14);
            if(!adult) m.Oval(V(side*.315f,.47f,-.03f),V(.14f,.157f,.294f),Gold,side*16);
        }
        if(adult)
        {
            for(int side=-1;side<=1;side+=2)
            {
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
    public Vector3 Guide(Vector3 from,Vector3 target)
    {
        // Keep the main route as the discovery guide. Once the player chooses a
        // tube, point down its floor until it rejoins the broad ash courtyard.
        if(CalderaLandscape.Shortcut(from.x,out float lane,out _) &&
           Mathf.Abs(from.z-lane)<=1.65f &&
           Mathf.Abs(from.z-CalderaLandscape.TrailAt(from.x).z)>CalderaLandscape.HalfWidth)
        {
            bool upper=from.x>=76;
            bool east=target.x>from.x;
            if((drake.OpenMask & (upper?4:2))==0)
                east=from.x>(upper?96.5f:29.4f); // Turn back if the gate is still sealed.
            float exit=upper?(east?103:76):(east?56:24);
            float x=Mathf.MoveTowards(from.x,exit,1.15f);
            CalderaLandscape.Shortcut(x,out float z,out _);
            return V(x,CalderaLandscape.Height(x,z),z);
        }
        return Waypoint(from,target);
    }

    public static Vector3 Waypoint(Vector3 from,Vector3 target)
    {
        // Look a short distance around each bend in either direction. In the broad
        // encounter courts, aim directly at the egg or the approach to the next rise.
        bool east=target.x>from.x;
        // Lead by less than a metre on the sharper climbs so a half-stick
        // courier can follow the curve without cutting across the wall.
        bool bend=from.x>29 && from.x<57 || from.x>75 && from.x<103;
        float x=Mathf.MoveTowards(from.x,target.x,bend?.85f:2.5f);
        if(x==target.x) return target;
        if(x<30 && from.x<30)
            return target.x<30?target:V(30,0,0);
        if(!east && target.x>=56 && from.x<77 && from.x>63)
        {
            if(from.x>74.75f) return V(74.6f,0,-3.55f);
            return V(62.8f,0,-3.55f);
        }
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
            Vector3 next=from+V(stride.x,0,0);
            if(Walkable(next)) from=next;
            next=from+V(0,0,stride.z);
            if(Walkable(next)) from=next;
        }
        from.y=CalderaLandscape.Height(from.x,from.z);
        return from;
    }

    bool Walkable(Vector3 p)
    {
        if(p.x<CalderaLandscape.West || p.x>CalderaLandscape.East || drake.Blocks(p)) return false;
        if(Mathf.Abs(p.z-CalderaLandscape.TrailAt(p.x).z)<=CalderaLandscape.HalfWidth) return true;
        if(p.x>10 && p.x<20 && ScenicTrail.Distance(5,p.x,p.z)<1.55f) return true;
        return CalderaLandscape.Shortcut(p.x,out float lane,out _) && Mathf.Abs(p.z-lane)<1.6f;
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
            gapSign.gameObject.SetActive(stage==2);
            forecast.localPosition=wave.localPosition=waveCenter+Vector3.up*.14f;
        }
        elapsed+=dt;
        if(sunbird.gameObject.activeSelf)
        {
            float t=elapsed*.27f;
            sunbird.localPosition=V(96+9*Mathf.Cos(t),9+.5f*Mathf.Sin(2*t),-9+5*Mathf.Sin(t));
            sunbird.localRotation=Quaternion.LookRotation(V(-9*Mathf.Sin(t),Mathf.Cos(2*t),5*Mathf.Cos(t)))
                *Quaternion.Euler(0,0,12+6*Mathf.Cos(2*t));
            float beat=elapsed*8.4f;
            float lift=7+Mathf.Sin(beat)*(17+14*Mathf.Sin(elapsed*1.8f));
            for(int i=0;i<2;i++)
                sunWings[i].localRotation=Quaternion.Euler(6*Mathf.Cos(beat),0,(2*i-1)*lift);
        }

        for(int i=0;i<chicks.Length;i++)
        {
            float t=elapsed*2.7f+i*2.08f;
            float dip=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t)),6);
            chicks[i].localRotation=Quaternion.Euler(12*dip,18*Mathf.Cos(t*.63f),3*Mathf.Sin(t));
        }
        bool hit=drake.Tick(dt,pos,stage);
        for(int i=0;i<ventCenters.Length;i++)
        {
            bool active=stage==(i==0?0:i==1?2:1);
            float t=(elapsed+i*1.55f)%6.4f;
            bool warning=active && t>=2.4f && t<4.25f;
            bool erupting=active && t>=4.25f && t<5.45f;
            if(ventSigns[i].gameObject.activeSelf!=active) ventSigns[i].gameObject.SetActive(active);
            ventSigns[i].Show(!warning && !erupting);
            cracks[i].gameObject.SetActive(warning || erupting);
            steam[i].gameObject.SetActive(erupting);
            float retreat=active?Mathf.Clamp01((t-2.4f)/1.2f)*Mathf.Clamp01((6.4f-t)/.95f):0;
            salamanders[i].localPosition=ventCenters[i]+V(-.35f,.12f,Mathf.Lerp(-1.9f,-4.15f,retreat));
            // Turn while waiting at the edge of the plume, then face the
            // vent for the return. The root remains on its original path.
            float turn=active?Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.58f,5.43f,t))+
                1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.04f,.72f,t)):0;
            float scurry=Mathf.Sin(retreat*Mathf.PI*8);
            salamanders[i].localRotation=Quaternion.Euler(0,turn*180+scurry*7,scurry*3);
            tails[i].localRotation=Quaternion.Euler(0,7*Mathf.Sin(elapsed*2.3f+i)-22*scurry,0);
            if(erupting)
            {
                steam[i].localScale=V(1,1+.24f*Mathf.Sin(t*12),1);
                hit|=Mathf.Abs(pos.x-ventCenters[i].x)<.78f && Mathf.Abs(pos.z-ventCenters[i].z)<4;
            }
        }
        bool awake=stage==2;
        float cycle=elapsed%WavePeriod;
        float radius=(cycle-StompTime)*WaveSpeed;
        bool announcing=awake && cycle<StompTime;
        bool sweeping=awake && radius>=.4f && radius<=WaveLimit;
        if(awake) gapSign.Show(cycle>=StompTime+WaveLimit/WaveSpeed || cycle<.4f);
        forecast.gameObject.SetActive(announcing);
        wave.gameObject.SetActive(sweeping);
        float raise=announcing?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.15f,1.35f,cycle)):0;
        float settle=awake && cycle>=StompTime?Mathf.Exp(-6*(cycle-StompTime)):0;
        // Show the claws on the wind-up and compress the foot on impact.
        foot.localPosition=V(1.12f,.3f-.06f*settle+(announcing?Mathf.Clamp01(cycle)*.75f:0),-.82f);
        foot.localRotation=Quaternion.Euler(26*raise,0,0);
        foot.localScale=V(1+.15f*settle,1-.19f*settle,1+.12f*settle);
        tortoiseHead.localPosition=V(0,.725f+.12f*raise-.092f*settle+.016f*Mathf.Sin(elapsed*2),-1.54f);
        tortoiseHead.localRotation=Quaternion.Euler(7*raise-8*settle,13*Mathf.Sin(elapsed*.95f)*(1-raise),0);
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
        if(!carrying && stage==0) return "Watch the drake crack the wall. Find the ember egg.";
        if(!carrying && stage==2) return "Look for cracks below the rim. Open the gate before taking the egg.";
        if(!carrying) return "Find the ember egg beside the trail.";
        return stage switch
        {
            0=>"Wait on cool stone. Cross after the steam fades.",
            1=>"Stand by the cracked wall, then dodge sideways. Or follow the ash trail.",
            _=>"Take the open gate or the ash trail. Find the gap in the stomp."
        };
    }
}
