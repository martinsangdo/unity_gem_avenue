using UnityEngine;
using static DioramaMesh;

internal sealed partial class DiscoveryTrail
{
    public bool CompanionOnDeck => level==6 && aboard;
}

public sealed partial class EggRaid
{
    Transform companion,companionPose,companionBow,companionHeart,companionSnack,companionBall;
    ShoreMotion shoreFriend;
    readonly Vector3[] pawprints=new Vector3[20];
    int pawIndex,companionSpecies=-1,companionAction;
    float companionTime,companionStride;
    bool companionRiding;

    void RefreshCompanion()
    {
        if(!runner) return;
        if(companion && companionSpecies!=favorite)
        {
            companion.gameObject.SetActive(false);
            Destroy(companion.gameObject);
            companion=null;
            shoreFriend=null;
        }
        if(favorite<0) return;
        if(!companion)
        {
            companionSpecies=favorite;
            companion=Root("Travel companion",runner.position);
            companionPose=new GameObject("Playful pose").transform;
            companionPose.SetParent(companion,false);
            if(favorite<4)
                SuneggArt.Chick(characterMaterial,companionPose,0,favorite,nests[favorite].color);
            else
                shoreFriend=Treasures.Model(favorite-4,true,characterMaterial,companionPose).GetComponent<ShoreMotion>();
            companion.localScale=Vector3.one*(favorite<4?1.04f:.89f);
            MakeCompanionProps();
        }
        ResetPawprints();
        CompanionTrick(-1);
    }

    void MakeCompanionProps()
    {
        var pink=Ink("FF467F");
        var gold=Ink("FFBF39");
        var ribbon=new DioramaMesh();
        var love=new DioramaMesh();
        for(int s=-1;s<=1;s+=2)
        {
            ribbon.Oval(V(.107f*s,0,0),V(.095f,.113f,.069f),pink,-17*s);
            ribbon.Oval(V(.072f*s,-.088f,0),V(.048f,.11f,.038f),Ink("D93668"),22*s);
            love.Oval(V(.095f*s,0,0),V(.15f,.24f,.094f),pink,-40*s);
        }
        ribbon.Oval(Vector3.zero,Vector3.one*.076f,gold);
        companionBow=ribbon.Finish("Friendship bow",characterMaterial,companionPose);
        companionBow.localPosition=favorite switch
        {
            4=>V(0,.919f,-.17f),
            5=>V(0,.655f,0),
            6=>V(0,.907f,.38f),
            7=>V(0,1.229f,.09f),
            _=>V(.25f,.838f,-.163f)
        };
        love.Oval(V(-.147f,.085f,-.077f),Vector3.one*.046f,Color.white);
        companionHeart=love.Finish("Happy heart",characterMaterial,companion);
        var apple=new DioramaMesh();
        apple.Oval(Vector3.zero,V(.185f,.174f,.177f),Ink("FF503A"));
        apple.Oval(V(.082f,.176f,0),V(.113f,.048f,.05f),Ink("87D841"),28);
        companionSnack=apple.Finish("Sweet apple",characterMaterial,companion);
        var ball=new DioramaMesh();
        ball.Oval(Vector3.zero,Vector3.one*.212f,Ink("28D6DE"));
        ball.Oval(Vector3.zero,V(.22f,.105f,.22f),gold,23);
        companionBall=ball.Finish("Bounce ball",characterMaterial,companion);
    }

    void CompanionTrick(int action)
    {
        if(!companion) return;
        companionAction=action;
        companionTime=0;
        companionBow.gameObject.SetActive(friendship[favorite]>=3);
        companionHeart.gameObject.SetActive(true);
        companionSnack.gameObject.SetActive(action==1);
        companionBall.gameObject.SetActive(action==2);
    }

    bool OnCompanionDeck => Discovery!=null && Discovery.CompanionOnDeck;

    void ResetPawprints()
    {
        companionRiding=OnCompanionDeck;
        Vector3 offset=companionRiding?Vector3.right*.93f:runner.right*1.2f;
        companion.position=runner.position+offset;
        companion.forward=-offset;
        pawIndex=0;
        pawprints[0]=runner.position;
        for(int i=1;i<pawprints.Length;i++)
            pawprints[i]=runner.position+offset*(1f-i/(float)pawprints.Length);
    }

    // Follow the last stretch of the actual walk, including slopes and shortcuts.
    // Distance samples keep the gap independent of frame rate and joystick speed.
    Vector3 FollowPawprints()
    {
        Vector3 here=runner.position;
        Vector3 delta=here-pawprints[pawIndex];
        if(delta.sqrMagnitude>4 || companionRiding!=OnCompanionDeck) ResetPawprints();
        if(companionRiding)
        {
            pawprints[pawIndex]=here;
            return here+Vector3.right*.93f;
        }
        delta=here-pawprints[pawIndex];
        if(delta.sqrMagnitude>.01f)
        {
            pawIndex=(pawIndex+1)%pawprints.Length;
            pawprints[pawIndex]=here;
        }
        float gap=1.22f;
        Vector3 ahead=here;
        for(int i=0;i<pawprints.Length;i++)
        {
            Vector3 behind=pawprints[(pawIndex-i+pawprints.Length)%pawprints.Length];
            float distance=(behind-ahead).magnitude;
            if(distance>=gap) return Vector3.Lerp(ahead,behind,gap/distance);
            gap-=distance;
            ahead=behind;
        }
        return ahead;
    }

    void TickCompanion()
    {
        float dt=Time.deltaTime;
        if(!companion || dt<=0) return;
        var next=FollowPawprints();
        var step=next-companion.position;
        step.y=0;
        float speed=Mathf.Clamp01(step.magnitude/(dt*2));
        companionStride+=step.magnitude*6;
        companion.position=next;
        companionTime+=dt;
        if(shoreFriend) shoreFriend.Follow(companionRiding?0:speed,companionStride);
        float t=Mathf.Clamp01(companionTime/1.3f);
        var gaze=speed>.1f && !companionRiding?step:runner.position-next;
        if(t<.97f && speed<.1f) gaze=view.transform.position-next;
        gaze.y=0;
        if(gaze.sqrMagnitude>.001f)
            companion.rotation=Quaternion.RotateTowards(companion.rotation,Quaternion.LookRotation(gaze),dt*540);
        float wave=Mathf.Sin(t*Mathf.PI);
        float bounce=Mathf.Abs(Mathf.Sin(2*Mathf.PI*t));
        float jump=companionAction==2?.58f*bounce:companionAction<0?.36f*bounce:0;
        float spin=companionAction==2 && friendship[favorite]>=3?360*Mathf.SmoothStep(0,1,t):0;
        float dip=companionAction==1?24*bounce:0;
        float tilt=companionAction==0?16*wave*Mathf.Sin(4*Mathf.PI*t):0;
        if(favorite>=4 && !companionRiding)
        {
            float stride=Mathf.Sin(companionStride);
            jump+=(favorite==5?.026f:.087f)*speed*stride*stride;
            tilt+=speed*stride*(favorite==7?11:5);
        }
        companionPose.localPosition=Vector3.up*jump;
        companionPose.localRotation=Quaternion.Euler(dip,spin,tilt)*Quaternion.Euler(0,favorite<4?180:0,0);
        if(!companionHeart.gameObject.activeSelf) return;
        if(t>=1)
        {
            companionHeart.gameObject.SetActive(false);
            companionSnack.gameObject.SetActive(false);
            companionBall.gameObject.SetActive(false);
            return;
        }
        companionHeart.localPosition=V(0,1.4f+.87f*t+jump,0);
        companionHeart.rotation=view.transform.rotation;
        companionHeart.localScale=Vector3.one*Mathf.Min(1,wave*3);
        companionSnack.localPosition=V(0,.47f,.8f-.38f*t);
        companionSnack.localScale=Vector3.one*(1-Mathf.SmoothStep(0,1,t));
        companionBall.localPosition=V(.63f,.24f+.78f*bounce,.34f);
        companionBall.localScale=Vector3.one*Mathf.Min(1,wave*4);
    }
}
