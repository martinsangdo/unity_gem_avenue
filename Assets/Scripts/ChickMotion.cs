using UnityEngine;

public sealed class ChickMotion : MonoBehaviour
{
    Transform face,eyes;
    Transform[] wings,feet;
    Vector3 previous;
    float offset,period,stride,activity;

    public void Bind(int slot,int tier,Transform head,Transform gaze,Transform[] down,Transform[] toes)
    {
        offset=slot*2.37f+tier*.79f;
        period=4.2f+(slot%5)*.43f+.17f*tier;
        face=head;eyes=gaze;wings=down;feet=toes;
        previous=transform.parent.position;
        Pose(0);
    }

    void OnEnable()
    {
        if(face) previous=transform.parent.position;
    }

    void LateUpdate()
    {
        if(!face || Time.deltaTime<=0) return;
        var current=transform.parent.position;
        var travel=current-previous;
        travel.y=0;
        previous=current;
        float distance=travel.magnitude;
        if(distance>1) distance=0;
        stride=Mathf.Repeat(stride+distance/.8f,1);
        activity=Mathf.MoveTowards(activity,Mathf.Clamp01(distance/Time.deltaTime),9*Time.deltaTime);
        Pose(activity);
    }

    static float Pulse(float t,float duration)
    {
        if(t<=0 || t>=duration) return 0;
        float wave=Mathf.Sin(Mathf.PI*t/duration);
        return wave*wave;
    }

    void Pose(float moving)
    {
        float t=Time.time+offset;
        float beat=Mathf.Repeat(t,period);
        float dip=(Pulse(beat,.46f)+Pulse(beat-.58f,.39f))*(1-moving);
        float glance=Mathf.Sin(t*1.27f)*Pulse(beat-1.28f,period-1.28f)*(1-moving);
        float fluff=Pulse(beat-1.02f,.78f);
        // A curious head tilt and alternating wing flick follow the double peck.
        float tilt=Pulse(beat-1.82f,.95f)*(1-moving);
        float step=stride*2*Mathf.PI;
        float sway=Mathf.Cos(step)*moving;
        // A chick's beak faces local -Z. Lower its neck while the toes
        // remain planted, then flick both wings as the down settles.
        transform.localPosition=new Vector3(.033f*sway,
            .009f*Mathf.Sin(t*3)-.052f*dip+.055f*moving*Mathf.Sin(step)*Mathf.Sin(step),-.034f*dip);
        face.localPosition=new Vector3(0,.473f-.091f*dip,.006f-.151f*dip);
        face.localRotation=Quaternion.Euler(-53*dip+3*sway,23*glance,7*glance-4*sway+14*tilt);
        AnimalArt.Blink(eyes,t,period*.72f);
        for(int i=0;i<2;i++)
        {
            int side=i*2-1;
            float cycle=Mathf.Repeat(stride+i*.5f,1);
            float swing=Mathf.Clamp01(2*cycle-1);
            float z=cycle<.5f?.2f*(4*cycle-1):Mathf.SmoothStep(.2f,-.2f,swing);
            feet[i].localPosition=new Vector3(side*.142f,.11f*moving*Mathf.Sin(swing*Mathf.PI),-.045f+z*moving);
            wings[i].localRotation=Quaternion.Euler(9*sway,0,
                side*(fluff*(39+25*Mathf.Sin(23*t+side*.65f))+moving*(29+13*Mathf.Sin(step))+4*dip));
        }
    }
}
