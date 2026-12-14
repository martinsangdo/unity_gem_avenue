using System;
using UnityEngine;

internal static class ExpeditionHalfSpeedCaldera
{
    public static void Walk(int stage, Func<Vector3> position, Action<Vector3> moveBy,
        Action<float> tick, Func<bool> carrying, Vector3 goal, Func<Vector3,Vector3> guide)
    {
        const float frame=.04f, halfStickSpeed=2.7f;
        var vent=GameObject.Find("Steam crossing sign").transform;
        int frames=0;
        void Step(Vector3 delta)
        {
            if(++frames>2300) throw new Exception($"Caldera trip {stage+1} stalled at {position()}");
            delta.y=0;
            moveBy(Vector3.ClampMagnitude(delta,halfStickSpeed*frame));
            Vector3 beforeTick=position();
            tick(frame);
            if(!carrying() && Vector3.Distance(beforeTick,goal)>1.45f)
                throw new Exception($"Caldera trip {stage+1} lost cargo at {beforeTick}");
        }
        void Approach(Vector3 target)
        {
            while(carrying())
            {
                Vector3 delta=target-position();
                delta.y=0;
                if(delta.sqrMagnitude<.01f) break;
                Step(delta);
            }
        }
        void WaitForFootprints(Transform sign)
        {
            Transform hand=sign.Find("Wait hand");
            while(!hand.gameObject.activeInHierarchy) Step(Vector3.zero);
            while(hand.gameObject.activeInHierarchy) Step(Vector3.zero);
        }

        int direction=stage==1?1:-1;
        float waitingX=vent.position.x-direction*1.5f;
        while(carrying() && (waitingX-position().x)*direction>.10f)
            Step(guide(goal)-position());
        WaitForFootprints(vent);
        if(stage==2)
        {
            while(carrying() && position().x>75.3f)
                Step(guide(goal)-position());
            Approach(new Vector3(74.6f,0,-3.55f));
            WaitForFootprints(GameObject.Find("Shockwave gap sign").transform);
            Approach(new Vector3(62.8f,0,-3.55f));
        }
        while(carrying()) Step(guide(goal)-position());
        if(Vector3.Distance(position(),goal)>1.45f)
            throw new Exception($"Caldera trip {stage+1} missed delivery at {position()}");
    }
}
