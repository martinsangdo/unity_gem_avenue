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
                m.Rings(V(-.14f,.1f,0),V(.26f,.53f,.17f),new[]{-1f,-.55f,.45f,1f},new[]{.52f,1f,.85f,.22f},6,green,Quaternion.Euler(0,10,22));
                m.Oval(V(.17f,0,.09f),V(.16f,.37f,.15f),Ink("88F2DA"),-20,7);
            } else if(id==1) {
                m.Oval(Vector3.zero,V(.6f,.14f,.54f),Ink("CB91AE"));
                m.Oval(V(0,.27f,0),Vector3.one*.32f,cream);
            } else if(id==2) {
                m.Oval(Vector3.zero,V(.49f,.39f,.22f),gold,12,9);
                for(int i=0;i<7;i++) m.Block(V(.22f*Mathf.Cos(i*.7f),.21f*Mathf.Sin(i*.7f),.22f),Vector3.one*.13f,brown);
            } else {
                m.Oval(Vector3.zero,V(.54f,.14f,.54f),gold);
                m.Disc(V(0,.15f,0),V(.43f,.01f,.43f),cream);
                m.Block(V(0,.19f,.15f),V(.12f,.08f,.31f),red);
                m.Block(V(0,.19f,-.15f),V(.12f,.08f,.31f),black);
            }
        } else {
            if(id==0)
            {
                m.Oval(V(0,.35f,.12f),V(.33f,.19f,.33f),red);
                m.Oval(V(0,.53f,-.16f),V(.39f,.38f,.44f),Ink("CF9162"),12);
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
                    m.Oval(V(side*.38f,.32f,.39f),V(side>0?.16f:.12f,.12f,.18f),red);
                    m.Beam(V(side*.14f,.40f,.29f),V(side*.17f,.57f,.44f),.035f,red);
                    m.Oval(V(side*.17f,.57f,.44f),Vector3.one*.059f,black);
                }
            }
            else if(id==1)
            {
                m.Oval(V(0,.35f,0),V(.43f,.26f,.58f),Ink("607343"));
                for(int i=-1;i<=1;i++)
                {
                    m.Oval(V(0,.58f-.04f*Mathf.Abs(i),i*.26f),V(.17f,.043f,.15f),Ink("93864D"),0,6);
                    for(int side=-1;side<=1;side+=2)
                        m.Oval(V(side*.26f,.49f,i*.24f),V(.12f,.045f,.14f),Ink("79874E"),side*22,6);
                }
                m.Oval(V(0,.24f,.07f),V(.37f,.13f,.51f),Ink("C6B988"));
                m.Oval(V(0,.30f,-.53f),V(.065f,.072f,.16f),Ink("6E8D57"));
                m.Oval(V(0,.35f,.58f),V(.17f,.15f,.23f),Ink("80A570"));
                m.Oval(V(0,.285f,.70f),V(.13f,.07f,.13f),Ink("D3CDA3"));
                for(int side=-1;side<=1;side+=2)
                {
                    if(!articulated) m.Oval(V(side*.43f,.17f,.27f),V(.30f,.065f,.14f),green,side*15);
                    m.Oval(V(side*.30f,.14f,-.39f),V(.17f,.06f,.14f),green);
                    m.Oval(V(side*.125f,.41f,.68f),Vector3.one*.043f,Ink("E0D998"));
                    m.Oval(V(side*.146f,.412f,.698f),Vector3.one*.033f,black);
                    m.Oval(V(side*.081f,.384f,.78f),Vector3.one*.015f,black);
                }
            }
            else if(id==2)
            {
                m.Oval(V(0,.40f,0),V(.25f,.28f,.53f),brown);
                m.Oval(V(0,.38f,.27f),V(.219f,.19f,.30f),Ink("B69368"));
                if(!articulated) m.Beam(V(0,.26f,-.34f),V(.07f,.15f,-.81f),.12f,brown);
                if(!articulated) m.Beam(V(.07f,.15f,-.81f),V(.18f,.10f,-1),.065f,brown);
                m.Oval(V(0,.62f,.40f),V(.24f,.23f,.23f),brown);
                for(int side=-1;side<=1;side+=2)
                {
                    m.Oval(V(side*.20f,.79f,.34f),Vector3.one*.074f,brown);
                    m.Oval(V(side*.1f,.58f,.57f),V(.11f,.082f,.09f),cream);
                    m.Oval(V(side*.115f,.69f,.58f),Vector3.one*.036f,black);
                    for(int j=0;j<3;j++)
                        m.Beam(V(side*.14f,.57f,.61f),V(side*.32f,.55f+j*.026f,.64f),.009f,cream);
                    foreach(float z in new[]{-.3f,.23f}) m.Oval(V(side*.2f,.14f,z),V(.10f,.09f,.15f),brown);
                }
                m.Oval(V(0,.62f,.64f),V(.057f,.043f,.04f),black);
            }
            else
            {
                m.Oval(V(0,.49f,0),V(.28f,.40f,.25f),black);
                m.Oval(V(0,.44f,.15f),V(.22f,.29f,.14f),cream);
                m.Oval(V(0,.91f,.04f),V(.245f,.235f,.23f),black);
                for(int side=-1;side<=1;side+=2)
                {
                    m.Oval(V(side*.135f,.92f,.17f),V(.115f,.15f,.1f),cream);
                    m.Oval(V(side*.17f,.96f,.239f),Vector3.one*.035f,black);
                    if(!articulated) m.Oval(V(side*.25f,.49f,-.025f),V(.085f,.28f,.18f),black,side*9);
                    m.Oval(V(side*.14f,.095f,.07f),V(.115f,.066f,.17f),red);
                }
                // The tall, flattened bill has contrasting bands visible from the game camera.
                var forward=Quaternion.Euler(90,0,0);
                m.Rings(V(0,.885f,.30f),V(.105f,.18f,.15f),new[]{-.55f,.28f,.59f},new[]{.79f,1f,.83f},8,Ink("E4AF58"),forward);
                m.Rings(V(0,.885f,.30f),V(.105f,.18f,.15f),new[]{.59f,.80f,1.24f},new[]{.83f,.66f,.08f},8,red,forward);
            }
        }
        return m.Finish(animal?Animals[id]:Names[id],material,parent);
    }
}
