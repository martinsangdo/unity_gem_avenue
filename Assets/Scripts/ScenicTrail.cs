using UnityEngine;
using static DioramaMesh;

// Each spur leaves and rejoins the same bank, before the next timed encounter.
// The guides, terrain builders and footpaths all use these north-up coordinates.
internal static class ScenicTrail
{
    static Vector3 P(float x,float z)=>V(x,0,z);
    static readonly Vector3[][] routes={
        new[]{P(-12,6),P(-13,12),P(-13,17),P(-8,21),P(-2,20),P(-1,14),P(0,8)},
        new[]{P(-23,10),P(-24,15),P(-20,17),P(-15,14),P(-11,17),P(-7,15),P(-7,10)},
        new[]{P(9.8f,5),P(9.6f,10),P(7,14),P(10,18),P(15,17),P(14,11),P(13,6)},
        new[]{P(17.8f,3),P(17.8f,7),P(22,7),P(26.5f,7),P(26.5f,2)},
        new[]{P(12,-2),P(12,-6),P(15,-8),P(18,-7),P(18,-2)},
        new[]{P(-14,0),P(-18,1),P(-19,6),P(-16,9),P(-13,8),P(-12,6)},
        new[]{P(-6,13),P(-11,14),P(-14,18),P(-11,22),P(-7,22),P(-5,18)},
        new[]{P(-10,12),P(-13,15),P(-12,20),P(-8,22),P(-4,21),P(0,20)}
    };
    public static Vector3[] Points(int level)=>routes[level-1];

    public static float Distance(int level,float x,float z)
    {
        var points=Points(level);
        float best=float.PositiveInfinity;
        for(int i=1;i<points.Length;i++)
        {
            var a=points[i-1];var span=points[i]-a;
            float t=Mathf.Clamp01(((x-a.x)*span.x+(z-a.z)*span.z)/span.sqrMagnitude);
            float dx=x-a.x-span.x*t,dz=z-a.z-span.z*t;
            best=Mathf.Min(best,dx*dx+dz*dz);
        }
        return Mathf.Sqrt(best);
    }

    public static Vector3 Ground(int level,Vector3 p)
    {
        p.y=level switch
        {
            2=>TidalCoast.Height(p.x,p.z),
            3=>MangroveTerrain.Height(p.x,p.z),
            4=>CliffTrail.Rise(p.z),
            5=>CalderaLandscape.Height(p.x,p.z),
            7=>Mathf.Max(0,p.z)*.19f,
            _=>0
        };
        return p;
    }

    // The ordinary objective arrow still points home. On a curved spur, lead
    // back along the path instead of pointing across the water or over a cliff.
    public static bool ExitTurn(int level,Vector3 p,Vector3 target,out Vector3 turn)
    {
        turn=target;
        bool outside=level switch
        {
            1=>p.z>10.7f,
            3=>p.z>8 && p.x>5 && p.x<17,
            4=>p.z>4.6f && p.z<9 && p.x>17 && p.x<28.5f,
            5=>p.z< -3.6f && p.x>10 && p.x<20,
            _=>false
        };
        if(!outside || Distance(level,p.x,p.z)>2.2f) return false;
        var path=Points(level);
        bool forward=(path[^1]-target).sqrMagnitude<(path[0]-target).sqrMagnitude;
        int index=0;
        float best=float.PositiveInfinity;
        p.y=0;
        for(int i=1;i<path.Length;i++)
        {
            var span=path[i]-path[i-1];
            var near=path[i-1]+span*Mathf.Clamp01(Vector3.Dot(p-path[i-1],span)/span.sqrMagnitude);
            float d=(near-p).sqrMagnitude;
            if(d<best){best=d;index=forward?i:i-1;}
        }
        if((path[index]-p).sqrMagnitude<.64f)
            index=Mathf.Clamp(index+(forward?1:-1),0,path.Length-1);
        turn=path[index];
        return true;
    }
}
