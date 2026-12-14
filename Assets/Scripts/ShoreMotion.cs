using UnityEngine;

// Display pets, hidden visitors and free-ranging animals share their face rig.
// The parent stays under the control of the deck, encounter or pickup script.
public sealed class ShoreMotion : MonoBehaviour
{
    int species;
    Transform face;
    Vector3 hinge;
    float offset;
    Transform[] gestures;

    public void Bind(int id,Transform head,Vector3 pivot,Transform[] limbs)
    {
        species=id;
        face=head;
        hinge=pivot;
        gestures=limbs;
        offset=Mathf.Repeat((transform.parent.GetSiblingIndex()+transform.GetSiblingIndex()*3)*2.37f,6.28f);
    }

    void LateUpdate()
    {
        bool resting=gestures!=null;
        float t=Time.time+offset;
        float breathe=Mathf.Sin(t*(2.1f+.15f*species));
        float interest=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.42f,.68f,Mathf.Sin(.93f*t)));
        float turn=interest*Mathf.Sin(1.5f*t);
        float dip=Mathf.Pow(Mathf.Max(0,Mathf.Sin(2.1f*t)),4)*interest;
        float pitch=0,roll=0,lift=.008f*breathe;
        switch(species)
        {
            case 0: // Eye stalks stretch together when the crab inspects something.
                lift+=.036f*interest;
                roll=7*turn;
                break;
            case 1:
                pitch=-12*interest+4*breathe;
                lift+=.018f*interest;
                break;
            case 2:
                roll=12*turn;
                pitch=5*Mathf.Sin(6*t)*interest;
                break;
            default:
                pitch=(resting?24:6)*dip-4*breathe;
                roll=-8*turn;
                break;
        }
        var pose=Quaternion.Euler(pitch,(resting?22:10)*turn,roll);
        face.localRotation=pose;
        face.localPosition=hinge-pose*hinge+Vector3.up*lift;
        if(!resting) return;
        // Gestures follow the gaze, with quieter intervals between them.
        float stretch=interest*interest;
        for(int i=0;i<gestures.Length;i++)
        {
            int side=i*2-1;
            gestures[i].localRotation=species switch
            {
                0=>Quaternion.Euler(-stretch*(side>0?33+12*Mathf.Sin(10*t):8),0,side*stretch*19),
                1=>Quaternion.Euler(0,side*stretch*(16+7*Mathf.Sin(t*4)),side*stretch*11),
                2=>Quaternion.Euler(4+4*breathe,18*Mathf.Sin(t*3),0),
                _=>Quaternion.Euler(0,0,side*stretch*(30+16*Mathf.Sin(t*12)))
            };
        }
        transform.localScale=new Vector3(1-.008f*breathe,1+.023f*breathe,1);
    }
}
