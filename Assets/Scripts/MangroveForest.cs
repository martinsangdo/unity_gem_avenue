using UnityEngine;
using static DioramaMesh;

internal static class MangroveForest
{
    static readonly Color Wood=Ink("71503F"), RootWood=Ink("935E45"), RootTip=Ink("564C40");
    static readonly Color DeepLeaf=Ink("23584B"), MidLeaf=Ink("478051"), SunLeaf=Ink("87A957");

    static Vector3 Radial(float angle)=>V(Mathf.Cos(angle),0,Mathf.Sin(angle));

    public static void Tree(DioramaMesh map,Vector3 foot,int seed)
    {
        // Mix the coordinates as well as the caller's seed so distant islands don't repeat trees.
        int locationSeed=seed*7919+Mathf.RoundToInt(foot.x*237)+Mathf.RoundToInt(foot.z*131);
        var random=new System.Random(locationSeed);
        float Range(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
        float size=Range(.81f,1.22f);
        float azimuth=Range(0,2*Mathf.PI);
        Vector3 lean=Radial(azimuth), across=Radial(azimuth+Mathf.PI/2);
        Vector3 knee=foot+(lean*.19f+Vector3.up*.94f)*size;
        Vector3 fork=knee+(lean*.48f+across*Range(-.32f,.32f)+Vector3.up*1.04f)*size;
        Vector3 crown=fork+(lean*.34f+Vector3.up*Range(.92f,1.55f))*size;

        Stem(map,new[]{foot-Vector3.up*.20f,knee,fork,crown},
            new[]{.30f*size,.25f*size,.19f*size,.09f*size},Wood,7);

        int roots=random.Next(5,8);
        for(int i=0;i<roots;i++)
        {
            Vector3 outwards=Radial(azimuth+2*Mathf.PI*i/roots+Range(-.21f,.21f));
            Vector3 twist=Vector3.Cross(Vector3.up,outwards)*Range(-.41f,.41f);
            float reach=Range(1.2f,1.98f);
            var start=Vector3.Lerp(knee,fork,Range(.10f,.88f));
            var bend=start+(outwards*.64f+twist+Vector3.up*.08f)*size;
            var ankle=foot+(outwards*(reach*.86f)+twist+Vector3.up*.38f)*size;
            var toe=foot+(outwards*reach-Vector3.up*.39f)*size;
            Stem(map,new[]{start,bend,ankle,toe},
                new[]{.15f*size,.135f*size,.092f*size,.045f*size},RootWood,5);
            if(i%2==0)
            {
                Vector3 secondToe=toe+(Vector3.Cross(outwards,Vector3.up)*.55f-outwards*.26f)*size;
                Stem(map,new[]{Vector3.Lerp(bend,ankle,.58f),secondToe},new[]{.08f*size,.035f*size},RootTip,4);
            }
        }

        int boughs=random.Next(4,7);
        for(int i=0;i<boughs;i++)
        {
            float bearing=azimuth+2*Mathf.PI*i/boughs+Range(-.25f,.25f);
            Vector3 outward=Radial(bearing);
            var elbow=fork+(outward*Range(.66f,1.13f)+Vector3.up*Range(.28f,.69f))*size;
            var end=crown+(outward*Range(1.20f,1.78f)+Vector3.up*Range(-.38f,.43f))*size;
            Stem(map,new[]{fork,elbow,end},new[]{.13f*size,.10f*size,.048f*size},Wood,5);
            Crown(map,end,Range(.94f,1.37f)*size,Range(.46f,.73f)*size,bearing,random);
        }
        Crown(map,crown+Vector3.up*.58f*size,1.32f*size,.77f*size,azimuth,random);
    }

    // Open-ended tapered limbs share each joint's ring. Ends are embedded in leaves or soil.
    static void Stem(DioramaMesh map,Vector3[] spine,float[] radii,Color bark,int sides)
    {
        var ring=new Vector3[spine.Length*sides];
        Vector3 firstAxis=(spine[1]-spine[0]).normalized;
        var frame=Mathf.Abs(firstAxis.z)<.85f?Vector3.forward:Vector3.right;
        for(int j=0;j<spine.Length;j++)
        {
            Vector3 tangent=(spine[Mathf.Min(j+1,spine.Length-1)]-spine[Mathf.Max(0,j-1)]).normalized;
            frame=Vector3.ProjectOnPlane(frame,tangent).normalized;
            var cross=Vector3.Cross(tangent,frame);
            for(int k=0;k<sides;k++)
            {
                float a=k*2*Mathf.PI/sides;
                ring[j*sides+k]=spine[j]+(frame*Mathf.Cos(a)+cross*Mathf.Sin(a))*radii[j];
            }
        }
        for(int j=0;j<spine.Length-1;j++)
        for(int k=0;k<sides;k++)
        {
            int next=(k+1)%sides;
            var a=ring[j*sides+k]; var b=ring[j*sides+next];
            var c=ring[(j+1)*sides+k]; var d=ring[(j+1)*sides+next];
            Color tint=Color.Lerp(bark,RootTip,.23f*(k%3));
            map.Face(a,b,c,tint);
            map.Face(b,d,c,tint);
        }
    }

    // Broadleaf clusters have a shaded skirt, an uneven sunlit roof, and individual pointed leaves at the margins.
    static void Crown(DioramaMesh map,Vector3 center,float spread,float height,float bearing,System.Random random)
    {
        const int sides=8;
        var edge=new Vector3[sides];
        var ridge=new Vector3[sides];
        float Next()=>(float)random.NextDouble();
        Vector3 peak=center+V(spread*.14f,height*.91f,-spread*.09f);
        Vector3 basePoint=center-Vector3.up*.52f*height;
        for(int i=0;i<sides;i++)
        {
            Vector3 direction=Radial(bearing+i*2*Mathf.PI/sides);
            direction.z*=.86f;
            edge[i]=center+direction*(spread*Mathf.Lerp(.82f,1.22f,Next()))+Vector3.up*(height*Mathf.Lerp(-.31f,.12f,Next()));
            ridge[i]=center+direction*(spread*Mathf.Lerp(.43f,.78f,Next()))+Vector3.up*(height*Mathf.Lerp(.38f,.83f,Next()));
        }
        for(int i=0;i<sides;i++)
        {
            int next=(i+1)%sides;
            Color side=Color.Lerp(DeepLeaf,MidLeaf,Next());
            Color top=Color.Lerp(MidLeaf,SunLeaf,Next()*.84f);
            map.Face(basePoint,edge[i],edge[next],DeepLeaf);
            map.Face(edge[i],ridge[i],edge[next],side);
            map.Face(edge[next],ridge[i],ridge[next],Color.Lerp(side,top,.49f));
            map.Face(ridge[i],peak,ridge[next],top);
            if(i%2!=0) continue;
            var shoot=edge[i];
            var direction=(edge[i]-center).normalized;
            var width=Vector3.Cross(direction,Vector3.up);
            for(int j=0;j<3;j++)
            {
                var start=shoot-direction*(j*.10f);
                float sign=j%2==0?1:-1;
                var mid=start+(direction*.18f+width*sign*.16f)*spread;
                var tip=mid+(direction*.22f+width*sign*.17f-Vector3.up*.12f)*spread;
                var left=mid+width*.105f*spread;
                var right=mid-width*.105f*spread;
                var high=mid+Vector3.up*.048f*spread;
                Color leaf=Color.Lerp(MidLeaf,SunLeaf,Next());
                map.Face(start,left,high,leaf);
                map.Face(left,tip,high,leaf);
                map.Face(tip,right,high,MidLeaf);
                map.Face(right,start,high,MidLeaf);
            }
        }
    }
}
