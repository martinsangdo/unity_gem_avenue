using System;
using UnityEngine;

internal static class ExpeditionHalfSpeedCliffs
{
    public static void Walk(int stage,Func<Vector3> position,Action<Vector3> moveBy,
        Action<float> tick,Func<bool> carrying,Vector3 goal)
    {
        const float dt=.04f,halfStickSpeed=2.7f;
        float walked=0;
        void Step(Vector3 delta)
        {
            Vector3 before=position();
            moveBy(Vector3.ClampMagnitude(delta,halfStickSpeed*dt));
            walked+=Vector3.Distance(before,position());
            var beforeTick=position();
            tick(dt);
            if(!carrying() && Vector3.Distance(beforeTick,goal)>1.45f)
                throw new Exception($"Cliff courier caught on trip {stage+1} at {beforeTick}");
        }
        void WalkTo(Vector3 target)
        {
            for(int frame=0;frame<600 && carrying();frame++)
            {
                Vector3 delta=target-position();
                delta.y=0;
                if(delta.sqrMagnitude<.0025f) return;
                Step(delta);
            }
            if(carrying()) throw new Exception("Half-speed cliff route stalled near "+position());
        }
        void WaitForOpening(string name)
        {
            // The two passes have identical signs. Read the one beside this landing.
            Transform nearest=null;
            float best=float.PositiveInfinity;
            var first=GameObject.Find(name);
            if(!first) throw new Exception("Missing cliff cue "+name);
            foreach(var sign in first.transform.parent.GetComponentsInChildren<Transform>())
            {
                float distance=(sign.position-position()).sqrMagnitude;
                if(sign.name==name && distance<best) { nearest=sign; best=distance; }
            }
            if(!nearest) throw new Exception("Missing cliff cue "+name);
            var hand=nearest.Find("Wait hand");
            bool sawHand=false;
            for(int frame=0;frame<400 && carrying();frame++)
            {
                if(hand.gameObject.activeInHierarchy) sawHand=true;
                else if(sawHand) return;
                Step(Vector3.zero);
            }
            throw new Exception("Unable to wait for "+name+" at "+position());
        }

        if(stage==2)
        {
            if(position().y<7) throw new Exception("Final cliff nest is below the high ridge");
            WalkTo(new Vector3(-1,0,50));
            WalkTo(new Vector3(-6,0,44));
            WalkTo(new Vector3(-6,0,40));
            WalkTo(new Vector3(3,0,33));
            WalkTo(new Vector3(3,0,30.8f));
            WaitForOpening("Ram crossing sign");
            WalkTo(new Vector3(3,0,23));
            WalkTo(new Vector3(5.2f,0,23));
            // Deliberately descend at the near end and recover the ridge at the far end.
            WalkTo(new Vector3(4.5f,0,23));
            WalkTo(new Vector3(4.5f,0,19));
            WalkTo(new Vector3(12.5f,0,19));
            WalkTo(new Vector3(12.5f,0,23));
        }
        if(stage==1)
        {
            WalkTo(new Vector3(27.5f,0,23));
            WalkTo(new Vector3(27.5f,0,19));
            WalkTo(new Vector3(19.5f,0,19));
            WalkTo(new Vector3(19.5f,0,23));
        }
        WalkTo(new Vector3(16,0,23));
        WalkTo(new Vector3(16,0,16.8f));
        WaitForOpening("Ram crossing sign");
        WalkTo(new Vector3(16,0,12));
        // Compare the long outer saddle with the concealed cleft at half stick.
        float bend=stage==1?8:12;
        WalkTo(new Vector3(bend,0,12));
        WalkTo(new Vector3(bend,0,6));
        WalkTo(new Vector3(16,0,6));
        WalkTo(new Vector3(16,0,0));
        WalkTo(new Vector3(12.3f,0,0));
        WaitForOpening("Wind crossing sign");
        WalkTo(new Vector3(4.4f,0,0));
        WalkTo(goal);
        if(carrying() || Vector3.Distance(position(),goal)>1.45f || walked<(stage==2?75:46))
            throw new Exception($"Incomplete cliff return {stage+1} after {walked:F1} units");
        Debug.Log($"CLIFF HALF-STICK trip {stage+1}: delivered after walking {walked:F1} units");
    }
}
