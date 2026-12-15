using UnityEngine;
using static DioramaMesh;

internal sealed partial class DiscoveryTrail
{
    readonly Vector3 mooring=V(0,-.20f,2.15f);
    Transform boat,beaver,swimmer;
    readonly Transform[] trees=new Transform[3],shadows=new Transform[3],extraFind=new Transform[2];
    readonly TrailSignal[] riverSigns=new TrailSignal[3];
    readonly Vector3[] stumps={P(-10.5f,5.6f),P(-8.7f,13.75f),P(8.9f,12.5f)};
    bool aboard;
    public bool Aboard=>aboard;
    float parade,firstFall;
    bool felling,celebrate,finishRide;
    static Color Wood=>Ink("88583B");

    void BuildRiver()
    {
        finds[0]=P(-18,6);finds[1]=P(-14,19);finds[2]=P(16,18);
        Pathway(1.9f,P(2,-.4f),P(-15,-.4f),P(-15,5),finds[0]);
        Pathway(1.65f,P(-15,5),P(-12,6),stumps[0]);
        Pathway(2.15f,P(-8,10.8f),P(-8,15),P(-8,19),P(-11,21),finds[1]);
        Pathway(2.15f,P(8,10.8f),P(12,12),P(12,15),P(9,15),P(10,19),P(13,21),finds[2]);
        Pathway(1.3f,P(8,11),P(9,15));
        CutThrough(P(-8,15),finds[1]);
        CutThrough(P(12,15),finds[2]);
        var hull=new DioramaMesh();
        hull.Oval(V(0,.09f,0),V(1.45f,.35f,1.15f),Wood);
        for(int i=-2;i<=2;i++) hull.SoftBox(V(i*.49f,.36f,0),V(.46f,.15f,1.72f),Ink("D9AD72"),.067f);
        for(int i=-1;i<=1;i++) hull.Beam(V(i*.78f,.43f,-.6f),V(i*.78f,.76f,-.6f),.08f,Wood);
        boat=hull.Finish("Fitting ferry",material,root);boat.localPosition=mooring;
        FerryHouse();
        for(int i=0;i<3;i++)
        {
            var sapling=new DioramaMesh();
            ChiseledAspen(sapling);
            trees[i]=sapling.Finish("Falling aspen",material,root);
            trees[i].localPosition=stumps[i];
            GnawedStump(stumps[i],i);
            var shadow=new DioramaMesh();
            shadow.Oval(V(0,0,-2.05f),V(.65f,.025f,2.1f),Ink("5D664C"));
            shadows[i]=shadow.Finish("Crown shadow",material,root);
            shadows[i].localPosition=stumps[i]+Vector3.up*.035f;
            if(i==2)
            {
                trees[i].localRotation=Quaternion.Euler(0,90,0);
                shadows[i].localRotation=Quaternion.Euler(0,90,0);
            }
            riverSigns[i]=TrailSignal.Create("Trunk crossing "+(i+1),material,root,stumps[i]+P(i==1?-1.25f:1.4f,-1.2f));
            if(i==1) scenery.Disc(V(-9.48f,.085f,13.65f),V(.75f,.09f,.65f),Ink("C29A72"));
        }
        for(int i=0;i<19;i++)
        {
            float x=i<11?-1-i*1.05f:-14.8f+.18f*Mathf.Sin(i);
            float z=i<11?-.45f+.3f*Mathf.Cos(i):.45f+(i-11)*.61f;
            Shaving(V(x,.029f,z),.29f,i*53,HoneyWood);
        }
        for(int i=0;i<7;i++)
        {
            float a=i*2.4f;
            Vector3 reed=finds[0]+P(Mathf.Sin(a)*1.2f,Mathf.Cos(a)*.9f);
            scenery.Beam(reed,reed+V(.12f,.95f,0),.05f,Ink("71843E"));
            scenery.Oval(reed+V(.12f,1,0),V(.10f,.24f,.1f),Wood);
        }
        BuildRiverLandmarks();
        BuildFloodplain();
        BuildPondLife();
        beaver=Beaver(out cutter); swimmer=Beaver(out paddler);
        extraFind[0]=Item(1,root);extraFind[1]=Item(2,root);
        for(int i=1;i<=2;i++) DisplayRiverFitting(extraFind[i-1],i);
    }
    BeaverPose cutter,paddler;
    sealed class BeaverPose
    {
        public Transform head,tail;
        public readonly Transform[] paws=new Transform[2];
        public void Animate(float t,float chew,float walk,float swim)
        {
            float bite=chew*Mathf.Sin(t*12);
            float idle=1-chew;
            head.localRotation=Quaternion.Euler(chew*18+9*bite+3*Mathf.Sin(2*t),
                idle*12*Mathf.Sin(1.6f*t),idle*5*Mathf.Sin(2.2f*t));
            head.localPosition=V(0,.58f+.014f*Mathf.Sin(3*t)-.025f*bite,.24f+.039f*bite);
            // The paddle banks with each stroke and lifts clear as the cutter steps away.
            float sweep=Mathf.Sin(t*(swim>0?5:3));
            tail.localRotation=Quaternion.Euler(3+walk*9+5*swim*Mathf.Cos(5*t),
                (5+walk*10+swim*23)*sweep,swim*19*sweep);
            for(int i=0;i<2;i++)
            {
                float side=i*2-1;
                float stroke=side*(walk*Mathf.Sin(9*t)+swim*Mathf.Sin(6*t));
                float reach=swim*Mathf.Cos(6*t)*side;
                paws[i].localRotation=Quaternion.Euler(-19-26*chew+12*bite+stroke*39,
                    -side*(16+28*reach),side*(10+13*swim));
                paws[i].localPosition=V(side*.338f,.392f+.035f*bite,.251f+.068f*reach);
            }
        }
    }

    Transform Beaver(out BeaverPose pose)
    {
        pose=new BeaverPose();
        var m=new DioramaMesh();
        Color fur=Ink("A8623B"),cream=Ink("FFDA99"),paw=Ink("784433");
        m.Oval(V(0,.42f,0),V(.45f,.42f,.67f),fur,0,20);
        m.Oval(V(0,.39f,.34f),V(.353f,.32f,.33f),cream);
        for(int side=-1;side<=1;side+=2)
            m.Oval(V(side*.302f,.107f,-.28f),V(.14f,.107f,.206f),paw);
        var body=m.Finish("Beaver",material,root);
        var tail=new DioramaMesh();
        // Narrow at the rump and broad toward the rounded, flattened end.
        Color paddle=Ink("593745"),scutes=Ink("AB6953");
        tail.Sculpt(16,11,(row,a)=>{
            float width=row switch {0 or 10=>0, 1=>.148f, 2=>.182f, 3=>.237f,
                4=>.304f, 5=>.351f, 6=>.375f, 7=>.369f, 8=>.328f, _=>.245f};
            float top=Mathf.Sin(a);
            return (V(width*Mathf.Cos(a),width*.276f*top,-row*.11f),
                Color.Lerp(paddle,scutes,Mathf.Max(0,top)*(row%2==0?.74f:.39f)));
        });
        pose.tail=tail.Finish("Paddle tail",material,body);
        pose.tail.localPosition=V(0,.17f,-.42f);
        var face=new DioramaMesh();
        face.Oval(V(0,.116f,.22f),V(.411f,.368f,.38f),fur,0,20);
        for(int i=0;i<2;i++)
        {
            int s=2*i-1;
            face.Oval(V(s*.287f,.097f,.294f),V(.166f,.139f,.174f),Ink("C67742"),s*22,10);
            face.Oval(V(s*.239f,.39f,.15f),V(.121f,.137f,.093f),fur);
            face.Oval(V(s*.242f,.402f,.217f),V(.076f,.085f,.044f),Ink("F49477"));
            face.Oval(V(s*.115f,.026f,.532f),V(.176f,.13f,.138f),cream);
            face.Oval(V(s*.27f,.084f,.477f),V(.083f,.043f,.067f),Ink("F18764"));
            AnimalArt.Eye(face,V(s*.196f,.207f,.537f),V(s*.48f,0,1),.066f);
            face.SoftBox(V(s*.056f,-.083f,.599f),V(.105f,.169f,.085f),Ink("FFF5DF"),.035f);
            for(int whisker=-1;whisker<=1;whisker++)
                face.Beam(V(s*.177f,.037f,.624f),V(s*.412f,.044f+whisker*.061f,.559f),.009f,cream,6);
            var arm=new DioramaMesh();
            arm.Oval(V(0,-.075f,.095f),V(.11f,.124f,.213f),paw);
            for(int j=-1;j<=1;j++)
                arm.Oval(V(j*.055f,-.083f,.267f),V(.04f,.055f,.067f),Ink("B67854"),0,8);
            pose.paws[i]=arm.Finish("Front paw",material,body);
        }
        face.Oval(V(0,.11f,.637f),V(.106f,.076f,.08f),Ink("462F39"));
        face.Oval(V(-.031f,.144f,.699f),Vector3.one*.021f,Color.white,0,8);
        pose.head=face.Finish("Beaver muzzle",material,body);
        pose.Animate(0,0,0,0);
        return body;
    }
    bool BellBridge(Vector3 p)=>RiverPhase(1)>=3 && RiverPhase(1)<12.2f && Mathf.Abs(p.x-stumps[1].x)<.75f;
    float RiverPhase(int i)=>i==0 ? (stage>0?6:firstFall) : Mathf.Repeat(clock+i*3,12.8f);
    bool LogCrossing(Vector3 p)=>RiverPhase(0)>=3 && RiverPhase(0)<12.2f &&
        Mathf.Abs(p.x-stumps[0].x)<.68f && p.z>0 && p.z<stumps[0].z;
    void RefreshFittings()
    {
        for(int i=1;i<=2;i++)
        {
            bool visible=(stage==0 || stage==1 && chosen!=i) && (PartsMask&(1<<i))==0;
            extraFind[i-1].gameObject.SetActive(visible);
            if(visible) DisplayRiverFitting(extraFind[i-1],i);
        }
        swimmer.gameObject.SetActive(stage==3);
        if(stage==3 && celebrate) {parade=.001f;aboard=true;celebrate=false;}
    }
    Vector3 RiverMove(Vector3 from,Vector3 delta)
    {
        if(finishRide) {finishRide=false;return P(0,.88f);}
        if(stage==3 && parade>0) return boat.position+Vector3.up*.59f;
        if(stage==0) return Walk(from,delta);
        if(!aboard)
        {
            float deckDistance=Vector2.Distance(new Vector2(from.x,from.z),new Vector2(boat.position.x,boat.position.z));
            if(deckDistance<2.05f && delta.sqrMagnitude>0 && Vector3.Dot(boat.position-from,delta)>0 &&
                (from.z<3?delta.z>Mathf.Abs(delta.x)*.22f:delta.z<0)) aboard=true;
            else return Walk(from,delta);
        }
        Vector3 next=boat.position+delta*1.2f;
        next.x=Mathf.Clamp(next.x,-10,10);
        next.z=Mathf.Clamp(next.z,2.05f,9.7f);
        // A fallen crown closes the northwest channel mouth. Sail around the tip.
        bool channelClosed=RiverPhase(1)>2.4f && RiverPhase(1)<11.6f;
        if(channelClosed && Mathf.Abs(next.x-stumps[1].x)<.72f && next.z>8.65f)
            next.x=stumps[1].x+.72f;
        next.y=mooring.y;
        boat.position=next;
        // Sliding along a bank can enter a berth too. Only trigger on entry
        // so steering sideways away from the departure dock remains possible.
        bool sideways=Mathf.Abs(delta.x)>Mathf.Abs(delta.z);
        bool home=next.z<2.14f && Mathf.Abs(next.x)<1.55f &&
            (delta.z<0 || sideways && Mathf.Abs(from.x)>=1.55f);
        int side=next.x<0?-1:1;
        bool landing=next.z>9.6f && Mathf.Abs(next.x-side*8)<=2 &&
            (delta.z>0 || sideways && Mathf.Abs(from.x-side*8)>2);
        if(home || landing)
        {
            aboard=false;
            boat.position=home?mooring:V(side*8,mooring.y,9.65f);
            return home ? P(0,.88f):P(side*8,10.9f);
        }
        return next+Vector3.up*.59f;
    }
    bool RiverTick(float dt,Vector3 pos)
    {
        if(stage==0 && (pos-stumps[0]).sqrMagnitude<50) felling=true;
        if(felling) firstFall=Mathf.Min(firstFall+dt,7);
        int active=stage==0?0:stage==3?1:Find(stage);
        for(int i=0;i<3;i++)
        {
            float phase=RiverPhase(i);
            float lean=phase<2?4+phase*5:phase<2.8f?Mathf.Lerp(14,89,(phase-2)/.8f):
                phase<12.2f?89:Mathf.Lerp(89,4,(phase-12.2f)/.6f);
            trees[i].localRotation=Quaternion.Euler(0,i==2?90:0,0)*Quaternion.Euler(-lean,0,0);
            shadows[i].gameObject.SetActive(phase<3);
            riverSigns[i].Show(phase>=3 && phase<12.2f);
        }
        float cycle=RiverPhase(active);
        // Step back as the trunk tips, then cross and turn to survey the bank.
        float cross=.5f-Mathf.SmoothStep(0,1,(cycle-2.1f)/.9f)*.5f-Mathf.Min(3,Mathf.Max(0,cycle-3));
        float homeward=Mathf.SmoothStep(0,1,(cycle-9.4f)/3.4f);
        cross=Mathf.Lerp(cross,.5f,homeward);
        float chew=1-Mathf.SmoothStep(0,1,(cycle-1.8f)/.3f);
        float walk=Mathf.SmoothStep(0,1,(cycle-2.6f)/.4f)*Mathf.SmoothStep(0,1,(6.3f-cycle)/.4f)
            +Mathf.Sin(homeward*Mathf.PI);
        // Stand back far enough for the incisors, rather than the eyes,
        // to meet the trunk while gnawing.
        cross+=.67f*Mathf.Max(chew,Mathf.SmoothStep(0,1,(cycle-12)/.8f));
        float yaw=(active==2?-90:180)+180*(Mathf.SmoothStep(0,1,(cycle-6)/.85f)+Mathf.SmoothStep(0,1,(cycle-12)/.8f));
        beaver.rotation=Quaternion.Euler(0,yaw,4*walk*Mathf.Sin(clock*9));
        beaver.position=stumps[active]+(active==2?P(cross,0):P(0,cross))+Vector3.up*(walk*.05f*Mathf.Abs(Mathf.Sin(clock*9)));
        cutter.Animate(clock,chew,walk,0);
        if(stage==1) RefreshFittings();
        if(stage==3)
        {
            if(parade>0)
            {
                parade+=dt;
                float a=Mathf.Min(parade/9,1)*2*Mathf.PI;
                boat.position=mooring+V(5.5f*Mathf.Sin(a),0,3*(1-Mathf.Cos(a)));
                if(parade>=9){parade=-1;aboard=false;finishRide=true;boat.position=mooring;}
            }
            paddler.Animate(clock,0,0,1);
            swimmer.position=boat.position+V(1.7f,.08f+.045f*Mathf.Cos(clock*4),.6f*Mathf.Sin(clock*2));
            swimmer.rotation=Quaternion.Euler(4*Mathf.Sin(clock*4),16*Mathf.Sin(clock*2),0);
        }
        TickPondLife(dt,pos);
        if(aboard || cycle<2.15f || cycle>2.85f) return false;
        Vector3 local=pos-stumps[active];
        return active!=2 ? Mathf.Abs(local.x)<.55f && local.z<0 && local.z>-4 :
            Mathf.Abs(local.z)<.55f && local.x<0 && local.x>-4;
    }

    void FerryHouse()
    {
        var trim=Ink("258589");
        // Low timber landing. The central gap above the boards stays open for steering.
        for(int j=-4;j<=4;j++)
        {
            var plank=V(j*.468f,-.041f,-.47f);
            scenery.Block(plank,V(.455f,.134f,2.14f),j%2==0?HoneyWood:Ink("BF8150"));
            for(int end=-1;end<=1;end+=2)
                scenery.Disc(plank+V(0,.068f,end*.946f),V(.043f,.009f,.043f),Wood,7);
        }
        // The teal flag above the awning marks home from either landing.
        var mast=V(-1.64f,3.51f,-.5f);
        scenery.Beam(mast,mast+Vector3.up*1.92f,.061f,Wood,9);
        SuneggArt.Canvas(scenery,mast+Vector3.up*1.06f,Vector3.up*.71f,V(-1.26f,-.14f,.1f),trim,Ink("FFF1C2"));
        scenery.Oval(mast+Vector3.up*1.93f,Vector3.one*.115f,Ink("FFD074"),0,9);
        for(int side=-1;side<=1;side+=2)
        for(int end=-1;end<=1;end+=2)
        {
            var foot=V(side*1.8f,0,-.5f+end*.85f);
            scenery.Rings(foot,Vector3.one,new[]{-.2f,.18f,.43f,2.75f,3.56f},
                new[]{.22f,.22f,.16f,.14f,.22f},14,Wood);
            scenery.Beam(foot+V(0,2.48f,0),foot+V(-side*.74f,3.32f,0),.088f,HoneyWood,10);
            // Two pairs of glazed storm lamps, built into the same mesh as the posts.
            var lamp=foot+V(side*.37f,2.13f,0);
            scenery.Beam(foot+Vector3.up*2.59f,lamp+Vector3.up*.46f,.064f,Wood,7);
            scenery.Beam(lamp+Vector3.up*.46f,lamp+Vector3.up*.23f,.026f,trim,6);
            scenery.Rings(lamp,Vector3.one,new[]{-.22f,-.16f,.14f,.22f},new[]{.13f,.175f,.16f,.12f},8,Ink("FFEA93"));
            scenery.Point(lamp+Vector3.up*.226f,V(.24f,.086f,.24f),trim,0,8);
            scenery.Disc(lamp-Vector3.up*.228f,V(.19f,.045f,.19f),trim,8);
            foreach(float y in new[]{.39f,2.77f,3.13f})
                scenery.Oval(foot+Vector3.up*y,V(.205f,.12f,.205f),trim);
        }
        // Each strip bows separately between stitched seams. A second skin
        // turns under the eaves so the canopy also reads from the river.
        for(int i=-3;i<=3;i++)
        {
            Color stripe=i%2==0?Ink("FFB434"):Ink("FFF5D8");
            Vector3 Edge(int u,int v,float inset)
            {
                float a=v*Mathf.PI/16,x=.55f*(i+u*.25f-.5f);
                float puff=.06f*Mathf.Sin(u*Mathf.PI*.25f);
                float y=3.36f-.057f*x*x+(.72f+puff)*Mathf.Sin(a);
                return V(x,y-inset,-.5f-(1.16f+puff)*Mathf.Cos(a));
            }
            for(int u=0;u<4;u++)
            for(int v=0;v<16;v++)
            {
                var a=Edge(u,v,0);var b=Edge(u,v+1,0);
                var c=Edge(u+1,v,0);var d=Edge(u+1,v+1,0);
                var left=u==0?HoneyWood:stripe;
                var right=u==3?HoneyWood:stripe;
                scenery.SmoothFace(a,b,c,left,left,right);scenery.SmoothFace(c,b,d,right,left,right);
                var inner=Color.Lerp(stripe,Wood,.15f);
                scenery.Face(Edge(u,v,.05f),Edge(u+1,v,.05f),Edge(u,v+1,.05f),inner);
                scenery.Face(Edge(u+1,v,.05f),Edge(u+1,v+1,.05f),Edge(u,v+1,.05f),inner);
            }
            for(int end=0;end<=16;end+=16)
            {
                var edge=Edge(2,end,0);
                scenery.Oval(edge+V(0,-.075f,0),V(.294f,.215f,.12f),stripe,0,14);
                scenery.Oval(edge+V(0,-.22f,0),V(.16f,.09f,.074f),HoneyWood);
            }
            if(Mathf.Abs(i)==3)
                for(int j=0;j<16;j++)
                {
                    int rim=i<0?0:4;
                    scenery.Beam(Edge(rim,j,0),Edge(rim,j+1,0),.082f,trim,10);
                }
        }
    }

    void Arch(DioramaMesh m,Vector3 p,float width,float height,float thickness,Color tint)
    {
        // An elliptical arch with rounded shoulders and a pearl at its crown.
        const int spans=48,sides=16;
        Vector3 Point(int step,int side)
        {
            float a=Mathf.PI*step/spans,b=2*Mathf.PI*(side%sides)/sides;
            float r=thickness*(1+.085f*Mathf.Cos(a*16))*Mathf.Cos(b);
            return p+V((width+r)*Mathf.Cos(a),(height+r)*Mathf.Sin(a),thickness*Mathf.Sin(b));
        }
        for(int i=0;i<spans;i++)
        for(int j=0;j<sides;j++)
        {
            var a=Point(i,j);var b=Point(i+1,j);
            var c=Point(i,j+1);var d=Point(i+1,j+1);
            m.SmoothFace(a,b,c,tint);
            m.SmoothFace(c,b,d,tint);
        }
        // Wavy snow cornices and paired moonflowers distinguish the two stations.
        bool ice=level==7;
        var accent=Ink(ice?"EEF9FF":"81D3CA");
        for(int step=2;step<spans;step+=2)
        {
            float a=step*Mathf.PI/spans;
            var rim=p+V((width+thickness*.75f)*Mathf.Cos(a),(height+thickness*.75f)*Mathf.Sin(a),0);
            if(ice)
                m.Oval(rim,V(.52f,.23f,.46f),accent,a*Mathf.Rad2Deg-90,14);
            else if(step%4==2)
            {
                StorybookPlants.Rosette(m,rim,a,.93f,Ink("3A687C"),accent,6);
                StorybookPlants.Blossom(m,rim+Vector3.up*.22f,.42f,a,Ink("F3BDF3"));
            }
            if(step%6==0 && step!=24)
            {
                var socket=p+V(width*Mathf.Cos(a),height*Mathf.Sin(a),0);
                for(int face=-1;face<=1;face+=2)
                    m.Oval(socket+Vector3.forward*face*thickness,V(.18f,.24f,.12f),accent,a*Mathf.Rad2Deg);
            }
        }
        var pearl=p+Vector3.up*height;
        m.Oval(pearl,Vector3.one*(thickness*1.27f),Ink("FFE3A0"),0,18);
        for(int s=-1;s<=1;s+=2)
        {
            m.Oval(pearl+Vector3.forward*s*thickness,V(.38f,.38f,.24f),Ink("FFF8D6"));
            var foot=p+Vector3.right*s*width;
            StorybookStone.Build(m,foot,V(.82f,.49f,.78f),Color.Lerp(tint,Color.white,.25f));
            for(int j=0;j<3;j++)
                StorybookStone.Build(m,foot+V(s*(.42f+.21f*j),.23f,.24f*(j-1)),
                    V(.39f,.95f-.23f*j,.42f),Color.Lerp(tint,accent,.21f*j),-s*13);
        }
    }
}
