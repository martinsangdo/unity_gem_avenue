using UnityEngine;
using static DioramaMesh;

internal static class MangroveForest
{
    static readonly Color Wood=Ink("71503F"), RootWood=Ink("935E45"), RootTip=Ink("564C40");
    static readonly Color DeepLeaf=Ink("126457"), MidLeaf=Ink("32995B"), SunLeaf=Ink("89C954");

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
            Stem(map,new[]{start,Vector3.Lerp(start,bend,.71f),Vector3.Lerp(bend,ankle,.19f),
                Vector3.Lerp(bend,ankle,.72f),ankle,toe},
                new[]{.15f*size,.143f*size,.129f*size,.107f*size,.092f*size,.045f*size},RootWood,8);
            if(i%2==0)
            {
                Vector3 secondToe=toe+(Vector3.Cross(outwards,Vector3.up)*.55f-outwards*.26f)*size;
                Stem(map,new[]{Vector3.Lerp(bend,ankle,.58f),secondToe},new[]{.08f*size,.035f*size},RootTip,4);
            }
        }

        // Young leaves emerge at the forks above the tide.
        StorybookPlants.Rosette(map,knee,azimuth,.86f*size,DeepLeaf,Ink("B4CD63"));
        int boughs=random.Next(4,7);
        for(int i=0;i<boughs;i++)
        {
            float bearing=azimuth+2*Mathf.PI*i/boughs+Range(-.25f,.25f);
            Vector3 outward=Radial(bearing);
            var elbow=fork+(outward*Range(.66f,1.13f)+Vector3.up*Range(.28f,.69f))*size;
            var end=crown+(outward*Range(1.20f,1.78f)+Vector3.up*Range(-.38f,.43f))*size;
            Stem(map,new[]{fork,elbow,end},new[]{.13f*size,.10f*size,.048f*size},Wood,5);
            if(i%2==0)
            {
                // Hanging green propagules, kept well above the crossing signs.
                Vector3 start=end+outward*(.45f*size);
                Vector3 tip=start+(outward*.14f-Vector3.up*(.91f+.16f*Mathf.Sin(bearing)))*size;
                map.Beam(start,tip,.051f*size,SunLeaf,5);
                map.Oval(tip,V(.074f,.135f,.074f)*size,Ink("A4B956"),5,6);
            }
            Crown(map,end,Range(.94f,1.37f)*size,Range(.46f,.73f)*size,bearing,random);
        }
        Crown(map,crown+Vector3.up*.58f*size,1.32f*size,.77f*size,azimuth,random);
    }

    // Open-ended tapered limbs share each joint's ring. Ends are embedded in leaves or soil.
    internal static void Stem(DioramaMesh map,Vector3[] spine,float[] radii,Color bark,int sides)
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
            Color tint=Color.Lerp(bark,RootTip,.11f+.11f*Mathf.Cos(k*2*Mathf.PI/sides));
            map.SmoothFace(a,b,c,tint);
            map.SmoothFace(b,d,c,tint);
        }
    }

    // Wide low crowns leave the prop roots exposed. Offset the smaller sunlit
    // lobes along each branch so the canopy reads as one scalloped umbrella.
    static void Crown(DioramaMesh map,Vector3 center,float spread,float height,float bearing,System.Random random)
    {
        var outward=Radial(bearing);
        var side=Vector3.Cross(Vector3.up,outward);
        var shade=Color.Lerp(DeepLeaf,MidLeaf,.42f+.46f*(float)random.NextDouble());
        // Lobed, drooping leaf skirts with a lighter crown in a single surface.
        map.Sculpt(16,7,(band,a)=>
        {
            float wave=Mathf.Sin(4*a+bearing);
            float width=band switch {1=>.79f,2=>1,3=>1.04f,4=>.9f,5=>.5f,_=>0};
            float elevation=band switch {0=>-.69f,1=>-.54f,2=>-.24f,3=>.11f,4=>.55f,5=>.88f,_=>1};
            var offset=(outward*Mathf.Cos(a)-side*(Mathf.Sin(a)*.91f))*(spread*width*(1+.08f*wave));
            var point=center+offset+Vector3.up*(height*(elevation+.14f*wave*width));
            return (point,Color.Lerp(shade,MidLeaf,band*.13f));
        });
        for(int sign=-1;sign<=1;sign+=2)
        {
            float lift=.27f+.32f*(float)random.NextDouble();
            var tip=center+(side*sign*.42f+outward*.12f)*spread+Vector3.up*(height*lift);
            var leaf=Color.Lerp(MidLeaf,SunLeaf,.23f+.58f*(float)random.NextDouble());
            map.Oval(tip,V(spread*.68f,height*.73f,spread*.66f),leaf,sign*9,9);
        }
    }
}
