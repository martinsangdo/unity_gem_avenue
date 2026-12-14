using UnityEngine;
using static DioramaMesh;

// Face details stay in the animal's existing mesh. Place the reflection
// toward the sky and slightly off centre so it reads from either side.
internal static class AnimalArt
{
    static readonly Color Pupil=Ink("30253D"),Reflection=Ink("FFFAED");
    public static void Blink(Transform eyes,float clock,float period)
    {
        float phase=Mathf.Repeat(clock,period);
        if(phase>.17f) { eyes.localScale=Vector3.one; return; }
        float open=Mathf.SmoothStep(.085f,1,Mathf.Abs(phase-.085f)/.085f);
        eyes.localScale=new Vector3(1,open,1);
    }

    public static void Eye(DioramaMesh m,Vector3 center,Vector3 outward,float radius)
    {
        var forward=outward.normalized;
        var right=Vector3.Cross(Vector3.up,forward).normalized;
        var up=Vector3.Cross(forward,right);
        m.Oval(center,V(1,1.18f,1)*radius,Pupil,0,radius>=.06f?14:10);
        var highlight=center+(forward*.87f+up*.43f-right*.23f)*radius;
        m.Oval(highlight,Vector3.one*(radius*.31f),Reflection,0,8);
    }
}
