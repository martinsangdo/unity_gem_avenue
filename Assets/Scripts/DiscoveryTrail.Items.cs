using UnityEngine;
using static DioramaMesh;

internal sealed partial class DiscoveryTrail
{
    Transform Item(int i,Transform parent)
    {
        var m=new DioramaMesh();
        if(level==6)
        {
            if(i==0)
            {
                m.Beam(V(0,-.54f,0),V(0,.6f,0),.072f,Wood);
                m.Oval(V(0,-.45f,0),V(.25f,.37f,.095f),Ink("EAB868"),-7);
                m.Beam(V(-.14f,.57f,0),V(.14f,.57f,0),.07f,Wood,12);
                for(int side=-1;side<=1;side+=2)
                {
                    m.Oval(V(side*.14f,.57f,0),Vector3.one*.07f,Wood,0,10);
                    m.Oval(V(0,-.45f,side*.088f),V(.044f,.26f,.027f),HoneyWood,-7,10);
                    m.Disc(V(0,.05f+side*.084f,0),V(.086f,.042f,.086f),Ink("369B9D"),12);
                }
            }
            else if(i==1)
            {
                m.Rings(Vector3.zero,V(.44f,.49f,.44f),
                    new[]{-.72f,-.67f,-.57f,-.47f,-.18f,.25f,.44f,.61f,.7f},
                    new[]{.94f,1,.97f,.86f,.72f,.68f,.59f,.41f,.12f},24,Ink("E8AD43"));
                Loop(m,V(0,-.309f,0),.416f,.039f,Ink("FFDA74"),true);
                Loop(m,V(0,.10f,0),.30f,.022f,Ink("B97233"),true);
                m.Oval(V(0,-.34f,0),V(.13f,.16f,.13f),Wood);
                Loop(m,V(0,.42f,0),.11f,.04f,Wood,false);
            }
            else
            {
                Loop(m,Vector3.zero,.45f,.14f,Ink("F28A43"),false,true);
            }
        }
        else if(level==7)
        {
            Color rock=Ink("8A7064"),enamel=Ink("E8D5AA");
            if(i==0)
            {
                m.Oval(V(0,-.06f,0),V(.49f,.28f,.29f),rock);
                for(int j=-2;j<=2;j++) m.Oval(V(j*.17f,.12f,0),V(.11f,.22f,.29f),enamel,j*5);
                for(int j=-1;j<=1;j+=2) m.Oval(V(j*.27f,-.29f,0),V(.112f,.22f,.12f),enamel,-j*13);
            }
            else
            {
                m.Oval(Vector3.zero,V(.57f,.47f,.13f),rock);
                if(i==1) Spiral(m,V(0,0,-.15f),.42f,enamel,false);
                else Leaf(m,V(0,0,-.16f),.88f);
            }
        }
        else if(i==0)
        {
            m.Rings(Vector3.zero,V(.45f,1,.39f),new[]{-.29f,-.26f,0,.26f,.29f},
                new[]{.93f,1,1.064f,1,.93f},24,Ink("A485C0"));
            m.Rings(V(0,.3f,0),V(.47f,1,.42f),new[]{-.055f,-.028f,.027f,.055f},
                new[]{.95f,1,1,.94f},24,Ink("B9EBEA"));
            m.Oval(V(0,.355f,0),V(.18f,.016f,.17f),Ink("84C8CA"));
            for(int s=-1;s<=1;s+=2) m.Beam(V(s*.39f,.29f,-.17f),V(s*.19f,-.26f,-.31f),.035f,Ink("DDD1EF"));
        }
        else if(i==1)
        {
            var mouth=V(-.48f,-.29f,0);
            var end=V(.45f,.34f,0);
            m.Beam(mouth,end,.14f,Ink("A9C7B2"),16);
            var axis=(end-mouth).normalized;
            m.Beam(mouth,mouth+axis*.09f,.156f,HoneyWood,16);
            m.Beam(end-axis*.07f,end,.154f,HoneyWood,16);
            m.Beam(end,end+axis*.011f,.098f,Ink("344E53"),14);
            for(int j=-2;j<=2;j++) m.Oval(V(j*.14f,j*.095f+.04f,-.122f),V(.049f,.049f,.04f),Ink("344E53"));
        }
        else
        {
            m.Beam(V(0,-.45f,0),V(0,-.03f,0),.09f,Ink("A9AAA9"),14);
            m.Oval(V(0,-.45f,0),Vector3.one*.108f,HoneyWood);
            m.Oval(V(0,-.03f,0),Vector3.one*.094f,Ink("CBD9DE"));
            for(int s=-1;s<=1;s+=2)
            {
                m.Oval(V(s*.24f,.13f,0),Vector3.one*.07f,Ink("CBD9DE"),0,10);
                m.Oval(V(s*.24f,.54f,0),Vector3.one*.07f,Ink("E5EFF0"),0,10);
                m.Beam(V(0,-.03f,0),V(s*.24f,.13f,0),.07f,Ink("CBD9DE"));
                m.Beam(V(s*.24f,.13f,0),V(s*.24f,.54f,0),.07f,Ink("E5EFF0"));
            }
        }
        return m.Finish(Names[level-6][i],material,parent);
    }
    static Vector3 CirclePoint(float a,float radius,bool flat)=>flat?V(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius):V(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,0);
    // A continuous tube keeps the round sections joined even at the buoy's bands.
    static void Loop(DioramaMesh m,Vector3 p,float radius,float line,Color tint,bool flat,bool striped=false)
    {
        int steps=striped?32:20;
        const int sides=8;
        Vector3 axis=flat?Vector3.down:Vector3.forward;
        Vector3 At(int j,int k)
        {
            float a=(j%steps)*2*Mathf.PI/steps;
            float b=(k%sides)*2*Mathf.PI/sides;
            return p+CirclePoint(a,radius+line*Mathf.Cos(b),flat)+axis*(line*Mathf.Sin(b));
        }
        for(int j=0;j<steps;j++)
        {
            Color color=striped && j%8<2?Color.white:tint;
            var a=At(j,0);var b=At(j+1,0);
            for(int k=1;k<=sides;k++)
            {
                var c=At(j+1,k);var d=At(j,k);
                m.SmoothFace(a,b,c,color);
                m.SmoothFace(a,c,d,color);
                a=d;b=c;
            }
        }
    }
    static void Spiral(DioramaMesh m,Vector3 p,float radius,Color tint,bool flat)
    {
        Vector3 last=p;
        for(int j=1;j<=23;j++)
        {
            Vector3 next=p+CirclePoint(j*.49f,j*radius/23,flat);
            m.Beam(last,next,radius*.095f,tint);
            last=next;
        }
    }
    static void Leaf(DioramaMesh m,Vector3 p,float scale)
    {
        Color green=Ink("B8D992");
        m.Beam(p+V(0,-.46f*scale,0),p+V(0,.46f*scale,0),.043f,green);
        for(int j=-1;j<=1;j++)
        for(int s=-1;s<=1;s+=2)
            m.Oval(p+V(s*.15f,j*.19f,0)*scale,V(.13f,.17f,.05f)*scale,green,-s*40);
    }
}
