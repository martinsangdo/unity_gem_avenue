using UnityEngine;
using static DioramaMesh;

// A single mesh for the raised garden and all stationary buildings.
// Only swing seats and windmill sails need separate pivots.
internal static class VillageArt
{
    static readonly Color Timber=Ink("92523D"), Honey=Ink("EDAB5C"), Cream=Ink("FFF0C6"),
        Coral=Ink("F45C56"), Teal=Ink("21A798"), Gold=Ink("FFCC4D"), Leaf=Ink("86CF57"),
        Fern=Ink("31865D"), Sky=Ink("64DCE9"), Glass=Ink("276779");

    public static void Green(DioramaMesh m)
    {
        m.SoftBox(V(0,.016f,0),V(5.58f,.23f,4.24f),Honey,.105f);
        m.SoftBox(V(0,.107f,0),V(5.57f,.146f,4.23f),Ink("9BD35B"),.07f);
        for(int i=-6;i<=6;i++)
            m.Oval(V(i*.419f,.178f,.026f*Mathf.Sin(i)),V(.18f,.014f,.11f),Cream,0,10);
        for(int side=-1;side<=1;side+=2)
        for(int i=-2;i<=2;i++)
            m.Oval(V(side*.92f,.178f,i*.81f+.32f),V(.075f,.012f,.117f),Honey,0,10);
    }

    public static Transform Build(DioramaMesh m,Vector3 p,int kind,Material mat,Transform parent)
    {
        switch(kind)
        {
            case 1: House(m,p,false); break;
            case 2: AppleTree(m,p); break;
            case 3: Flowers(m,p); break;
            case 4: Pool(m,p); break;
            case 5: return Swing(m,p,mat,parent);
            case 6: Bridge(m,p); break;
            case 7: Fence(m,p); break;
            case 8:
                House(m,p,true);
                return Sails(p,mat,parent);
        }
        return null;
    }

    static void House(DioramaMesh m,Vector3 p,bool mill)
    {
        p+=V(0,0,.21f);
        float h=mill?1.3f:.88f;
        m.Rings(p,Vector3.one,new[]{0,.065f,h*.58f,h},new[]{.55f,.58f,.54f,mill?.37f:.51f},20,Cream);
        m.Disc(p+V(0,.05f,0),V(.6f,.055f,.6f),Honey);
        var top=p+V(0,h,0);
        m.DomeTiles(top,mill?.53f:.68f,.53f,mill?Teal:Coral,Gold);
        m.Oval(top+V(0,.52f,0),V(.115f,.13f,.115f),Gold);
        m.SoftBox(p+V(0,.194f,-.54f),V(.35f,.39f,.116f),Timber,.058f);
        m.Oval(p+V(0,.36f,-.535f),V(.177f,.15f,.06f),Timber);
        m.Oval(p+V(.087f,.216f,-.604f),Vector3.one*.039f,Gold);
        for(int i=0;i<4;i++)
        {
            float a=i*Mathf.PI*.5f+Mathf.PI*.25f;
            Vector3 radial=V(Mathf.Cos(a),0,Mathf.Sin(a));
            var at=p+radial*(mill?.477f:.52f)+V(0,.48f,0);
            m.Oval(at,Vector3.one*.147f,Glass);
            m.Oval(at+radial*.039f,Vector3.one*.122f,Gold);
            m.Beam(at+radial*.158f-Vector3.up*.11f,at+radial*.158f+Vector3.up*.11f,.016f,Timber);
        }
    }

    static Transform Sails(Vector3 p,Material mat,Transform parent)
    {
        var m=new DioramaMesh();
        for(int i=0;i<4;i++)
        {
            Quaternion q=Quaternion.Euler(0,0,i*90);
            m.Beam(Vector3.zero,q*V(0,.62f,0),.035f,Timber);
            m.SoftBox(q*V(.074f,.433f,0),V(.175f,.416f,.066f),i%2==0?Cream:Gold,.032f,q);
        }
        m.Oval(Vector3.zero,V(.115f,.115f,.096f),Coral);
        m.Oval(V(0,0,-.077f),Vector3.one*.057f,Cream);
        var rotor=m.Finish("Buttercup sails",mat,parent);
        rotor.localPosition=p+V(0,1.32f,-.447f);
        return rotor;
    }

    static void AppleTree(DioramaMesh m,Vector3 p)
    {
        var fork=p+V(-.08f,.93f,.14f);
        m.Beam(p,fork,.132f,Timber,12);
        for(int i=0;i<5;i++)
        {
            float angle=i*2.4f;
            Vector3 side=V(Mathf.Cos(angle),0,Mathf.Sin(angle));
            m.Beam(p+Vector3.up*.19f,p+side*.31f,.056f,Timber);
            var crown=fork+side*.35f+V(0,.27f+.13f*Mathf.Sin(i),0);
            m.Beam(fork-Vector3.up*.24f,crown,.071f,Timber);
            StorybookPlants.Crown(m,crown,V(.435f,.407f,.431f),Fern,Leaf,angle);
            var apple=crown+side*.395f-V(0,.08f,0);
            m.Oval(apple,V(.12f,.105f,.118f),Coral);
            m.Oval(apple+V(.045f,.117f,0),V(.078f,.033f,.036f),Fern,28,8);
            m.Oval(apple+V(-.036f,.042f,-.103f),Vector3.one*.023f,Cream,0,8);
        }
        StorybookPlants.Crown(m,fork+V(.1f,.61f,0),V(.48f,.37f,.49f),Leaf,Ink("C7EA6E"),2);
    }

    static void Flowers(DioramaMesh m,Vector3 p)
    {
        m.SoftBox(p+V(0,.093f,.29f),V(1.49f,.2f,.79f),Honey,.094f);
        m.SoftBox(p+V(0,.182f,.29f),V(1.27f,.066f,.63f),Timber,.032f);
        for(int i=0;i<7;i++)
        {
            var foot=p+V((i-3)*.18f,.21f,i%2==0?.5f:.09f);
            var bud=foot+V(.06f*Mathf.Cos(i),.24f+.21f*(i%2==0?1:0),-.04f);
            m.Beam(foot,bud,.023f,Fern);
            StorybookPlants.Rosette(m,foot,i,.28f,Fern,Leaf,5);
            StorybookPlants.Blossom(m,bud,.187f,i,i%3==0?Coral:i%3==1?Cream:Gold);
        }
    }

    static void Pool(DioramaMesh m,Vector3 p)
    {
        m.Oval(p+V(0,.012f,0),V(.854f,.089f,.784f),Teal,0,20);
        m.Oval(p+V(0,.039f,0),V(.76f,.082f,.71f),Sky,0,20);
        for(int i=0;i<9;i++)
        {
            float a=i*2.4f;
            m.Oval(p+V(.78f*Mathf.Cos(a),.063f,.72f*Mathf.Sin(a)),
                V(.126f,.096f,.133f),i%2==0?Cream:Honey,0,9);
        }
        m.Oval(p+V(-.48f,.111f,.365f),V(.204f,.021f,.17f),Fern);
        StorybookPlants.Blossom(m,p+V(-.48f,.139f,.365f),.145f,0,Ink("FF9CCE"));
        m.Oval(p+V(.12f,.11f,-.48f),V(.156f,.012f,.033f),Color.white);
    }

    static Transform Swing(DioramaMesh m,Vector3 p,Material mat,Transform parent)
    {
        var pivot=p+V(0,1.1f,0);
        m.Beam(pivot-Vector3.right*.765f,pivot+Vector3.right*.765f,.074f,Honey);
        var seat=new DioramaMesh();
        seat.SoftBox(V(0,-.831f,0),V(.77f,.102f,.57f),Coral,.047f);
        for(int s=-1;s<=1;s+=2)
        {
            var end=pivot+V(s*.61f,0,0);
            m.Beam(end,p+V(s*.68f,0,.45f),.068f,Teal);
            m.Beam(end,p+V(s*.68f,0,-.45f),.068f,Teal);
            m.Oval(end,Vector3.one*.112f,Gold);
            seat.Beam(V(s*.36f,0,0),V(s*.36f,-.84f,0),.023f,Timber);
            seat.Oval(V(s*.36f,-.764f,0),Vector3.one*.062f,Gold);
        }
        var toy=seat.Finish("Rocking swing",mat,parent);
        toy.localPosition=pivot;
        return toy;
    }

    static void Bridge(DioramaMesh m,Vector3 p)
    {
        Pool(m,p);
        for(int i=-4;i<=4;i++)
        {
            float x=i*.18f;
            var board=p+V(x,.285f-.335f*x*x,0);
            m.SoftBox(board,V(.178f,.12f,.875f),i%2==0?Coral:Honey,.048f,Quaternion.Euler(0,0,-33*x));
            if(i%2!=0) continue;
            var post=board+V(0,.18f,.38f);
            m.Beam(board+V(0,0,.38f),post+Vector3.up*.134f,.045f,Timber);
            m.Oval(post+Vector3.up*.135f,Vector3.one*.076f,Gold);
            if(i>-4) m.Beam(post,post+V(-.36f,.335f*(x*x-(x-.36f)*(x-.36f)),0),.041f,Timber);
        }
    }

    static void Fence(DioramaMesh m,Vector3 p)
    {
        m.SoftBox(p+V(0,.26f,.367f),V(1.65f,.12f,.09f),Honey,.04f);
        for(int i=-3;i<=3;i++)
        {
            var post=p+V(i*.236f,0,.31f);
            float h=.54f+.117f*Mathf.Cos(i*1.88f);
            m.SoftBox(post+V(0,h*.5f,0),V(.18f,h,.125f),Cream,.06f);
            m.Oval(post+V(0,h,0),V(.092f,.072f,.064f),i%2==0?Teal:Coral);
        }
        for(int s=-1;s<=1;s+=2)
            StorybookPlants.Rosette(m,p+V(s*.69f,0,.18f),s,.42f,Fern,Leaf,7);
    }
}
