using System;
using UnityEngine;

// Exercise the visible crossing cues while the normal gameplay tick owns hazards and capture.
internal static class ExpeditionHalfSpeedCaldera
{
    public static void Walk(int stage, Func<Vector3> position, Action<Vector3> moveBy,
        Action<float> tick, Func<bool> carrying, Vector3 goal, Func<Vector3,Vector3> guide)
    {
        const float frame=.04f, halfStickSpeed=2.7f;
        var gapSign=GameObject.Find("Shockwave gap sign").transform;
        var region=gapSign.parent;
        var warning=region.Find("Broken ring warning").gameObject;
        var wave=region.Find("Basalt shockwave").gameObject;
        int frames=0;
        void Step(Vector3 delta)
        {
            if(++frames>1500 || !carrying())
                throw new Exception($"Caldera trip {stage+1} lost cargo or stalled at {position()}");
            moveBy(Vector3.ClampMagnitude(delta,halfStickSpeed*frame));
            tick(frame);
        }
        void Go(Vector3 target)
        {
            while(carrying() && Vector3.Distance(target,position())>.025f)
                Step(target-position());
        }
        void WaitFor(Func<bool> ready)
        {
            while(!ready()) Step(Vector3.zero);
        }

        // Start from the stone beside the nest as the tortoise raises its foot.
        Go(new Vector3(stage==1?19.5f:63.4f,0,-1.25f));
        WaitFor(()=>!warning.activeInHierarchy);
        WaitFor(()=>warning.activeInHierarchy);
        Vector3 gap=gapSign.position;
        gap.y=0;
        Go(gap);
        WaitFor(()=>wave.activeInHierarchy);
        WaitFor(()=>!wave.activeInHierarchy);
        if(stage==2)
        {
            // Stand on the forward side of the signed gap to see the final steam crossing.
            Go(gap+Vector3.right*1.25f);
            var footprints=GameObject.Find("Steam crossing sign").transform.Find("Walk footprints").gameObject;
            WaitFor(()=>!footprints.activeInHierarchy);
            WaitFor(()=>footprints.activeInHierarchy);
        }
        float maxHeight=0,furthestBend=0;
        Vector3 last=position();
        while(carrying())
        {
            last=position();
            Vector3 next=guide(goal);
            Vector3 delta=next-position();
            delta.y=0;
            Step(delta);
            maxHeight=Mathf.Max(maxHeight,position().y);
            furthestBend=Mathf.Max(furthestBend,Mathf.Abs(position().z));
        }
        if(maxHeight<4 || furthestBend<10)
            throw new Exception($"Caldera trip {stage+1} missed its elevated rim bend near {last} (height {maxHeight:F1}, offset {furthestBend:F1})");
        if(carrying() || Vector3.Distance(position(),goal)>1.45f)
            throw new Exception($"Caldera trip {stage+1} failed half-speed delivery at {position()}");
    }
}
