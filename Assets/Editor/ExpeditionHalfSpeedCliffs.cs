using System;
using UnityEngine;

internal static class ExpeditionHalfSpeedCliffs
{
    public static void Walk(int stage,Func<Vector3> position,Action<Vector3> moveBy,
        Action<float> tick,Func<bool> carrying,Vector3 goal)
    {
        const float dt=.04f,halfStickSpeed=2.7f;
        void Step(Vector3 delta)
        {
            moveBy(Vector3.ClampMagnitude(delta,halfStickSpeed*dt));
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
            WalkTo(new Vector3(3,0,17.8f));
            WaitForOpening("Ram crossing sign");
            WalkTo(new Vector3(3,0,11.5f));
            WalkTo(new Vector3(5.2f,0,11.5f));
            WaitForOpening("Wind crossing sign");
            WalkTo(new Vector3(16,0,11.5f));
        }
        WalkTo(new Vector3(16,0,7.8f));
        WaitForOpening("Ram crossing sign");
        WalkTo(new Vector3(16,0,0));
        WalkTo(new Vector3(12.3f,0,0));
        WaitForOpening("Wind crossing sign");
        WalkTo(new Vector3(4.4f,0,0));
        WalkTo(goal);
    }
}
