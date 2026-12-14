using UnityEngine;
using static DioramaMesh;

// A worn, asymmetrical shoulder and an undercut foot. Vary the broad faces
// by position so adjacent stones size and weather differently on each bank.
internal static class StorybookStone
{
    static readonly float[] Height={-1,-.82f,-.51f,-.09f,.36f,.68f,.89f,.97f,1};
    static readonly float[] Width={0,.65f,.94f,1,.92f,.76f,.51f,.28f,0};
    static readonly Color Sun=Ink("FFE9C8"),Shade=Ink("392F51");
    public static void Build(DioramaMesh m,Vector3 center,Vector3 radii,Color color,float tilt=0)
    {
        float phase=center.x*2.13f+center.z*1.71f;
        var rotation=Quaternion.Euler(0,0,tilt);
        float lean=.18f*Mathf.Sin(phase);
        var shadow=Color.Lerp(color,Shade,.24f);
        var light=Color.Lerp(color,Sun,.19f);
        bool small=radii.sqrMagnitude<.35f;
        int sides=small?10:radii.sqrMagnitude<3?14:20;
        m.Sculpt(sides,small?5:Height.Length,(row,a)=>{
            if(small) row*=2;
            float h=Height[row],r=Width[row];
            float fold=Mathf.Cos(3*a+phase+.43f*h);
            float w=r*(.94f+.065f*fold+.045f*Mathf.Sin(5*a-phase));
            var local=V(w*Mathf.Cos(a)+lean*h,h+r*(.055f*fold+.09f*Mathf.Sin(a+phase)),
                w*Mathf.Sin(a)-.08f*h);
            var tint=Color.Lerp(shadow,light,.5f+.46f*h+.1f*r*fold);
            return (center+rotation*Vector3.Scale(radii,local),tint);
        });
    }
}
