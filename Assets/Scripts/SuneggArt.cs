using UnityEngine;
using static DioramaMesh;

internal static class SuneggArt
{
    static readonly Color Orange = Ink("FF943F"), Copper = Ink("C35A26"), Cream = Ink("FFF1CE"),
        InkBlack = Ink("292838"), Teal = Ink("0AB9AD"), Fir = Ink("13846E"), Lime = Ink("97D655"),
        Lawn = Ink("76CC54"), Wood = Ink("986044"), Bark = Ink("674335"), Sand = Ink("F6D186"),
        Gold = Ink("FFC53D"), Red = Ink("ED5347"), White = Ink("FFF9ED"), Slate = Ink("647186");

    internal sealed class RunnerAvatar
    {
        readonly Transform[] arms = new Transform[2], legs = new Transform[2];
        readonly Transform body;
        float stride;

        public RunnerAvatar(Material mat, Transform parent)
        {
            var skin = Ink("D99768");
            var hair = Ink("473538");
            var denim = Ink("28496B");
            var jacket = Ink("259BC1");
            var m = new DioramaMesh();
            m.Block(V(0,1.04f,0), V(.67f,.66f,.43f), jacket);
            m.Block(V(0,1.15f,.22f), V(.12f,.42f,.024f), Cream);
            m.Block(V(0,1.03f,-.245f), V(.43f,.43f,.16f), Copper);
            m.Block(V(0,1.20f,-.32f), V(.48f,.13f,.06f), Sand);
            m.Block(V(0,1.43f,0), V(.24f,.19f,.26f), skin);
            m.Block(V(0,1.70f,0), V(.56f,.49f,.51f), skin);
            m.Block(V(0,1.96f,0), V(.59f,.14f,.54f), hair);
            m.Block(V(0,1.80f,-.21f), V(.57f,.25f,.13f), hair);
            m.Block(V(-.16f,1.88f,.24f), V(.23f,.12f,.07f), hair);
            for (int side=-1; side<=1; side+=2)
                m.Block(V(side*.13f,1.73f,.264f),V(.056f,.07f,.022f),InkBlack);
            m.Block(V(0,1.60f,.264f),V(.11f,.025f,.022f),Bark);
            // A short-brimmed courier cap and brass-buckled satchel read from the orbit camera.
            m.Block(V(0,2.035f,0),V(.61f,.16f,.54f),Teal);
            m.Block(V(0,1.985f,.29f),V(.59f,.06f,.22f),Fir);
            m.Block(V(0,2.045f,.274f),V(.10f,.085f,.02f),Gold);
            m.Block(V(0,1.33f,0),V(.63f,.095f,.46f),Red);
            m.Block(V(-.19f,1.20f,-.24f),V(.12f,.25f,.055f),Red,Quaternion.Euler(0,0,-16));
            m.Block(V(0,.77f,0),V(.69f,.09f,.45f),Bark);
            for(int side=-1;side<=1;side+=2)
            {
                m.Block(V(side*.15f,1.05f,-.334f),V(.055f,.25f,.025f),Bark);
                m.Block(V(side*.15f,1.10f,-.353f),V(.083f,.058f,.021f),Gold);
                m.Block(V(side*.25f,1.17f,.226f),V(.07f,.28f,.025f),Wood);
                m.Block(V(side*.13f+.01f,1.745f,.28f),V(.018f,.022f,.01f),White);
            }
            body = m.Finish("Egg courier", mat, parent);
            for (int i=0; i<2; i++)
            {
                int side = i*2-1;
                var arm = new DioramaMesh();
                arm.Block(V(0,-.12f,0),V(.24f,.26f,.32f),jacket);
                arm.Block(V(0,-.40f,0),V(.21f,.32f,.25f),skin);
                arm.Block(V(0,-.26f,0),V(.245f,.062f,.30f),Cream);
                arms[i] = arm.Finish(side<0?"Left arm":"Right arm",mat,body);
                arms[i].localPosition=V(side*.46f,1.32f,0);

                var leg = new DioramaMesh();
                leg.Block(V(0,-.28f,0),V(.28f,.56f,.34f),denim);
                leg.Block(V(0,-.60f,.045f),V(.30f,.17f,.43f),Cream);
                leg.Block(V(0,-.67f,.045f),V(.31f,.045f,.44f),InkBlack);
                legs[i] = leg.Finish(side<0?"Left leg":"Right leg",mat,body);
                legs[i].localPosition=V(side*.175f,.72f,0);
            }
        }

        public void Hold(Transform item)
        {
            item.SetPositionAndRotation(body.TransformPoint(V(0,1.16f,.56f)),body.rotation);
        }

        public void Animate(float distance, float effort, bool carrying)
        {
            stride = Mathf.Repeat(stride + distance*2.65f, 2*Mathf.PI);
            float swing = Mathf.Sin(stride)*effort;
            for (int i=0; i<2; i++)
            {
                float side = i==0 ? -1 : 1;
                arms[i].localRotation = carrying ? Quaternion.Euler(-70,-side*18,0) : Quaternion.Euler(side*38*swing,0,side*3);
                legs[i].localRotation = Quaternion.Euler(-side*34*swing,0,0);
            }
            body.localPosition = Vector3.up*(.12f + Mathf.Abs(swing)*.065f);
        }
    }

    public static Transform Rooster(Material mat, Transform parent, Color crest)
    {
        var rig=new GameObject("Nest rooster").transform;
        rig.SetParent(parent,false);
        var m = new DioramaMesh();
        var neck = new DioramaMesh();
        var legs=new Transform[2];
        var toes=new Transform[2];
        for(int i=0;i<2;i++)
        {
            var shin=new DioramaMesh();
            shin.Block(Vector3.zero,V(.13f,1,.15f),Gold);
            legs[i]=shin.Finish("Shank",mat,rig);
            var foot=new DioramaMesh();
            foot.Block(V(0,0,.05f),V(.16f,.09f,.22f),Orange);
            for(int toe=-1;toe<=1;toe++)
                foot.Block(V(toe*.065f,-.035f,.16f),V(.055f,.06f,.20f),Orange,Quaternion.Euler(0,toe*16,0));
            toes[i]=foot.Finish("Foot",mat,rig);
        }
        m.Block(V(0,.80f,0),V(.94f,.70f,.87f),Copper);
        neck.Block(V(0,1.37f,.22f),V(.79f,.65f,.68f),Cream);
        for (int s=-1;s<=1;s+=2)
        {
            m.Block(V(s*.48f,.86f,-.04f),V(.17f,.42f,.57f),Orange);
            neck.Block(V(s*.24f,1.46f,.57f),V(.11f,.12f,.04f),InkBlack);
            neck.Block(V(s*.24f,1.56f,.58f),V(.23f,.06f,.05f),Copper,Quaternion.Euler(0,0,s*16));
        }
        neck.Block(V(0,1.34f,.67f),V(.30f,.15f,.25f),Gold);
        neck.Block(V(0,1.17f,.59f),V(.17f,.23f,.10f),Red);
        for (int i=0;i<3;i++)
            neck.Block(V(0,1.74f,.48f-i*.22f),V(.20f,.25f+i*.065f,.19f),crest);
        for (int i=-2;i<=2;i++)
            m.Block(V(i*.18f,1.14f,-.51f),V(.19f,.94f-.12f*Mathf.Abs(i),.19f),
                i%2==0?Fir:Teal,Quaternion.Euler(-22,0,-i*13));
        for(int side=-1;side<=1;side+=2)
        {
            for(int feather=0;feather<3;feather++)
                m.Block(V(side*.58f,.89f-feather*.07f,.13f-feather*.17f),V(.07f,.26f,.14f),feather==1?Red:Gold,Quaternion.Euler(-18,0,0));
            neck.Block(V(side*.24f+.02f,1.48f,.599f),V(.035f,.043f,.02f),White);
            neck.Block(V(side*.18f,1.12f,.56f),V(.22f,.22f,.10f),Sand,Quaternion.Euler(0,0,side*15));
        }
        var torso=m.Finish("Feathers",mat,rig);
        var head=neck.Finish("Head",mat,torso);
        rig.gameObject.AddComponent<RoosterMotion>().Bind(torso,head,legs,toes);
        return rig;
    }

    public static Transform Chick(Material mat, Transform parent, int slot,int tier,Color tint)
    {
        var m = new DioramaMesh();
        var feet=new DioramaMesh();
        Color down = tier==0 ? new[]{Gold,Red,Lime,Orange}[slot%4] : tint;
        for(int i=0;i<tier;i++)
            m.Block(V(-.16f+i*.32f,.87f,.02f),V(.11f,.26f,.12f),Gold,Quaternion.Euler(0,0,20-i*40));
        m.Block(V(0,.48f,0),V(.69f,.62f,.61f),down);
        for (int s=-1;s<=1;s+=2)
        {
            m.Block(V(s*.37f,.46f,.02f),V(.14f,.28f,.36f),Cream);
            m.Block(V(s*.17f,.55f,-.31f),V(.09f,.10f,.04f),InkBlack);
            feet.Block(V(s*.18f,.11f,-.05f),V(.16f,.14f,.25f),Orange);
        }
        m.Block(V(0,.41f,-.36f),V(.18f,.10f,.14f),Orange);
        m.Block(V(.05f,.86f,0),V(.14f,.18f,.14f),down);
        m.Block(V(0,.37f,-.312f),V(.34f,.19f,.024f),Cream);
        m.Block(V(-.09f,.85f,.04f),V(.085f,.15f,.10f),Cream,Quaternion.Euler(0,0,20));
        for(int side=-1;side<=1;side+=2)
            m.Block(V(side*.22f,.47f,-.313f),V(.10f,.045f,.02f),Orange);
        feet.Finish("Chick feet",mat,parent);
        var chick=m.Finish("Pocket chick",mat,parent);
        chick.gameObject.AddComponent<ChickMotion>().SetRhythm(slot);
        return chick;
    }

    public static Transform Egg(Material mat, Transform parent, Color shell)
    {
        const int slices=32, bands=24;
        int top=1+(bands-1)*slices;
        var vertices=new Vector3[top+1];
        var colors=new Color32[vertices.Length];
        var triangles=new int[6*slices*(bands-1)];
        vertices[0]=Vector3.down*.55f;
        vertices[top]=Vector3.up*.55f;
        colors[0]=colors[top]=shell;
        int Ring(int band,int side)=>1+(band-1)*slices+(side%slices);

        for(int band=1;band<bands;band++)
        {
            float latitude=Mathf.PI*band/bands;
            float y=-Mathf.Cos(latitude);
            // A fuller lower half and a gently tapered crown give the shell its egg profile.
            float radius=.4f*Mathf.Sin(latitude)*(1f-.19f*y);
            for(int side=0;side<slices;side++)
            {
                float angle=side*2*Mathf.PI/slices;
                int index=Ring(band,side);
                vertices[index]=V(radius*Mathf.Cos(angle),.55f*y,radius*Mathf.Sin(angle));
                float grain=Mathf.PerlinNoise(vertices[index].x*28+17,vertices[index].z*28+y*11);
                colors[index]=Color.Lerp(shell,shell*.68f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.57f,.82f,grain)));
            }
        }
        int cursor=0;
        void Triangle(int a,int b,int c)
        {
            triangles[cursor++]=a;
            triangles[cursor++]=b;
            triangles[cursor++]=c;
        }
        for(int side=0;side<slices;side++)
        {
            Triangle(0,Ring(1,side),Ring(1,side+1));
            for(int band=1;band<bands-1;band++)
            {
                int a=Ring(band,side), b=Ring(band,side+1);
                int c=Ring(band+1,side), d=Ring(band+1,side+1);
                Triangle(a,c,b); Triangle(b,c,d);
            }
            Triangle(Ring(bands-1,side),top,Ring(bands-1,side+1));
        }
        var mesh=new Mesh {name="Eggshell",vertices=vertices,colors32=colors,triangles=triangles};
        mesh.RecalculateNormals();
        var egg=new GameObject("Egg",typeof(MeshFilter),typeof(MeshRenderer));
        egg.transform.SetParent(parent,false);
        egg.GetComponent<MeshFilter>().sharedMesh=mesh;
        egg.GetComponent<MeshRenderer>().sharedMaterial=mat;
        egg.AddComponent<DioramaMeshLifetime>().owned=mesh;
        return egg.transform;
    }

    public static Transform Island(Material mat, Transform parent)
    {
        var m = new DioramaMesh();
        m.Block(V(0,-1.75f,0),V(185,.25f,185),Ink("4FAECB"));
        m.Block(V(0,-1.08f,0),V(54,1,31),Sand);
        m.Block(V(0,-.52f,0),V(53,.55f,30),Wood);
        m.Block(V(0,-.16f,0),V(52,.25f,29),Ink("87C973"));
        var random = new System.Random(474);
        float Range(float min,float max)=>min+(float)random.NextDouble()*(max-min);
        for(int i=0;i<200;i++)
        {
            float x=Range(-47,47), z=Range(-39,39);
            if(Mathf.Abs(x)<27 && Mathf.Abs(z)<16) continue;
            m.Block(V(x,-1.60f,z),V(Range(.35f,1.9f),.025f,.09f),Ink("88D4D9"));
        }
        // Two broad side trails rejoin the main route at the hatchery and nest.
        for(int side=-1;side<=1;side+=2)
        {
            for(int x=-16;x<=16;x++)
            {
                float z=side*(4f+3f*Mathf.Cos(x*Mathf.PI/32));
                m.Block(V(x,-.023f,z),V(1.06f,.05f,1.38f),Ink("CEC58D"));
            }
            for(int end=-1;end<=1;end+=2)
                m.Block(V(end*16,-.023f,side*2),V(1.1f,.05f,4.1f),Ink("CEC58D"));
        }
        for(int x=-15;x<=15;x++)
        {
            m.Block(V(x,.003f,0),V(.99f,.07f,2.20f),x%3==0?Ink("EBC48E"):Sand);
            for(int side=-1;side<=1;side+=2)
                m.Block(V(x,.042f,side*.96f),V(.91f,.04f,.15f),Cream);
        }
        // Orchard trees, crates and market awnings sit beyond the open running lanes.
        for(int i=0;i<11;i++)
        {
            Vector3 at=V(-22+i*4.4f,0,Range(12.6f,13.3f));
            float h=Range(2.25f,3.2f);
            m.Block(at+V(.15f,.012f,.15f),V(2.5f,.045f,2.1f),Ink("6BAD68"));
            m.Block(at+V(0,h*.42f,0),V(.49f,h*.84f,.50f),Bark);
            m.Block(at+V(0,h,0),V(2.65f,1.15f,2.12f),Fir);
            m.Block(at+V(-.32f,h+.74f,0),V(2.20f,.95f,1.86f),Ink("51AF68"));
            m.Block(at+V(.05f,h+1.32f,.06f),V(1.34f,.37f,1.25f),Lime);
            for(int j=0;j<4;j++)
                m.Block(at+V(-.90f+j*.59f,h+Range(-.34f,.41f),-1.08f),V(.24f,.27f,.22f),j%2==0?Orange:Red);
        }
        for(int i=0;i<4;i++)
        {
            Vector3 at=V(-18+i*10,0,-13.1f);
            Color stripe=i%2==0?Red:Teal;
            m.Block(at+V(0,.41f,0),V(3.4f,.82f,1.4f),Wood);
            m.Block(at+V(0,.86f,0),V(3.65f,.12f,1.62f),Sand);
            foreach(float end in new[]{-1.57f,1.57f})
                m.Block(at+V(end,1.7f,0),V(.16f,1.66f,.16f),Bark);
            for(int j=-3;j<=3;j++)
            {
                Color cloth=j%2==0?Cream:stripe;
                m.Block(at+V(j*.53f,2.63f,0),V(.53f,.17f,2.05f),cloth);
                m.Block(at+V(j*.53f,2.41f,.96f),V(.53f,.31f,.14f),cloth);
                m.Block(at+V(j*.42f,1.06f,.20f),V(.32f,.28f,.35f),j%3==0?Lime:Orange);
            }
        }
        Vector3 beacon=V(24.8f,0,8.7f);
        for(int tier=0;tier<5;tier++)
        {
            float w=1.8f-.16f*tier;
            m.Block(beacon+V(0,.5f+tier,0),V(w,1,w),tier%2==0?Cream:Red);
        }
        m.Block(beacon+V(0,5.02f,0),V(1.74f,.19f,1.74f),Slate);
        m.Block(beacon+V(0,5.50f,0),V(.98f,.85f,.98f),Gold);
        m.Block(beacon+V(0,6.02f,0),V(1.52f,.22f,1.52f),Red);
        m.Block(beacon+V(0,6.27f,0),V(.84f,.29f,.84f),Copper);
        for(int i=0;i<135;i++)
        {
            float x=Range(-24,24),z=Range(-11,11);
            if(Mathf.Abs(z)<2 || Mathf.Abs(Mathf.Abs(z)-(4+3*Mathf.Cos(x*Mathf.PI/32)))<1.1f || Mathf.Abs(Mathf.Abs(x)-16)<1.4f) continue;
            Vector3 at=V(x,0,z);
            m.Block(at,V(.54f,.04f,.37f),Ink("79BA6B"));
            m.Block(at+V(0,.085f,0),V(.07f,.17f,.07f),Fir);
            if(i%3==0)m.Block(at+V(0,.18f,0),V(.18f,.10f,.18f),i%2==0?Cream:Gold);
        }
        // Paired pennants mark each end of the raid from across the meadow.
        for(int end=-1;end<=1;end+=2)
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 at=V(end*17.2f,0,side*2.9f);
            m.Block(at+V(0,1.7f,0),V(.14f,3.4f,.14f),Wood);
            m.Block(at+V(0,2.92f,.43f*side),V(.10f,.87f,.82f),end<0?Teal:Red);
            m.Block(at+V(0,2.38f,.28f*side),V(.10f,.23f,.50f),end<0?Teal:Red);
            m.Block(at+V(0,3.49f,0),V(.20f,.20f,.20f),Gold);
        }
        // Stepped islands and cloud bricks give every orbit angle a horizon.
        for(int i=0;i<22;i++)
        {
            float angle=i*Mathf.PI*2/22;
            Vector3 at=V(Mathf.Cos(angle)*Range(43,62),-1.5f,Mathf.Sin(angle)*Range(39,50));
            float width=Range(4,9),height=Range(1.5f,4.4f);
            m.Block(at+Vector3.up*height*.5f,V(width,height,5),Ink("76ADB1"));
            m.Block(at+Vector3.up*(height+.52f),V(width*.71f,1.05f,3.8f),Ink("88C4AB"));
            if(i%3!=0) continue;
            at.y=Range(6,9);
            m.Block(at,V(4.5f,.47f,1),White);
            m.Block(at+V(-.43f,.39f,0),V(2.1f,.36f,.9f),White);
        }
        return m.Finish("Brick meadow",mat,parent);
    }

    public static Vector3 DisplayPosition(int slot)
    {
        int row=slot/4;
        float side=row%2==0 ? -1 : 1;
        return V((slot%4-1.5f)*1.65f,.20f,side*(3.3f+1.55f*(row/2)));
    }

    public static Transform DisplayDeck(Material mat, Transform parent, int capacity)
    {
        var mesh=new DioramaMesh();
        mesh.Block(V(0,-.03f,0),V(6.9f,.15f,5.25f),Wood);
        for(int row=0; row<capacity/4; row++)
        {
            float z=DisplayPosition(row*4).z;
            mesh.Block(V(0,.015f,z),V(6.9f,.18f,1.62f),Wood);
            for(int column=0;column<4;column++)
            {
                Vector3 center=DisplayPosition(row*4+column);
                mesh.Block(V(center.x,.13f,z),V(1.59f,.09f,1.47f),Sand);
                mesh.Block(V(center.x,.18f,z),V(1.22f,.03f,1.09f),Teal);
            }
            foreach(float x in new[]{-3.38f,3.38f})
            {
                mesh.Block(V(x,.26f,z),V(.14f,.52f,.14f),Bark);
                mesh.Block(V(x,.56f,z),V(.19f,.12f,.19f),Gold);
            }
        }
        return mesh.Finish("Hatchery display deck",mat,parent);
    }

    public static Transform Hatchery(Material mat, Transform parent)
    {
        var m = new DioramaMesh();
        m.Block(V(0,.035f,0),V(3.45f,.15f,3.45f),Cream);
        m.Block(V(0,.12f,0),V(3.2f,.05f,3.2f),Teal);
        Vector3 tower=V(-.94f,0,2.13f);
        m.Block(tower+V(0,.75f,0),V(1.19f,1.5f,1.02f),Cream);
        m.Block(tower+V(0,.44f,-.52f),V(.39f,.84f,.05f),Wood);
        for(int i=0;i<3;i++)
            m.Block(tower+V(0,1.62f+i*.22f,0),V(1.55f-.38f*i,.23f,1.38f-.24f*i),Red);
        m.Finish("Hatchery mill",mat,parent);
        var sails=new DioramaMesh();
        for(int i=0;i<4;i++)
        {
            Quaternion q=Quaternion.Euler(0,0,20+90*i);
            sails.Block(q*V(0,.44f,0),V(.075f,.88f,.08f),Wood,q);
            sails.Block(q*V(.10f,.62f,-.05f),V(.21f,.41f,.075f),White,q);
        }
        sails.Block(Vector3.zero,V(.20f,.20f,.18f),Gold);
        var blades=sails.Finish("Windmill sails",mat,parent);
        blades.localPosition=tower+V(0,1.53f,-.78f);
        return blades;
    }

    public static void Nest(Material mat, Transform parent, Color trim)
    {
        var m = new DioramaMesh();
        m.Block(V(0,.06f,0),V(2.30f,.17f,2.30f),Wood);
        m.Block(V(0,.16f,0),V(2.05f,.055f,2.05f),Sand);
        for(int side=-1;side<=1;side+=2)
        {
            m.Block(V(side*1.12f,.25f,0),V(.18f,.23f,2.45f),Copper);
            m.Block(V(0,.25f,side*1.12f),V(2.10f,.23f,.18f),Copper);
            for(int end=-1;end<=1;end+=2)
                m.Block(V(side*1.12f,.35f,end*1.12f),V(.27f,.35f,.27f),trim);
        }
        m.Block(V(0,1.04f,1.35f),V(.10f,2.1f,.10f),Wood);
        m.Block(V(.36f,1.83f,1.35f),V(.66f,.43f,.075f),trim);
        m.Finish("Egg crate",mat,parent);
    }
}
