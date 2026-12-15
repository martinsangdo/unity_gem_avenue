using UnityEngine;
using static DioramaMesh;

internal sealed partial class DiscoveryTrail
{
    Transform penguin,puff,cheeks,blowing,reveal,puffEars;
    TrailSignal penguinSign,puffSign;
    bool slide;
    float slideSpeed;
    readonly Vector3 puffPost=P(6.8f,16.2f),icePillar=P(4.3f,16.2f);

    void BuildSnow()
    {
        finds[0]=P(-12,14);finds[1]=P(13,21);finds[2]=P(0,32);
        Pathway(2.6f,P(-2,-1),P(2,-1));
        Pathway(2.9f,P(0,0),P(-5,4),P(-8,8),P(-6,13),P(-5,18),P(0,24),P(-4,28),finds[2]);
        Pathway(2.05f,P(0,0),P(6,5),P(6,10),P(5,14),P(7,18),P(4,21),P(0,24),P(4,28),finds[2]);
        Pathway(1.88f,P(-6,13),P(-9,17),finds[0]);
        Pathway(1.95f,P(7,18),P(12,17),finds[1],P(9,24),P(4,21));
        CutThrough(P(7,18),finds[1]);
        CutThrough(P(-5,18),P(-4,28));
        Pathway(2,P(-6,13),P(0,12.5f),P(5,12));
        Pathway(1.8f,P(-5,18),P(0,19),P(7,18));
        Pathway(1.4f,P(5,14),icePillar,P(3.9f,18),P(7,18));
        Arch(scenery,P(0,-2.7f),3.4f,5.25f,.56f,Ink("75C5E5"));
        SnowStation();
        for(int i=0;i<3;i++)
        {
            Vector3 display=V((i-1)*1.65f,.18f,-1.7f);
            // Rounded enamel plinth with a pale rolled rim around the fossil imprint.
            scenery.Rings(display,V(.78f,1,.67f),new[]{-.19f,-.15f,-.07f,.10f,.17f,.19f},
                new[]{.88f,.96f,1,.99f,.94f,.87f},28,Ink("59768F"));
            scenery.Rings(display,V(.78f,1,.67f),new[]{.088f,.108f,.14f,.157f},
                new[]{.98f,1.008f,1,.948f},28,Ink("ABDDE7"));
            for(int side=-1;side<=1;side+=2)
                scenery.Oval(display+V(0,0,side*.66f),V(.1f,.076f,.042f),Ink("EDC786"),0,10);
            Vector3 inset=display+Vector3.up*.22f;
            Color recess=Ink("344657");
            if(i==0)
            {
                for(int tooth=-2;tooth<=2;tooth++)
                    scenery.Oval(inset+P(tooth*.17f,0),V(.14f,.035f,.34f),recess);
            }
            else if(i==1) Spiral(scenery,inset,.49f,recess,true);
            else
            {
                scenery.Beam(inset+P(0,-.48f),inset+P(0,.48f),.036f,recess);
                for(int vein=-1;vein<=1;vein++)
                for(int side=-1;side<=1;side+=2)
                    scenery.Beam(inset+P(0,vein*.17f),inset+P(side*.27f,.18f+vein*.17f),.085f,recess);
            }
        }
        for(int i=0;i<14;i++)
        {
            float t=i/13f;
            Vector3 p=Ground(Vector3.Lerp(P(-.6f,.7f),P(-7.9f,9),t))+V(.21f*(i%2==0?1:-1),.04f,0);
            var track=Ink("8EACC2");
            scenery.Oval(p,V(.134f,.036f,.117f),track,0,10);
            for(int toe=-1;toe<=1;toe++)
            {
                var mark=Ground(p+P(-.084f+.083f*toe,.11f+.064f*toe));
                scenery.Oval(mark+Vector3.up*.039f,V(.05f,.029f,.062f),track,0,8);
            }
        }
        scenery.Oval(Ground(finds[0]+P(-1.7f,0)),V(.64f,.14f,2.15f),Ink("77BCD6"));
        scenery.Oval(Ground(finds[1]+P(1.5f,.5f)),V(1.12f,.18f,1.6f),Ink("8FC3DB"));
        for(int i=0;i<2;i++)
        {
            Vector3 slab=Ground(finds[1]+P(i==0?-1:.95f,1.1f));
            scenery.SoftBox(slab+Vector3.up*.21f,V(1.35f,.46f,1.1f),Ink("8B96A5"),.2f,Quaternion.Euler(0,12*i,0));
            if(i==0) Spiral(scenery,slab+Vector3.up*.46f,.36f,Ink("E9CA9A"),true);
        }
        for(int i=0;i<8;i++)
        {
            Vector3 seam=Ground(Vector3.Lerp(P(4,28),finds[2],i/8f));
            scenery.SoftBox(seam+Vector3.up*.035f,V(.20f,.07f,.54f),Ink("566A76"),.034f,Quaternion.Euler(-11,-37,0));
        }
        Vector3 leafLedge=Ground(finds[2]+P(.66f,.69f));
        scenery.SoftBox(leafLedge+Vector3.up*.69f,V(1.38f,1.44f,.54f),Ink("7D8894"),.23f,Quaternion.Euler(-8,0,0));
        Leaf(scenery,leafLedge+V(0,.8f,-.34f),.88f);
        Vector3 lip=Ground(P(6,9.2f));
        scenery.Oval(lip,V(1.36f,.12f,.54f),Ink("CEE5EC"),0,12);
        Vector3 pillar=Ground(icePillar);
        StorybookStone.Build(scenery,pillar+Vector3.up*1.05f,V(.78f,1.3f,.64f),Ink("81C6E2"),8);
        scenery.Oval(pillar+V(-.16f,2.18f,0),V(.52f,.23f,.51f),Ink("EFFAFF"),8);
        StorybookStone.Build(scenery,pillar+V(.54f,.41f,.18f),V(.32f,.65f,.36f),Ink("AFDFEE"),-14);
        penguin=Penguin(out slider);
        var animal=new DioramaMesh();
        animal.Oval(V(0,.5f,0),V(.52f,.56f,.48f),Ink("8AAEC5"));
        animal.Oval(V(0,.86f,.2f),V(.45f,.39f,.4f),Color.white);
        animal.Oval(V(0,.79f,.587f),V(.115f,.094f,.086f),Ink("495079"));
        animal.Oval(V(-.024f,.818f,.66f),Vector3.one*.026f,Color.white,0,8);
        animal.Oval(V(0,.38f,.353f),V(.34f,.32f,.149f),Ink("EAE9FF"));
        var ears=new DioramaMesh();
        for(int s=-1;s<=1;s+=2)
        {
            ears.Oval(V(s*.307f,.173f,0),V(.132f,.286f,.118f),Ink("608FBC"),-s*19);
            ears.Oval(V(s*.322f,.185f,.078f),V(.082f,.174f,.049f),Ink("CBF1FA"),-s*19);
            ears.Oval(V(s*.375f,.385f,0),V(.078f,.102f,.071f),Color.white,-s*19,9);
            animal.Oval(V(s*.445f,.431f,.051f),V(.138f,.223f,.151f),Ink("7198BC"),s*21,10);
            AnimalArt.Eye(animal,V(s*.19f,.973f,.546f),V(s*.4f,0,1),.069f);
            animal.Oval(V(s*.34f,.13f,.13f),V(.22f,.12f,.29f),Ink("526780"));
        }
        puff=animal.Finish("Frost Puff",material,root);puff.position=Ground(puffPost);
        puff.rotation=Quaternion.Euler(0,-90,0);
        puffEars=ears.Finish("Frost Puff ears",material,puff);
        puffEars.localPosition=V(0,1.046f,.14f);
        var face=new DioramaMesh();
        for(int s=-1;s<=1;s+=2)
        {
            face.Oval(V(s*.31f,0,0),V(.21f,.20f,.22f),Ink("A9DDF7"));
            face.Oval(V(s*.34f,.01f,.193f),V(.087f,.047f,.03f),Ink("FFA3AE"));
        }
        cheeks=face.Finish("Inflating cheeks",material,puff);
        var gust=new DioramaMesh();
        for(int i=0;i<11;i++)
            gust.Oval(V(Mathf.Sin(i*2)*.54f,.53f+i%3*.18f,.65f+i*.47f),V(.08f,.07f,.45f),Ink("B8E4F5"));
        blowing=gust.Finish("Blowing snow",material,puff);
        penguinSign=TrailSignal.Create("Penguin lane",material,root,Ground(P(5.8f,9.1f)));
        puffSign=TrailSignal.Create("Puff crossing",material,root,Ground(P(5.8f,17.7f)));

        var exhibit=new DioramaMesh();
        for(int i=0;i<3;i++)
        {
            Vector3 at=V((i-1)*1.65f,1.35f,-2.28f);
            exhibit.SoftBox(at,V(1.55f,1.25f,.13f),Ink("344C5F"),.06f);
            if(i==0)
            {
                exhibit.Oval(at+V(-.12f,.06f,-.12f),V(.39f,.27f,.1f),Wood);
                exhibit.Oval(at+V(.25f,.12f,-.13f),V(.23f,.21f,.1f),Wood);
                exhibit.Beam(at+V(.38f,.1f,-.14f),at+V(.42f,-.23f,-.14f),.095f,Wood);
                exhibit.Oval(at+V(.21f,.11f,-.212f),V(.107f,.136f,.042f),HoneyWood,-12);
                exhibit.Oval(at+V(.321f,.164f,-.23f),Vector3.one*.039f,Ink("342739"),0,9);
                exhibit.Oval(at+V(.41f,-.224f,-.14f),Vector3.one*.097f,Wood);
                exhibit.Oval(at+V(.415f,.015f,-.25f),V(.133f,.041f,.039f),Ink("FFE0AD"),-28);
                for(int j=-1;j<=1;j+=2)
                    exhibit.SoftBox(at+V(j*.22f,-.22f,-.13f),V(.13f,.3f,.11f),Wood,.052f);
            }
            else if(i==1) Spiral(exhibit,at+V(0,0,-.16f),.44f,Ink("F0C891"),false);
            else Leaf(exhibit,at+V(0,0,-.16f),.73f);
        }
        reveal=exhibit.Finish("The coast long ago",material,root);
    }
    void SnowStation()
    {
        // A striped windsock above the weather hut is visible against both sky and snow.
        var pole=V(-3.14f,1.7f,-1.58f);
        Color metal=Ink("45627A"),orange=Ink("EC673A"),ice=Ink("EEFBFF");
        var pivot=pole+Vector3.up*2.74f;
        scenery.Beam(pole,pivot,.059f,metal,8);
        scenery.Oval(pivot,Vector3.one*.118f,orange,0,9);
        Vector3 Mouth(int j,float a)
        {
            float t=j*.2f,r=.344f-.177f*t;
            return pivot+V(-.52f-1.94f*t,-.35f*t*t+r*Mathf.Cos(a),r*Mathf.Sin(a));
        }
        for(int j=0;j<5;j++)
        for(int i=0;i<12;i++)
        {
            float a=i*Mathf.PI/6,b=(i+1)*Mathf.PI/6;
            Color color=j%2==0?orange:ice;
            var l=Mouth(j,a);var r=Mouth(j,b);var u=Mouth(j+1,a);var v=Mouth(j+1,b);
            scenery.Face(l,u,r,color);scenery.Face(r,u,v,color);
            if(j==0 && i%4==0) scenery.Beam(pivot,l,.021f,metal,5);
        }
        var eave=V(-2.6f,1.42f,-1.5f);
        for(int side=-1;side<=1;side+=2)
        {
            var face=eave+Vector3.forward*side*.91f;
            scenery.Beam(face-Vector3.right*.99f,face+Vector3.right*.99f,.066f,Wood,8);
            for(int j=-1;j<=1;j+=2)
            {
                var edge=face+Vector3.right*j*1.09f;
                scenery.Beam(edge,face+Vector3.up*.76f,.084f,Wood,7);
                scenery.Beam(edge,edge+V(-j*.20f,-.28f,0),.044f,HoneyWood,6);
            }
        }
        // A relief fossil on the crown marks the exhibit from the downhill lanes.
        for(int face=-1;face<=1;face+=2)
        {
            var seal=V(0,5.25f,-2.7f+face*.787f);
            scenery.Oval(seal,V(.52f,.52f,.093f),metal,0,14);
            Spiral(scenery,seal+Vector3.forward*face*.091f,.44f,Ink("FFD784"),false);
        }
    }

    PenguinPose slider;
    sealed class PenguinPose
    {
        public readonly Transform[] feet=new Transform[2],flippers=new Transform[2];
        public Transform head;
        public void Animate(float t,float waddle,float dive)
        {
            // Stretch the neck forward on the slide, then tuck down on each footfall.
            head.localPosition=V(0,.8f+.059f*dive-.035f*Mathf.Abs(waddle),.106f+.045f*dive);
            head.localRotation=Quaternion.Euler(-47*dive+3*Mathf.Cos(3*t),
                (1-dive)*13*Mathf.Sin(2*t),-6*waddle);
            for(int i=0;i<2;i++)
            {
                float side=i*2-1;
                float stride=side*waddle;
                feet[i].localPosition=V(side*.155f,.073f+.08f*Mathf.Max(0,stride),.128f+.109f*stride);
                feet[i].localRotation=Quaternion.Euler(-38*dive-11*stride,0,0);
                float bank=dive*Mathf.Sin(t*5);
                flippers[i].localRotation=Quaternion.Euler(13+15*stride,-side*21*dive,
                    side*(20+59*dive+6*Mathf.Sin(t*4)+6*stride)+14*bank);
            }
        }
    }

    Transform Penguin(out PenguinPose pose)
    {
        pose=new PenguinPose();
        var m=new DioramaMesh();
        var navy=Ink("304369");var orange=Ink("FFAC49");
        m.Profile(navy,24,(.037f,.15f,.16f,-.054f),(.196f,.299f,.265f,-.024f),
            (.431f,.36f,.344f,0),(.681f,.321f,.287f,.039f),(.893f,.215f,.211f,.108f));
        m.Oval(V(0,.139f,-.272f),V(.15f,.098f,.196f),navy);
        m.Oval(V(0,.47f,.17f),V(.29f,.40f,.21f),Ink("FFF6DC"));
        var actor=m.Finish("Sliding penguin",material,root);
        var head=new DioramaMesh();
        head.Oval(V(0,.111f,0),V(.30f,.29f,.277f),navy,0,20);
        head.Oval(V(0,.088f,.273f),V(.127f,.076f,.157f),orange);
        for(int i=0;i<2;i++)
        {
            int s=i*2-1;
            // Paired swept golden crests remain visible against the ice from overhead.
            head.Oval(V(s*.206f,.302f,.092f),V(.203f,.044f,.086f),orange,s*24,10);
            head.Oval(V(s*.292f,.356f,.046f),V(.151f,.037f,.069f),Ink("FFE076"),s*31,9);
            head.Oval(V(s*.124f,.098f,.202f),V(.127f,.16f,.084f),Ink("FFF6DC"),-s*16);
            AnimalArt.Eye(head,V(s*.142f,.151f,.276f),V(s*.45f,0,1),.053f);
            head.Oval(V(s*.181f,.068f,.27f),V(.046f,.024f,.018f),Ink("FF9883"));
            var foot=new DioramaMesh();
            foot.Oval(Vector3.zero,V(.139f,.072f,.173f),orange);
            for(int j=-1;j<=1;j++)foot.Oval(V(j*.072f,-.022f,.127f),V(.053f,.04f,.067f),orange,0,8);
            pose.feet[i]=foot.Finish("Webbed foot",material,actor);
            var wing=new DioramaMesh();
            wing.Oval(V(0,-.213f,0),V(.087f,.295f,.134f),Ink("405D87"));
            wing.Oval(V(-s*.049f,-.24f,.014f),V(.044f,.245f,.127f),Ink("F2F1DE"));
            pose.flippers[i]=wing.Finish("Balancing flipper",material,actor);
            pose.flippers[i].localPosition=V(s*.266f,.683f,0);
        }
        pose.head=head.Finish("Penguin head",material,actor);
        pose.Animate(0,0,0);
        return actor;
    }
    Vector3 SnowMove(Vector3 from,Vector3 delta)
    {
        if(!carrying || from.z>20 || Mathf.Abs(from.x)>8.5f){slide=false;slideSpeed=0;return Walk(from,delta);}
        if(delta.z<-.001f && from.z>2) slide=true;
        // The sheltered pocket and soft banks give the courier room to brake.
        bool pocket=from.z>11 && from.z<14 || from.x>4 && from.z>8.6f && from.z<9.7f || Vector3.Distance(Ground(from),Ground(icePillar))<1.75f;
        if(delta.z>.002f || pocket && delta.sqrMagnitude<.00001f || from.z<.9f)
        {slide=false;slideSpeed=0;}
        if(!slide) return Walk(from,delta);
        slideSpeed=Mathf.MoveTowards(slideSpeed,from.x<0?2.25f:3.25f,movementFrame*2.1f);
        Vector3 next=Walk(from,delta+Vector3.back*(slideSpeed*movementFrame));
        if(Mathf.Abs(next.z-from.z)<.0001f) {slide=false;slideSpeed=0;}
        return next;
    }
    bool SnowTick(float dt,Vector3 pos)
    {
        float phase=Mathf.Repeat(clock,10);
        bool firstDemo=stage==0 && !carrying;
        Vector3 start=firstDemo?P(-8.8f,11.9f):P(2.3f,7.5f);
        float progress=phase<2?0:phase<3.8f?(phase-2)/1.8f:phase<7?1:1-(phase-7)/3;
        Vector3 at=start+P(progress*(firstDemo?4.3f:6),-.55f*progress);
        float dive=Mathf.SmoothStep(0,1,(phase-1.5f)/.42f)*Mathf.SmoothStep(0,1,(4.2f-phase)/.4f);
        float waddle=phase>=7?Mathf.Sin((phase-7)*Mathf.PI*4):0;
        float turn=phase<1?1-Mathf.SmoothStep(0,1,phase):Mathf.SmoothStep(0,1,(phase-6.3f)/.7f);
        slider.Animate(clock,waddle,dive);
        // Lift the belly onto the ice as the pose pivots forward from the heels.
        penguin.position=Ground(at)+Vector3.up*(.245f*dive+.035f*Mathf.Abs(waddle));
        penguin.rotation=Quaternion.Euler(67*dive,95-180*turn,waddle*9);
        float breath=Mathf.Repeat(clock+2,12);
        bool blow=stage>=1 && breath>=2.2f && breath<4.8f;
        puff.gameObject.SetActive(stage>=1);
        // Inflate in place so the cheeks stay attached and never cover the eyes.
        float inhale=Mathf.SmoothStep(0,1,breath/2.2f)*Mathf.SmoothStep(0,1,(5.3f-breath)*2);
        // Pin the ears back on the same breath as the existing cheek warning.
        float flutter=blow?5*Mathf.Sin(23*clock):0;
        puffEars.localRotation=Quaternion.Euler(-58*inhale+flutter,0,5*(1-inhale)*Mathf.Sin(4*clock));
        cheeks.localPosition=V(0,.757f-.045f*inhale,.49f+.031f*inhale);
        cheeks.localScale=V(1+.27f*inhale,1+.32f*inhale,1+.53f*inhale);
        puff.localScale=V(1+.072f*inhale,1+.023f*Mathf.Sin(3*clock)-.053f*inhale,1);
        blowing.localPosition=V(.035f*Mathf.Sin(13*clock),.039f*Mathf.Sin(clock*9),.123f*Mathf.Sin(clock*15));
        blowing.gameObject.SetActive(blow);
        penguinSign.Show(phase<1.4f || phase>3.9f);
        puffSign.Show(!blow && (breath<.6f || breath>4.8f));
        bool inBlast=pos.x>icePillar.x+.5f && pos.x<puffPost.x+.2f && Mathf.Abs(pos.z-puffPost.z)<.65f;
        return blow && inBlast || phase>=2 && phase<3.8f && (Ground(at)-pos).sqrMagnitude<.6f;
    }
}
