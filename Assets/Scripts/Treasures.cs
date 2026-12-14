using UnityEngine;
using static DioramaMesh;

internal static class Treasures
{
    public static readonly string[] Names={"Sea glass","Giant pearl","Amber fossil","Captain's compass"};
    public static readonly string[] Animals={"Hermit crab","Sea turtle","Otter","Puffin"};
    public static readonly int[] Payout={12,25,45,75};
    public static readonly Vector3[] Sites={V(-7,0,0),V(20,0,10),V(55,0,-10),V(61,0,15)};

    public static Transform Model(int id,bool animal,Material material,Transform parent,bool articulated=false)
    {
        var m=new DioramaMesh();
        var cream=Ink("FFF1D7"); var black=Ink("263242"); var gold=Ink("FFBD48");
        var green=Ink("47B798"); var brown=Ink("955D43"); var red=Ink("EF7049");
        if(!animal)
        {
            if(id==0) {
                m.Rings(V(-.14f,.1f,0),V(.26f,.53f,.17f),
                    new[]{-1f,-.89f,-.55f,.45f,.86f,.98f,1f},
                    new[]{0f,.62f,1f,.85f,.47f,.23f,0f},16,green,Quaternion.Euler(0,10,22));
                m.Oval(V(.17f,0,.09f),V(.16f,.37f,.15f),Ink("88F2DA"),-20);
                m.Oval(V(-.27f,.34f,.128f),V(.045f,.125f,.035f),cream,22,10);
            } else if(id==1) {
                m.Oval(Vector3.zero,V(.57f,.133f,.5f),Ink("CB91AE"));
                for(int k=0;k<10;k++)
                {
                    float a=k*Mathf.PI*.2f;
                    m.Oval(V(.45f*Mathf.Cos(a),.034f,.39f*Mathf.Sin(a)),V(.19f,.11f,.16f),
                        k%2==0?Ink("F6ACBB"):Ink("FFCED1"),0,10);
                }
                m.Oval(V(0,.27f,0),Vector3.one*.32f,cream,0,20);
                m.Oval(V(-.128f,.48f,.191f),Vector3.one*.073f,Color.white,0,10);
            } else if(id==2) {
                m.Oval(Vector3.zero,V(.49f,.39f,.22f),gold,12,18);
                // A raised ammonite spiral follows the convex amber face.
                m.Sculpt(8,37,(j,a)=>{
                    float t=j/36f,angle=t*Mathf.PI*3.5f,r=.023f+.297f*t;
                    float thickness=j==0 || j==36?0:.024f+.026f*t;
                    var radial=V(Mathf.Cos(angle),Mathf.Sin(angle),0);
                    var p=radial*(r+thickness*Mathf.Cos(a))
                        +Vector3.forward*(.218f-.55f*r*r+thickness*Mathf.Sin(a));
                    return (p,Color.Lerp(brown,red,t*.65f));
                });
            } else {
                m.Oval(Vector3.zero,V(.54f,.14f,.54f),gold,0,28);
                m.Disc(V(0,.134f,0),V(.43f,.027f,.43f),cream,28);
                for(int k=0;k<8;k++)
                {
                    float a=k*Mathf.PI*.25f;
                    m.Oval(V(.37f*Mathf.Cos(a),.168f,.37f*Mathf.Sin(a)),Vector3.one*.031f,black,0,8);
                }
                for(int side=-1;side<=1;side+=2)
                    m.Oval(V(0,.19f,.15f*side),V(.073f,.045f,.183f),side>0?red:black);
                m.Oval(V(0,.245f,0),Vector3.one*.071f,gold);
            }
            return m.Finish(Names[id],material,parent);
        }

        var head=new DioramaMesh();
        // Free-ranging animals already have swimming or flight joints.
        // The display poses use folded limbs and a much smaller reach.
        var gestures=articulated?null:new Transform[id==2?1:2];
        var blush=Ink("FC9786");
        Vector3 pivot;
        if(id==0)
        {
            pivot=V(0,.40f,.29f);
            m.Oval(V(0,.35f,.12f),V(.33f,.19f,.33f),red);
            m.Oval(V(0,.53f,-.16f),V(.39f,.38f,.44f),Ink("E99A69"),12,18);
            // The spiral ridge follows the side of a tapered whelk shell.
            m.Oval(V(0,.43f,-.49f),V(.27f,.22f,.32f),Ink("AE7B55"),12,10);
            m.Oval(V(0,.37f,-.70f),V(.15f,.14f,.18f),Ink("CB9B73"),15,8);
            for(int i=0;i<17;i++)
            {
                float a=i*.48f,r=.20f-i*.009f;
                m.Oval(V(.34f,.54f+r*Mathf.Sin(a),-.16f+r*Mathf.Cos(a)),V(.035f,.045f,.046f),brown);
            }
            for(int side=-1;side<=1;side+=2)
            {
                for(int leg=0;!articulated && leg<3;leg++)
                {
                    Vector3 knee=V(side*.43f,.24f,.14f-leg*.13f);
                    m.Beam(V(side*.24f,.28f,.18f-leg*.13f),knee,.055f,red);
                    m.Beam(knee,knee+V(side*.13f,-.19f,.05f),.039f,brown);
                }
                var claw=articulated?m:new DioramaMesh();
                var wrist=articulated?Vector3.zero:V(side*.24f,.31f,.27f);
                claw.Oval(V(side*.38f,.32f,.39f)-wrist,V(side>0?.16f:.12f,.12f,.18f),red);
                head.Beam(V(side*.14f,.36f,.29f),V(side*.17f,.60f,.44f),.048f,red);
                head.Oval(V(side*.17f,.60f,.44f),Vector3.one*.106f,cream);
                AnimalArt.Eye(head,V(side*.17f,.607f,.488f),V(side*.32f,.1f,1),.073f);
                m.Oval(V(side*.116f,.386f,.421f),V(.055f,.026f,.022f),blush,side*7,9);
                claw.Oval(V(side*.425f,.391f,.513f)-wrist,V(.068f,.062f,.139f),red,side*12);
                claw.Oval(V(side*.335f,.282f,.524f)-wrist,V(.054f,.043f,.109f),gold);
                if(!articulated)
                {
                    claw.Beam(Vector3.zero,V(side*.14f,.01f,.12f),.073f,red);
                    var joint=claw.Finish("Waving claw",material,parent);
                    joint.localPosition=wrist;
                    gestures[(side+1)/2]=joint;
                }
            }
        }
        else if(id==1)
        {
            pivot=V(0,.31f,.42f);
            m.Profile(Ink("227876"),20,(.182f,.271f,.36f,0),(.255f,.44f,.58f,0),
                (.35f,.452f,.593f,0),(.471f,.376f,.49f,0),(.555f,.25f,.39f,0),(.599f,.132f,.194f,0));
            m.Oval(V(0,.305f,0),V(.481f,.078f,.624f),Ink("F3BE69"),0,20);
            for(int i=-1;i<=1;i++)
            {
                m.Oval(V(0,.58f-.04f*Mathf.Abs(i),i*.26f),V(.17f,.043f,.15f),Ink("A6D56B"),0,12);
                for(int side=-1;side<=1;side+=2)
                    m.Oval(V(side*.26f,.49f,i*.24f),V(.12f,.045f,.14f),Ink("6DC593"),-side*22,12);
            }
            m.Oval(V(0,.24f,.07f),V(.37f,.13f,.51f),Ink("C6B988"));
            m.Oval(V(0,.30f,-.53f),V(.065f,.072f,.16f),Ink("6E8D57"));
            head.Oval(V(0,.36f,.605f),V(.237f,.208f,.258f),Ink("64C798"),0,18);
            head.Oval(V(0,.276f,.719f),V(.174f,.089f,.16f),cream);
            for(int side=-1;side<=1;side+=2)
            {
                if(!articulated)
                {
                    var limb=new DioramaMesh();
                    limb.Oval(V(side*.16f,-.04f,.05f),V(.30f,.072f,.14f),green,-side*9);
                    var joint=limb.Finish("Resting flipper",material,parent);
                    joint.localPosition=V(side*.27f,.21f,.22f);
                    gestures[(side+1)/2]=joint;
                }
                m.Oval(V(side*.30f,.14f,-.39f),V(.17f,.06f,.14f),green);
                AnimalArt.Eye(head,V(side*.175f,.425f,.754f),V(side*.73f,.13f,.8f),.054f);
                head.Oval(V(side*.174f,.348f,.769f),V(.047f,.023f,.026f),blush,0,9);
                head.Oval(V(side*.055f,.371f,.855f),Vector3.one*.014f,black,0,8);
            }
        }
        else if(id==2)
        {
            pivot=V(0,.492f,.35f);
            m.Oval(V(0,.40f,0),V(.25f,.28f,.53f),brown);
            m.Oval(V(0,.38f,.27f),V(.219f,.19f,.30f),Ink("E8B683"));
            if(!articulated)
            {
                var tail=new DioramaMesh();
                OtterTail(tail,Vector3.zero,brown);
                gestures[0]=tail.Finish("Resting tail",material,parent);
                gestures[0].localPosition=V(0,.26f,-.34f);
            }
            head.Oval(V(0,.636f,.406f),V(.304f,.264f,.267f),brown,0,18);
            for(int side=-1;side<=1;side+=2)
            {
                head.Oval(V(side*.232f,.809f,.34f),Vector3.one*.091f,brown);
                head.Oval(V(side*.242f,.816f,.383f),V(.063f,.063f,.049f),Ink("E9A27C"));
                head.Oval(V(side*.093f,.58f,.621f),V(.121f,.093f,.083f),cream);
                AnimalArt.Eye(head,V(side*.142f,.714f,.628f),V(side*.45f,.25f,1),.051f);
                head.Oval(V(side*.195f,.628f,.601f),V(.051f,.023f,.026f),blush,0,9);
                for(int j=0;j<3;j++)
                    head.Beam(V(side*.14f,.57f,.66f),V(side*.32f,.55f+j*.026f,.64f),.009f,cream);
                foreach(float z in new[]{-.3f,.23f}) m.Oval(V(side*.2f,.14f,z),V(.10f,.09f,.15f),brown);
            }
            head.Oval(V(0,.637f,.699f),V(.063f,.045f,.045f),black);
            head.Oval(V(-.02f,.65f,.737f),Vector3.one*.012f,cream,0,8);
        }
        else
        {
            pivot=V(0,.76f,.024f);
            m.Profile(black,20,(.095f,.127f,.119f,-.035f),(.239f,.229f,.231f,-.023f),
                (.429f,.288f,.261f,0),(.648f,.248f,.213f,.016f),(.822f,.165f,.157f,.023f));
            m.Oval(V(0,.44f,.15f),V(.22f,.29f,.14f),cream);
            head.Oval(V(0,.91f,.04f),V(.272f,.258f,.237f),black,0,18);
            for(int side=-1;side<=1;side+=2)
            {
                head.Oval(V(side*.135f,.92f,.17f),V(.136f,.169f,.12f),cream);
                AnimalArt.Eye(head,V(side*.17f,.977f,.274f),V(side*.55f,.25f,1),.048f);
                head.Oval(V(side*.18f,.889f,.27f),V(.047f,.026f,.021f),blush);
                if(!articulated)
                {
                    var wing=new DioramaMesh();
                    wing.Oval(V(side*.03f,-.15f,-.035f),V(.093f,.28f,.18f),black,side*9);
                    wing.Oval(V(side*.04f,-.28f,-.139f),V(.066f,.134f,.087f),Ink("41516A"),side*12);
                    var joint=wing.Finish("Folded wing",material,parent);
                    joint.localPosition=V(side*.22f,.64f,.01f);
                    gestures[(side+1)/2]=joint;
                }
                m.Oval(V(side*.14f,.095f,.07f),V(.115f,.066f,.17f),red);
            }
            // The tall, flattened bill has contrasting bands visible from the game camera.
            var forward=Quaternion.Euler(90,0,0);
            head.Rings(V(0,.885f,.30f),V(.105f,.18f,.15f),new[]{-.55f,.28f,.59f},new[]{.79f,1f,.83f},16,Ink("FFBB50"),forward);
            head.Rings(V(0,.885f,.30f),V(.105f,.18f,.15f),new[]{.59f,.80f,1.12f,1.22f,1.24f},new[]{.83f,.66f,.32f,.16f,0f},16,red,forward);
        }
        var body=m.Finish(Animals[id],material,parent);
        var face=head.Finish("Curious face",material,body);
        if(gestures!=null) foreach(var joint in gestures) joint.SetParent(body,false);
        body.gameObject.AddComponent<ShoreMotion>().Bind(id,face,pivot,gestures);
        return body;
    }

    internal static void OtterTail(DioramaMesh m,Vector3 origin,Color fur)
    {
        m.Sculpt(12,10,(j,a)=>{
            float t=j/9f;
            float width=j==0 || j==9?0:.14f*(1-.80f*t);
            var center=origin+V(.17f*t*t,-.175f*t,-.71f*t);
            return (center+V(Mathf.Cos(a),Mathf.Sin(a),0)*width,fur);
        });
    }
}
