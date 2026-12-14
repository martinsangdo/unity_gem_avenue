using UnityEngine;
using static DioramaMesh;

// A planted bank connects two clearings. The wide end is the guided route.
// A pair of matching blossoms hints at a smaller opening through the bank.
internal readonly struct CoastalBend
{
    const float Radius=.68f, Gap=1.23f;
    public readonly float x,low,high;
    readonly float flower,turn;
    CoastalBend(float x,float low,float high,float flower,float turn)
    {
        this.x=x; this.low=low; this.high=high; this.flower=flower; this.turn=turn;
    }

    public static readonly CoastalBend Orchard=new(-2,-11,6.7f,-2.7f,8.1f);
    public static readonly CoastalBend Bluff=new(8.5f,-3.7f,11,3.2f,-5.1f);
    public static readonly CoastalBend Reef=new(-10.5f,-8.2f,5.6f,-2.95f,7);
    public static readonly CoastalBend Roots=new(10,-10,3.2f,-1.3f,4.6f);

    public bool Blocks(Vector3 p)=>Mathf.Abs(p.x-x)<Radius && p.z>=low && p.z<=high &&
        Mathf.Abs(p.z-flower)>Gap;

    public Vector3 Guide(Vector3 p,Vector3 target)
    {
        float dir=target.x>x?1:-1;
        if((p.x-x)*dir>=Radius || (target.x-x)*dir<Radius) return target;
        // Continue through an opening the player has found. Approach the ordinary
        // bend from the near side before steering across its width.
        float z=turn;
        if(Mathf.Abs(p.z-flower)<Gap-.08f && Mathf.Abs(p.x-x)<2.35f) z=flower;
        else if(p.z>high+.12f && target.z>high+.12f || p.z<low-.12f && target.z<low-.12f)
            return target;
        else if(p.z<low-.08f && low>-10 && (target.z<low || p.z<low-.3f)) z=low-1.45f;
        bool cross=Mathf.Abs(p.z-z)<.8f;
        return V(x+(cross?1.02f:-1.03f)*dir,0,z);
    }

    public static bool HarborBlocked(Vector3 p)=>Orchard.Blocks(p)||Bluff.Blocks(p);
    public static Vector3 HarborGuide(Vector3 p,Vector3 target)
    {
        var first=p.x<target.x?Orchard:Bluff;
        var second=p.x<target.x?Bluff:Orchard;
        return first.Guide(p,second.Guide(p,target));
    }

    // Keep crowns low at the two openings so a child can see the gap from either side.
    public void Plant(DioramaMesh m,int level)
    {
        var rock=Ink(level==1?"8D795A":level==2?"7D94A0":"795545");
        var dark=Ink(level==1?"308558":level==2?"41988B":"306C57");
        var light=Ink(level==1?"83CE4B":level==2?"98C85E":"72B963");
        var petals=Ink(level==1?"FF91B1":level==2?"FFF5AB":"FF927D");
        for(int side=-1;side<=1;side+=2)
        {
            float tip=flower+side*Gap;
            float end=side<0?low:high;
            int count=Mathf.CeilToInt(Mathf.Abs(end-tip)/.88f);
            for(int i=0;i<count;i++)
            {
                float t=(i+.5f)/count;
                float z=Mathf.Lerp(tip,end,t);
                var foot=ScenicTrail.Ground(level,V(x,0,z));
                float h=.95f+Mathf.Sin(Mathf.PI*t)*(.94f+.37f*Mathf.Cos(2.32f*i+x));
                StorybookStone.Build(m,foot+V(0,.34f,0),V(.73f,.77f,.68f),rock,i%3*6-6);
                var canopy=foot+V(.09f*Mathf.Cos(i),h*.69f,0);
                StorybookPlants.Crown(m,canopy+V(0,h*.12f,0),V(.76f,h*.66f,.71f),dark,light,i*1.91f);
                var sprout=canopy+V(.31f*Mathf.Sin(i*2.4f),h*.45f,.08f);
                m.Oval(sprout,V(.48f,.28f*h,.45f),Color.Lerp(light,dark,.16f),i%2==0?14:-14,10);
                if(i%3==1)
                    StorybookPlants.Rosette(m,sprout+Vector3.up*(.23f*h),i,.37f,dark,light,5);
                if(i==0)
                {
                    StorybookPlants.Blossom(m,canopy+V(0,h*.75f,-side*.18f),.42f,i,petals);
                    for(int k=-1;k<=1;k+=2)
                        m.Oval(foot+V(k*.78f,.11f,-side*.21f),V(.2f,.12f,.18f),petals,0,9);
                }
            }
        }
    }
}
