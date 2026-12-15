using UnityEngine;
using static DioramaMesh;

internal sealed partial class DiscoveryTrail
{
    Transform salamander,moths,flowers,petals,ripples,upperFloor,fallenStone,drip;
    readonly Transform[] spots=new Transform[5];
    readonly Transform[] orchestra=new Transform[3];
    TrailSignal caveSign;
    AudioSource instruments;
    public void StopInstruments() { if(instruments) instruments.Stop(); }
    AudioClip[] notes;
    float lastPlayed=-10,rollStart=-10;
    readonly float[] beat={-10,-10,-10};
    bool upperOpen;

    Transform salamanderBody,salamanderTail;
    readonly Transform[] salamanderLegs=new Transform[4];
    MothPose fluttering;
    sealed class MothPose
    {
        public readonly Transform[] wings=new Transform[10];
        public void Animate(float t)
        {
            for(int i=0;i<5;i++)
            {
                float phase=(16+i)*t+i*2;
                float beat=24+37*Mathf.Sin(phase);
                float sweep=14*Mathf.Cos(phase);
                wings[i*2].localRotation=Quaternion.Euler(0,-sweep,-beat);
                wings[i*2+1].localRotation=Quaternion.Euler(0,sweep,beat);
            }
        }
    }
    Transform CreateMoths(out MothPose pose)
    {
        pose=new MothPose();
        var swarm=new GameObject("Gathering moths").transform;
        swarm.SetParent(root,false);
        var bodies=new DioramaMesh();
        for(int i=0;i<5;i++)
        {
            Vector3 p=V(Mathf.Sin(i*2.4f)*1.4f,1.2f+i%3*.45f,Mathf.Cos(i*2.4f)*1.15f);
            bodies.Oval(p,V(.069f,.071f,.161f),Ink("D19869"),0,10);
            bodies.Oval(p+V(0,.01f,.13f),Vector3.one*.078f,Ink("FFCF75"));
            for(int s=-1;s<=1;s+=2)
            {
                var wing=new DioramaMesh();
                wing.Oval(V(s*.143f,0,.054f),V(.172f,.033f,.105f),Ink("FFF5AB"));
                wing.Oval(V(s*.112f,0,-.062f),V(.11f,.032f,.087f),Ink("FBAE71"));
                wing.Oval(V(s*.21f,0,.083f),V(.056f,.041f,.049f),Ink("AC5682"),0,8);
                wing.Oval(V(s*.208f,0,.082f),V(.029f,.049f,.026f),Ink("FFF9CC"),0,8);
                wing.Oval(V(s*.154f,0,-.166f),V(.035f,.023f,.128f),Ink("FFC879"),0,8);
                var joint=wing.Finish("Moon wing",material,swarm);
                pose.wings[2*i+(s+1)/2]=joint;
                joint.localPosition=p;
                bodies.Oval(p+V(s*.074f,.105f,.21f),Vector3.one*.021f,Color.white,0,8);
                bodies.Beam(p+V(0,.035f,.13f),p+V(s*.074f,.105f,.21f),.012f,Ink("FFF5AB"),6);
            }
        }
        bodies.Finish("Moth bodies",material,swarm);
        return swarm;
    }

    void BuildCave()
    {
        finds[0]=P(-16,12);finds[1]=P(0,27);finds[2]=P(16,12);
        Pathway(2.5f,P(-2,-.5f),P(2,-.5f));
        Pathway(1.8f,P(0,0),P(-6,3),P(-10.5f,7.5f),P(-12,11),P(-10,12),P(-7,10),P(-4,6),P(0,0));
        Pathway(1.7f,P(-7,10),P(-5.8f,15.5f),P(0,20),P(4.4f,16),P(6.2f,10));
        Pathway(1.65f,P(0,0),P(4,5),P(6.2f,10),P(10,12),P(12.3f,8.4f),P(8.5f,4),P(0,0));
        Pathway(1.35f,P(4.4f,16),P(8.7f,16),P(10,12));
        Pathway(1.8f,P(-12,11),P(-16,8),finds[0],P(-13,15));
        Pathway(1.8f,P(0,20),P(-4,24),finds[1],P(4,24),P(0,20));
        Pathway(1.8f,P(12.3f,8.4f),P(16,8),finds[2],P(12,15),P(10,12));
        CutThrough(P(-12,11),finds[0]);
        CutThrough(P(0,20),finds[1]);
        CutThrough(P(12.3f,8.4f),finds[2]);
        var stage=V(0,.055f,-.8f);
        scenery.Rings(stage,V(3.15f,1,1.55f),new[]{-.06f,-.03f,.02f,.047f,.055f},
            new[]{.985f,1,1,.985f,.96f},48,Ink("9B849A"));
        for(int i=0;i<26;i++)
        {
            float a=i*2*Mathf.PI/26;
            var dot=stage+V(2.91f*Mathf.Cos(a),.055f,1.41f*Mathf.Sin(a));
            scenery.Oval(dot,V(.103f,.03f,.092f),i%2==0?Ink("EEC7AC"):Ink("E1BDE6"),0,9);
        }
        Arch(scenery,P(0,-2.9f),3.55f,5.35f,.49f,Ink("877F96"));
        MoonOrgan(stage);
        for(int i=0;i<20;i++)
        {
            float a=i*.31f+.061f*Mathf.Sin(i*4.7f);
            float retreat=2.4f*(1+Mathf.Cos(i*2.7f));
            Vector3 p=P((19+retreat)*Mathf.Cos(a),10+(15+retreat)*Mathf.Sin(a));
            // Leave the entrance open when looking past the stage from behind.
            if(p.z<0 && Mathf.Abs(p.x)<6 || i%5==2 || ScenicTrail.Distance(8,p.x,p.z)<4 || Edge(p)<2.6f) continue;
            float h=4.6f+1.75f*Mathf.Sin(a*5+.3f);
            var foot=p-Vector3.up*1.52f;
            // Mineral curtains flare into a rippled base under a polished cap.
            var violet=Ink(i%2==0?"554871":"70608B");
            var lilac=Ink("AD94C8");
            scenery.Sculpt(22,13,(row,angle)=>{
                float t=row/12f;
                float fold=Mathf.Sin(5*angle+1.3f*t+a)*.095f;
                float r=(1-.58f*t+fold)*Mathf.Sqrt(1-t*t);
                if(row==0) r=0;
                var local=V(2*r*Mathf.Cos(angle)+.56f*t*Mathf.Sin(a),h*t,1.65f*r*Mathf.Sin(angle));
                return (foot+local,Color.Lerp(violet,lilac,t*t*.78f));
            });
            for(int j=-1;j<=1;j+=2)
            {
                var spur=foot+V(j*1.24f,0,-.45f);
                StorybookStone.Build(scenery,spur+Vector3.up*h*.31f,V(.72f,h*.37f,.8f),Ink("8079A5"),-j*4);
                var crown=spur+Vector3.up*(h*.66f);
                StorybookPlants.Rosette(scenery,crown,a,1.15f,Ink("38577D"),Ink("68BEC1"));
                StorybookPlants.Blossom(scenery,crown+Vector3.up*.37f,.5f,a,Ink("EFB8ED"));
            }
        }
        var pool=new DioramaMesh();
        pool.Disc(V(-10,.035f,13.45f),V(2.0f,.08f,.7f),Ink("75B5C6"));
        pool.Finish("Moonlit spring",Resources.Load<Material>("FreshWater"),root);
        var water=new DioramaMesh();
        Loop(water,Vector3.zero,.7f,.06f,Ink("B7F1F1"),true);
        ripples=water.Finish("Drip rings",material,root);ripples.position=V(-10,.14f,13.45f);
        // An overhead mineral lip tapers to the exact source of the falling drop.
        var source=V(-10,2.65f,13.45f);
        scenery.Rings(source,Vector3.one,new[]{0f,.039f,.21f,.76f,1.14f,1.29f},
            new[]{0,.087f,.13f,.26f,.44f,.45f},15,Ink("98B7CC"));
        // A curved support rises behind the pool, clear of the playable bank.
        Branch(scenery,V(-10,-1,15.8f),V(-10.13f,3.14f,15.27f),source+V(.08f,1.27f,.29f),.37f);
        StorybookStone.Build(scenery,source+V(.07f,1.31f,0),V(.77f,.35f,.64f),Ink("9A91B9"));
        StorybookPlants.Rosette(scenery,source+V(.06f,1.58f,0),.8f,.72f,Ink("507798"),Ink("7CDBD1"),7);
        var droplet=new DioramaMesh();
        droplet.Rings(Vector3.zero,Vector3.one,new[]{-.18f,-.16f,-.12f,-.065f,.03f,.14f,.18f},
            new[]{0,.069f,.1f,.11f,.08f,.025f,0},14,Ink("9BEBEF"));
        droplet.Oval(V(-.052f,-.04f,-.079f),V(.022f,.047f,.021f),Ink("EDFFFF"),-12,9);
        drip=droplet.Finish("Falling droplet",material,root);
        var flutter=new DioramaMesh();
        for(int i=0;i<8;i++)
        {
            float a=i*2.4f;
            flutter.Oval(V(Mathf.Sin(a)*.8f,.7f+i%3*.13f,Mathf.Cos(a)*.72f),V(.12f,.06f,.24f),Ink("EAC1C0"),i*13);
        }
        petals=flutter.Finish("Wind hole petals",material,root);petals.position=finds[1]+P(0,.6f);
        for(int i=0;i<9;i++)
        {
            Vector3 p=finds[1]+P(Mathf.Sin(i*2.4f)*1.5f,Mathf.Cos(i*2.4f));
            scenery.Beam(p,p+V(.3f,.65f,.1f),.06f,Ink("9DB78F"));
            scenery.Oval(p+V(.32f,.66f,.1f),V(.32f,.11f,.12f),Ink("B5C89A"),22);
        }
        Vector3 branch=finds[2]+P(1.2f,.1f);
        scenery.Beam(branch,branch+V(-.15f,2.1f,0),.20f,Ink("998FAE"),6);
        scenery.Beam(branch+V(-.15f,1.8f,0),branch+V(-1.4f,2.3f,0),.13f,Ink("DAC5DC"),6);
        scenery.Beam(branch+V(-.65f,2.02f,0),branch+V(-.9f,2.55f,.1f),.11f,Ink("DAC5DC"),6);
        Vector3 shade=finds[2]+V(-.55f,.055f,-.4f);
        scenery.Beam(shade,shade+P(.15f,.95f),.065f,Ink("907E85"));
        scenery.Beam(shade+P(.15f,.95f),shade+P(.47f,1.25f),.052f,Ink("907E85"));
        scenery.Beam(shade+P(.15f,.95f),shade+P(-.12f,1.32f),.052f,Ink("907E85"));
        for(int i=0;i<5;i++)
        {
            Vector3 p=P(2.5f+i*.48f,11.4f+i%2*.48f);
            float rise=.83f+.19f*Mathf.Sin(i*2.4f);
            StorybookStone.Build(scenery,p+Vector3.up*rise,V(.61f,rise+.23f,.56f),Ink("9C90B4"),5-i*3);
            scenery.Oval(p+Vector3.up*rise*2,V(.42f,.21f,.4f),Ink("BDAACF"),0,14);
        }
        var bridges=new DioramaMesh();
        bridges.SoftBox(Vector3.zero,V(1.65f,.14f,2.25f),Ink("D4BEC8"),.066f);
        upperFloor=bridges.Finish("Revealed upper bend",material,root);upperFloor.position=V(8.7f,0,16);
        var obstruction=new DioramaMesh();
        StorybookStone.Build(obstruction,Vector3.zero,V(1.4f,.85f,1.34f),Ink("726983"),-12);
        fallenStone=obstruction.Finish("Upper bend rock",material,root);
        caveSign=TrailSignal.Create("Rolling salamander",material,root,P(-7.9f,10.5f));
        var critter=new DioramaMesh();
        Color skin=Ink("42878C");
        salamander=new GameObject("Lantern salamander").transform;
        salamander.SetParent(root,false);
        critter.Oval(V(0,.4f,0),V(.50f,.37f,.93f),skin);
        critter.Oval(V(0,.47f,.72f),V(.53f,.33f,.5f),skin);
        critter.Oval(V(0,.326f,.977f),V(.375f,.162f,.256f),Ink("9ADBC3"));
        var tail=new DioramaMesh();
        tail.Sculpt(14,14,(row,a)=>{
            float t=row/13f;
            float radius=row==0 || row==13?0:.31f*Mathf.Sqrt(1-t);
            var center=V(.36f*t*t,-.20f*t,-1.19f*t);
            return (center+V(Mathf.Cos(a),Mathf.Sin(a)*.83f,0)*radius,
                Color.Lerp(skin,Ink("92D6B9"),t));
        });
        for(int s=-1;s<=1;s+=2)
        {
            // A pale stripe frames the sequential warning spots without covering them.
            for(int j=0;j<4;j++)
            {
                float z=.49f-j*.31f;
                float y=.4f+.37f*Mathf.Sqrt(1-.52f*.52f-z*z/(.93f*.93f));
                critter.Oval(V(s*.26f,y,z),V(.069f,.04f,.171f),Ink("80CEB8"),-s*27,9);
            }
            critter.Oval(V(s*.127f,.501f,1.198f),V(.033f,.022f,.019f),Ink("26565A"),0,8);
            critter.Oval(V(s*.306f,.65f,1),V(.127f,.116f,.114f),Ink("F6D56E"));
            AnimalArt.Eye(critter,V(s*.34f,.669f,1.081f),V(s*.5f,0,1),.077f);
            critter.Oval(V(s*.413f,.511f,1),V(.073f,.043f,.041f),Ink("FFAB80"));
            for(int j=0;j<3;j++)
                critter.Oval(V(s*.468f,.462f,.33f-j*.264f),V(.042f,.073f,.083f),Ink("96EBCA"),0,9);
        }
        salamanderBody=critter.Finish("Salamander body",material,salamander);
        salamanderTail=tail.Finish("Sweeping tail",material,salamanderBody);
        salamanderTail.localPosition=V(0,.349f,-.49f);
        for(int i=0;i<4;i++)
        {
            int s=i%2*2-1;
            var foot=new DioramaMesh();
            var ankle=V(s*.357f,-.172f,.06f);
            foot.Beam(Vector3.zero,ankle,.105f,skin,10);
            foot.Oval(ankle,V(.126f,.092f,.144f),Ink("74C2A6"));
            for(int toe=-1;toe<=1;toe++)
                foot.Oval(ankle+V(s*.113f,-.047f,toe*.087f),V(.087f,.044f,.041f),Ink("ABDFC1"),0,8);
            salamanderLegs[i]=foot.Finish("Paddling toes",material,salamanderBody);
            salamanderLegs[i].localPosition=V(s*.31f,.27f,i<2?.45f:-.45f);
        }
        for(int j=0;j<spots.Length;j++)
        {
            var light=new DioramaMesh();
            light.Oval(V(0,.65f+Mathf.Min(j,3)*.038f,-.7f+j*.35f),V(.115f,.11f,.15f),Ink("FFEAAA"));
            spots[j]=light.Finish("Lantern spot "+(j+1),material,salamanderBody);
        }
        moths=CreateMoths(out fluttering);
        var blooms=new DioramaMesh();
        for(int i=0;i<6;i++) Flower(blooms,V(Mathf.Sin(i*2.4f)*1.15f,0,Mathf.Cos(i*2.4f)));
        flowers=blooms.Finish("Opening moonflowers",material,root);
        for(int i=0;i<3;i++)
        {
            var effect=new DioramaMesh();
            if(i==1)
            {
                for(int s=-1;s<=1;s+=2) effect.Oval(V(s*.19f,1.5f,0),V(.24f,.17f,.08f),Ink("EEE8A2"),s*33);
            }
            else Flower(effect,Vector3.zero);
            orchestra[i]=effect.Finish("Stage response",material,root);
            orchestra[i].position=V((i-1)*1.65f,.1f,-.65f);
        }
        instruments=root.gameObject.AddComponent<AudioSource>();
        instruments.playOnAwake=false;
        notes=new[]{Resources.Load<AudioClip>("Sounds/CaveDrum"),Resources.Load<AudioClip>("Sounds/CaveFlute"),Resources.Load<AudioClip>("Sounds/CaveChime")};
    }
    void MoonOrgan(Vector3 stage)
    {
        // Twin pipe fans flank the arch, leaving the three instrument positions open.
        Color brass=Ink("F5C678"),patina=Ink("497F93"),dark=Ink("453759");
        for(int side=-1;side<=1;side+=2)
        {
            for(int i=0;i<5;i++)
            {
                var basePoint=stage+V(side*(2.37f+.264f*i),0,-1.04f+.11f*i);
                float height=1.14f+.46f*i;
                var lip=basePoint+Vector3.up*height;
                scenery.Rings(basePoint,Vector3.one,new[]{-.22f,.37f,height-.24f,height},
                    new[]{.172f,.125f,.108f,.168f},10,patina);
                scenery.Disc(lip,V(.186f,.054f,.186f),brass,10);
                scenery.Disc(lip+Vector3.up*.055f,V(.121f,.01f,.121f),dark,10);
                scenery.Disc(lip-Vector3.up*.31f,V(.143f,.058f,.143f),brass,10);
                scenery.Oval(lip+V(0,-.52f,.108f),V(.071f,.114f,.025f),dark,0,8);
            }
            var pillar=stage+V(side*3.21f,.31f,-.74f);
            scenery.Rings(pillar,Vector3.one,new[]{-.48f,-.12f,.16f,.25f},
                new[]{.76f,.69f,.62f,.72f},12,dark);
            scenery.Disc(pillar+Vector3.up*.254f,V(.724f,.045f,.724f),brass,12);
        }
        // A moonflower inlaid into the platform, with the pearl at the arch's crown above it.
        for(int i=0;i<12;i++)
        {
            float a=i*Mathf.PI/6;
            Vector3 Petal(float t,float bend)=>stage+V(2.55f*t*Mathf.Cos(a+bend),.065f,1.21f*t*Mathf.Sin(a+bend));
            var inner=Petal(.19f,0);var tip=Petal(1,0);
            var left=Petal(.63f,-.167f);var right=Petal(.63f,.167f);
            Color color=i%2==0?Ink("E3AADA"):Ink("B5DCDC");
            scenery.Face(inner,right,tip,brass,color,color);
            scenery.Face(inner,tip,left,brass,color,color);
        }
        scenery.Disc(stage+Vector3.up*.063f,V(.57f,.017f,.306f),brass,24);
    }

    static void Flower(DioramaMesh m,Vector3 p)
    {
        m.Beam(p,p+Vector3.up*.52f,.055f,Ink("96B39E"));
        for(int i=0;i<5;i++)
        {
            float a=i*Mathf.PI*.4f;
            m.Oval(p+V(Mathf.Sin(a)*.22f,.55f,Mathf.Cos(a)*.22f),V(.17f,.13f,.17f),Ink("F1CFE5"));
        }
        m.Oval(p+Vector3.up*.64f,V(.13f,.09f,.13f),Ink("F2D58A"));
    }
    public bool CanPlay(int s,bool held,Vector3 pos)=>level==8 && (s>=3 ? pos.sqrMagnitude<12 : held || Vector3.Distance(pos,Pickup(s))<2.3f);
    public void Play(int s,bool held,int instrument,bool sound=true)
    {
        if(level!=8 || clock-lastPlayed<.3f) return;
        int i=s<3?s:Mathf.Clamp(instrument,0,2);
        lastPlayed=clock;beat[i]=clock;
        if(sound && notes[i]) instruments.PlayOneShot(notes[i],.65f);
        if(s<3 && clock-rollStart>3.5f) rollStart=clock;
    }
    void RefreshStage()
    {
        for(int i=0;i<3;i++) orchestra[i].gameObject.SetActive(i<stage);
        upperOpen=stage>=3;
        upperFloor.gameObject.SetActive(upperOpen);
        rollStart=-10;
    }
    bool CaveTick(float dt,Vector3 pos)
    {
        int encounter=Mathf.Min(stage,2);
        Vector3 center=encounter==0?P(-7.7f,10.4f):encounter==1?P(4.5f,15.5f):P(8.7f,15.2f);
        if(stage>0 && stage<3 && (pos-center).sqrMagnitude<20 && clock-rollStart>11) rollStart=clock;
        float elapsed=clock-rollStart;
        bool rolling=elapsed>=1.2f && elapsed<2.8f;
        float along=elapsed<1.2f?0:elapsed<2.8f?(elapsed-1.2f)/1.6f:elapsed<7?1:Mathf.Max(0,1-(elapsed-7)/2);
        salamander.position=center+P(-1.8f+along*3.9f,0);
        // Roll around the spine, keeping the crossing and hit test on the
        // original ground path. Turn during the two stationary intervals.
        float turn=Mathf.SmoothStep(0,1,(elapsed-5.94f)/.94f)*Mathf.SmoothStep(0,1,(10-elapsed)/.94f);
        float step=elapsed>=7 && elapsed<9?Mathf.Sin((elapsed-7)*Mathf.PI*6):0;
        float tuck=Mathf.SmoothStep(0,1,(elapsed-.74f)/.46f)*Mathf.SmoothStep(0,1,(3.26f-elapsed)/.46f);
        salamander.rotation=Quaternion.Euler(0,90+180*turn,0);
        var spin=Quaternion.Euler(0,4*step,rolling?along*360:0);
        salamanderBody.localRotation=spin;
        salamanderBody.localPosition=Vector3.up*(.4f+.156f*tuck)-spin*(Vector3.up*.4f);
        // Pull the tail in for the roll and let it counterbalance the return steps.
        float sway=(1-tuck)*(18*Mathf.Sin(3*clock)-13*step);
        salamanderTail.localRotation=Quaternion.Euler(8*tuck,-17+sway,0);
        for(int i=0;i<4;i++)
        {
            float stride=(i==0 || i==3)?step:-step;
            salamanderLegs[i].localRotation=Quaternion.Euler(0,stride*23,(i%2==0?-1:1)*(tuck*84+Mathf.Max(0,stride)*19));
        }
        for(int j=0;j<spots.Length;j++)
            spots[j].gameObject.SetActive(elapsed>=j*.19f && elapsed<4);
        fallenStone.localPosition=V(8.7f+(upperOpen?1.9f:0),.41f,16);
        if(stage==2 && elapsed>=2.8f && elapsed<4){upperOpen=true;upperFloor.gameObject.SetActive(true);}
        caveSign.transform.position=center+V(.75f,1.2f,1.3f);
        caveSign.Show(elapsed>=2.8f || elapsed<0);
        float t=Mathf.Repeat(clock,1.6f)/1.6f;
        drip.localPosition=V(-10,Mathf.Lerp(2.65f,.19f,t*t),13.45f);
        ripples.localScale=Vector3.one*(.15f+t+.2f*Mathf.Exp(-2*Mathf.Max(0,clock-beat[0])));
        petals.localRotation=Quaternion.Euler(0,clock*49,0);
        moths.gameObject.SetActive(stage>=2 || clock-beat[1]<8);
        if(moths.gameObject.activeSelf) fluttering.Animate(clock);
        moths.position=(stage==3?P(0,0):stage>=2?P(5.5f,8):P(4.4f,16))+Vector3.up*(.16f*Mathf.Sin(clock*3));
        moths.rotation=Quaternion.Euler(6*Mathf.Sin(clock*5),clock*37,5*Mathf.Cos(clock*3));
        flowers.gameObject.SetActive(stage==3 || stage>=1 || clock-beat[2]<8);
        flowers.position=stage==3?P(2,.1f):P(5,5);
        flowers.localScale=Vector3.one*(.62f+.46f*Mathf.Exp(-.3f*Mathf.Max(0,clock-beat[2])));
        for(int i=0;i<stage;i++)
        {
            float energy=Mathf.Exp(-1.2f*Mathf.Max(0,clock-beat[i]));
            float wave=Mathf.Sin(clock*(i==0?8:4));
            orchestra[i].localPosition=V((i-1)*1.65f,.1f+(i==0?.24f*wave*(.4f+energy):i==1?.17f*wave:0),-.65f);
            if(i==2) orchestra[i].localScale=Vector3.one*(.7f+.85f*energy);
        }
        return stage<3 && rolling && (pos-salamander.position).sqrMagnitude<1.08f;
    }
}
