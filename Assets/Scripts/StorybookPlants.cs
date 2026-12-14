using UnityEngine;
using static DioramaMesh;

// Curled leaves and cupped petals share the host scenery mesh and material.
internal static class StorybookPlants
{
    static Vector3 Radial(float angle)=>V(Mathf.Cos(angle),0,Mathf.Sin(angle));

    static readonly float[] CrownY={-1,-.78f,-.43f,.03f,.45f,.77f,.92f,1};
    static readonly float[] CrownR={0,.57f,.88f,1,.92f,.67f,.39f,0};

    public static void Crown(DioramaMesh m,Vector3 center,Vector3 size,Color shade,Color sunny,float phase)
    {
        m.Sculpt(16,CrownY.Length,(j,a)=>{
            float h=CrownY[j],r=CrownR[j];
            float lobe=Mathf.Cos(4*a+phase+h)+.54f*Mathf.Sin(3*a-phase);
            float w=r*(.96f+.11f*lobe);
            var local=V(w*Mathf.Cos(a)+h*.1f,h+r*.1f*lobe,w*Mathf.Sin(a));
            return (center+Vector3.Scale(size,local),Color.Lerp(shade,sunny,.47f+.47f*h+.09f*lobe*r));
        });
    }

    // An arched spine with a plump, tapered cross-section. Even the short
    // grass is closed so it keeps its shape when the camera turns around.
    public static void Blade(DioramaMesh m,Vector3 start,Vector3 tip,float halfWidth,Color shade,Color light)
    {
        var axis=tip-start;
        var side=Vector3.Cross(axis,Vector3.up).normalized;
        if(side.sqrMagnitude<.01f) side=Vector3.right;
        var normal=Vector3.Cross(side,axis).normalized;
        m.Sculpt(6,5,(j,a)=>{
            float t=j*.25f;
            float w=j==1?.76f:j==2?1:j==3?.68f:0;
            float lift=4*t*(1-t)*halfWidth;
            var spine=start+axis*t+Vector3.up*lift;
            var p=spine+halfWidth*w*(side*Mathf.Cos(a)+normal*(.36f*Mathf.Sin(a)));
            return (p,Color.Lerp(shade,light,t+.11f*w*Mathf.Sin(a)));
        });
    }

    public static void Rosette(DioramaMesh m,Vector3 basePoint,float angle,float size,Color shade,Color light,int count=9)
    {
        for(int i=0;i<count;i++)
        {
            Vector3 radial=Radial(angle+i*2.4f);
            float rise=.29f+.14f*(i%4);
            Vector3 tip=basePoint+(radial*(.94f-rise*.8f)+Vector3.up*rise)*size;
            Blade(m,basePoint,tip,size*(.129f+.012f*(i%3)),shade,light);
        }
    }

    static readonly Color Pollen=Ink("FFB029"),Cream=Ink("FFF0B0");
    public static void Blossom(DioramaMesh m,Vector3 center,float radius,float angle,Color color)
    {
        bool large=radius>.23f;
        var throat=Color.Lerp(color,Pollen,.48f);
        var rim=Color.Lerp(color,Color.white,.26f);
        for(int i=0;i<5;i++)
        {
            var dir=Radial(angle+i*Mathf.PI*.4f);
            var side=Vector3.Cross(dir,Vector3.up);
            float lift=.29f+.07f*Mathf.Sin(i*2.4f+angle);
            // Wider at the lip than at the throat, with a gentle cup.
            m.Sculpt(large?10:6,large?6:4,(j,a)=>{
                float t=j/(large?5f:3f);
                float width=large ? (j==1?.52f:j==2?.88f:j==3?1:j==4?.82f:0)
                                  : (j==1?.74f:j==2?1:0);
                var across=side*(.405f*Mathf.Cos(a));
                float y=lift*t*t+width*(.126f*Mathf.Sin(a)+.075f*Mathf.Abs(Mathf.Cos(a)));
                var local=dir*(.06f+.99f*t)+across*width+Vector3.up*y;
                var tint=t<.5f?Color.Lerp(throat,color,t*2):Color.Lerp(color,rim,t*2-1);
                return (center+local*radius,tint);
            });
        }
        m.Sculpt(large?14:7,5,(j,a)=>{
            float width=j==1?.28f:j==2?.35f:j==3?.26f:0;
            var p=center+radius*(Radial(a)*width+Vector3.up*(j*.092f-.04f));
            return (p,Color.Lerp(Pollen,Cream,j==4?.88f:j*.09f));
        });
    }
}
